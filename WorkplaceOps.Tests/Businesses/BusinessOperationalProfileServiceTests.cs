using WorkplaceOps.Application.Businesses;
using WorkplaceOps.Application.Rules;
using WorkplaceOps.Domain.Businesses;
using WorkplaceOps.Domain.Rules;
using WorkplaceOps.Domain.Events;
using WorkplaceOps.Tests.TestDoubles;

namespace WorkplaceOps.Tests.Businesses;

public class BusinessOperationalProfileServiceTests
{
    private readonly FakeBusinessRepository _businesses = new();
    private readonly FakeBusinessOperationalProfileRepository _profiles = new();
    private readonly FakeRuleRepository _rules = new();

    private readonly BusinessOperationalProfileService _service;

    private readonly Guid _businessId = Guid.NewGuid();

    public BusinessOperationalProfileServiceTests()
    {
        var eventFactory = new BusinessOperationalProfileEventFactory(
            new BusinessOperationalProfileChangeDetector());

        var evaluator = new BusinessEventRuleEvaluator(
            _rules,
            _businesses,
            _profiles,
            new RelevantRuleSelector(),
            new RuleEvaluator());

        _service = new BusinessOperationalProfileService(
            _profiles,
            _businesses,
            eventFactory,
            evaluator);
    }

    private async Task SeedProfileAsync(int locations)
    {
        await _businesses.AddAsync(new Business
        {
            Id = _businessId,
            LegalName = "Test Business"
        });

        await _profiles.AddAsync(new BusinessOperationalProfile
        {
            Id = Guid.NewGuid(),
            BusinessId = _businessId,
            Industry = "Technology",
            LocationCount = locations
        });
    }

    private static UpdateBusinessOperationalProfileRequest CreateRequest(
        int locations,
        string industry = "Technology")
    {
        return new UpdateBusinessOperationalProfileRequest
        {
            Industry = industry,
            LocationCount = locations
        };
    }

    private static Rule CreateRule(params RuleCondition[] conditions)
    {
        return new Rule
        {
            Id = Guid.NewGuid(),
            IsActive = true,
            Conditions = [.. conditions] // Equivalent to new List<RuleCondition>(conditions)
        };
    }

    private static RuleCondition CreateLocationCondition()
    {
        return new RuleCondition
        {
            Field = RuleConditionField.LocationCount,
            Operator = RuleConditionOperator.GreaterThanOrEqual,
            ComparisonValue = "3"
        };
    }

    [Theory]
    [InlineData(2, 5, RuleApplicability.Applicable)]
    [InlineData(5, 2, RuleApplicability.NotApplicable)]
    public async Task Update_LocationChanges_EvaluatesRelevantRule(
    int previousCount,
    int newCount,
    RuleApplicability expected)
    {
        // Arrange
        await SeedProfileAsync(previousCount);

        var rule = CreateRule(CreateLocationCondition());

        await _rules.AddAsync(rule);

        // Act
        var result = await _service
            .UpdateBusinessOperationalProfileAsync(
                _businessId,
                CreateRequest(newCount));

        // Assert
        Assert.Equal(
            RuleEvaluationStatus.Completed,
            result.EvaluationStatus);

        Assert.Equal(newCount, result.Profile.LocationCount);

        Assert.Null(result.EvaluationException);

        var savedEvent = Assert.Single(_profiles.SavedEvents);

        Assert.Equal(_businessId, savedEvent.BusinessId);

        Assert.Equal(
            BusinessEventType.LocationCountChanged,
            savedEvent.EventType);

        var evaluation = Assert.Single(result.RuleEvaluations);

        Assert.Equal(rule.Id, evaluation.RuleId);

        Assert.Equal(expected, evaluation.EvaluationResult.Applicability);

        Assert.Equal(1, _profiles.UpdateCount);

        Assert.Equal(1, _rules.GetAllCount);
    }

    private static RuleCondition CreateIndustryCondition()
    {
        return new RuleCondition
        {
            Field = RuleConditionField.Industry,
            Operator = RuleConditionOperator.Equal,
            ComparisonValue = "Technology"
        };
    }

    [Fact]
    public async Task Update_TwoChangesAffectOneRule_EvaluateItOnce()
    {
        // Arrange
        await SeedProfileAsync(2);

        var rule = CreateRule(
            CreateLocationCondition(),
            CreateIndustryCondition());

        await _rules.AddAsync(rule);

        // Act
        var result = await _service
            .UpdateBusinessOperationalProfileAsync(
                _businessId,
                CreateRequest(5, "Retail"));

        // Assert
        Assert.Equal(
        RuleEvaluationStatus.Completed,
        result.EvaluationStatus);

        Assert.Equal(2, _profiles.SavedEvents.Count);

        Assert.Equal(1, _profiles.UpdateCount);

        Assert.Equal(1, _rules.GetAllCount);

        var evaluation = Assert.Single(result.RuleEvaluations);

        Assert.Equal(rule.Id, evaluation.RuleId);

        Assert.Equal(
            RuleApplicability.NotApplicable,
            evaluation.EvaluationResult.Applicability);
    }

    [Fact]
    public async Task Update_NoRelevantRules_CompletesWithEmptyResults()
    {
        // Arrange
        await SeedProfileAsync(2);

        // No relevant rules for the changes being made, so we don't add any rules to the repository
        var rule = CreateRule(CreateIndustryCondition());

        await _rules.AddAsync(rule);

        // Act
        var result = await _service
            .UpdateBusinessOperationalProfileAsync(
                _businessId,
                CreateRequest(5)); // 5 is a relevant change and here it is for UnionizedEmployees, but the rule is only for Industry, so it should not be evaluated

        // Assert
        Assert.Equal(
            RuleEvaluationStatus.Completed,
            result.EvaluationStatus);

        Assert.Empty(result.RuleEvaluations);

        Assert.Single(_profiles.SavedEvents);

        Assert.Equal(1, _rules.GetAllCount);
    }

    [Fact]
    public async Task Update_UnchangedProfile_SkipsSaveAndEvaluation()
    {
        // Arrange
        await SeedProfileAsync(2);

        // Act
        var result = await _service
            .UpdateBusinessOperationalProfileAsync(
                _businessId,
                CreateRequest(2));

        // Assert
        Assert.Equal(
            RuleEvaluationStatus.NotRequired,
            result.EvaluationStatus);

        Assert.Empty(result.RuleEvaluations);

        Assert.Empty(_profiles.SavedEvents);

        Assert.Equal(0, _profiles.UpdateCount);

        Assert.Equal(0, _rules.GetAllCount);
    }

    [Fact]
    public async Task Update_MissingProfile_ThrowsException()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _service.UpdateBusinessOperationalProfileAsync(
                _businessId,
                CreateRequest(5)));

        Assert.Equal(0, _profiles.UpdateCount);
        Assert.Equal(0, _rules.GetAllCount);
        Assert.Empty(_profiles.SavedEvents);
    }

    [Fact]
    public async Task Update_SaveFails_SkipsEvaluation()
    {
        // Arrange
        await SeedProfileAsync(2);

        var failure = new InvalidOperationException("Save failed");

        _profiles.SaveFailure = failure;

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.UpdateBusinessOperationalProfileAsync(
                _businessId,
                CreateRequest(5)));

        // Assert
        Assert.Same(failure, exception);

        Assert.Equal(1, _profiles.UpdateCount);
        Assert.Equal(0, _rules.GetAllCount);

        Assert.Empty(_profiles.SavedEvents);

        var savedProfile = await _profiles
            .GetByBusinessIdAsync(_businessId);

        Assert.Equal(2, savedProfile?.LocationCount);
    }

    [Fact]
    public async Task Update_EvaluationFails_PreservesSavedChange()
    {
        // Arrange
        await SeedProfileAsync(2);

        var failure = new InvalidOperationException(
            "Rule retrieval failed");

        _rules.ReadFailure = failure;

        // Act
        var result = await _service
            .UpdateBusinessOperationalProfileAsync(
                _businessId,
                CreateRequest(5));

        // Assert
        Assert.Equal(
            RuleEvaluationStatus.Failed,
            result.EvaluationStatus);

        Assert.Same(failure, result.EvaluationException);

        Assert.Equal(1, _profiles.UpdateCount);
        Assert.Equal(1, _rules.GetAllCount);

        Assert.Empty(result.RuleEvaluations);
        Assert.Single(_profiles.SavedEvents);

        var savedProfile = await _profiles
            .GetByBusinessIdAsync(_businessId);

        Assert.Equal(5, savedProfile?.LocationCount);
    }
}
