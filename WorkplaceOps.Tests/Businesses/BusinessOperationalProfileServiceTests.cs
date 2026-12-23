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
}
