using WorkplaceOps.Application.Rules;
using WorkplaceOps.Domain.Businesses;
using WorkplaceOps.Domain.Events;
using WorkplaceOps.Domain.Rules;
using WorkplaceOps.Tests.TestDoubles;

namespace WorkplaceOps.Tests.Rules;

public class BusinessEventRuleEvaluatorTests
{
    private readonly FakeBusinessRepository _businessRepository = new();

    private readonly FakeBusinessOperationalProfileRepository _profileRepository = new();

    private readonly FakeRuleRepository _ruleRepository = new();

    private readonly BusinessEventRuleEvaluator _evaluator;

    public BusinessEventRuleEvaluatorTests()
    {
        _evaluator = new BusinessEventRuleEvaluator(
            _ruleRepository,
            _businessRepository,
            _profileRepository,
            new RelevantRuleSelector(),
            new RuleEvaluator()
        );
    }

    [Fact]
    public async Task EvaluateEventAsync_WhereRelevantRuleMatches_ReturnsApplicableResult()
    {
        // Arrange
        var business = new Business
        {
            Id = Guid.NewGuid(),
            LegalName = "Test Business",
            EmployeeCount = 25
        };

        var profile = new BusinessOperationalProfile
        {
            Id = Guid.NewGuid(),
            BusinessId = business.Id,
            LocationCount = 5
        };

        var rule = new Rule
        {
            Id = Guid.NewGuid(),
            Title = "Multiple Locations Rule",
            IsActive = true,
            Conditions =
            [
                new RuleCondition
                {
                    Field = RuleConditionField.LocationCount,
                    Operator = RuleConditionOperator.GreaterThanOrEqual,
                    ComparisonValue = "3"
                }
            ]
        };

        var businessEvent = new BusinessEvent
        {
            Id = Guid.NewGuid(),
            BusinessId = business.Id,
            EventType = BusinessEventType.LocationCountChanged,
            OccurredAtUtc = DateTime.UtcNow,
            EventData = """
                {"previousValue":2,"newValue":5}
                """
        };

        await _businessRepository.AddAsync(business);
        await _profileRepository.AddAsync(profile);
        await _ruleRepository.AddAsync(rule);

        // Act
        var results = await _evaluator.EvaluateEventsAsync(
            business.Id,
            [businessEvent]
        );

        // Assert
        var result = Assert.Single(results);


        Assert.Equal(rule.Id, result.RuleId);
        Assert.Equal(business.Id, result.BusinessId);

        Assert.Equal(
            RuleApplicability.Applicable,
            result.EvaluationResult.Applicability
        );

        var condition = Assert.Single(
            result.EvaluationResult.Conditions
        );

        Assert.True(condition.IsSatisfied);
        Assert.Equal("5", condition.ActualValue);
        Assert.Equal("3", condition.ExpectedValue);
    }


    [Fact]
    public async Task EvaluateEventsAsync_WhenRelevantRuleDoesNotMatch_ReturnsNotApplicableResult()
    {
        // Arrange
        var business = new Business
        {
            Id = Guid.NewGuid(),
            LegalName = "Test Business"
        };

        var profile = new BusinessOperationalProfile
        {
            Id = Guid.NewGuid(),
            BusinessId = business.Id,
            LocationCount = 2
        };

        var rule = new Rule
        {
            Id = Guid.NewGuid(),
            Title = "Multiple Location Rule",
            IsActive = true,
            Conditions =
            [
                new RuleCondition
                {
                    Field = RuleConditionField.LocationCount,
                    Operator = RuleConditionOperator.GreaterThanOrEqual,
                    ComparisonValue = "3"
                }
            ]
        };

        var businessEvent = new BusinessEvent
        {
            Id = Guid.NewGuid(),
            BusinessId = business.Id,
            EventType = BusinessEventType.LocationCountChanged,
            OccurredAtUtc = DateTime.UtcNow,
            EventData = """
                {"previousValue":5,"newValue":2}
                """
        };

        await _businessRepository.AddAsync(business);
        await _profileRepository.AddAsync(profile);
        await _ruleRepository.AddAsync(rule);

        // Act
        var results = await _evaluator.EvaluateEventsAsync(
            business.Id,
            [businessEvent]
        );

        // Assert
        var result = Assert.Single(results);

        Assert.Equal(rule.Id, result.RuleId);
        Assert.Equal(business.Id, result.BusinessId);

        Assert.Equal(
            RuleApplicability.NotApplicable,
            result.EvaluationResult.Applicability
        );

        var condition = Assert.Single(
            result.EvaluationResult.Conditions
        );

        Assert.False(condition.IsSatisfied);
        Assert.Equal("2", condition.ActualValue);
        Assert.Equal("3", condition.ExpectedValue);
    }


    [Fact]
    public async Task EvaluateEventsAsync_WhenUnrelatedRulesExist_EvaluatesOnlyRelevantRules()
    {
        // Arrange
        var business = new Business
        {
            Id = Guid.NewGuid(),
            LegalName = "Test Business",
            EmployeeCount = 25
        };

        var profile = new BusinessOperationalProfile
        {
            Id = Guid.NewGuid(),
            BusinessId = business.Id,
            LocationCount = 5
        };

        var locationRule = new Rule
        {
            Id = Guid.NewGuid(),
            Title = "Multiple Location Rule",
            IsActive = true,
            Conditions =
            [
                new RuleCondition
                {
                    Field = RuleConditionField.LocationCount,
                    Operator = RuleConditionOperator.GreaterThanOrEqual,
                    ComparisonValue = "3"
                }
            ]
        };

        var employeeRule = new Rule
        {
            Id = Guid.NewGuid(),
            Title = "Employee Count Rule",
            IsActive = true,
            Conditions =
            [
                new RuleCondition
                {
                    Field = RuleConditionField.EmployeeCount,
                    Operator = RuleConditionOperator.GreaterThanOrEqual,
                    ComparisonValue = "20"
                }
            ]
        };

        var businessEvent = new BusinessEvent
        {
            Id = Guid.NewGuid(),
            BusinessId = business.Id,
            EventType = BusinessEventType.LocationCountChanged
        };

        await _businessRepository.AddAsync(business);
        await _profileRepository.AddAsync(profile);
        await _ruleRepository.AddAsync(locationRule);
        await _ruleRepository.AddAsync(employeeRule);

        // Act
        var results = await _evaluator.EvaluateEventsAsync(
            business.Id,
            [businessEvent]
        );

        // Assert
        var result = Assert.Single(results);

        Assert.Equal(locationRule.Id, result.RuleId);
        Assert.Equal(business.Id, result.BusinessId);

        Assert.Equal(
            RuleApplicability.Applicable,
            result.EvaluationResult.Applicability
        );

        Assert.DoesNotContain(
            results,
            evaluation => evaluation.RuleId == employeeRule.Id
        );
    }


    [Fact]
    public async Task EvaluateEventsAsync_WhenInactiveRulesExist_EvaluatesOnlyActiveRules()
    {
        // Arrange
        var business = new Business
        {
            Id = Guid.NewGuid(),
            LegalName = "Test Business"
        };

        var profile = new BusinessOperationalProfile
        {
            Id = Guid.NewGuid(),
            BusinessId = business.Id,
            LocationCount = 5
        };

        var activeRule = new Rule
        {
            Id = Guid.NewGuid(),
            Title = "Active Location Rule",
            IsActive = true,
            Conditions =
            [
                new RuleCondition
                {
                    Field = RuleConditionField.LocationCount,
                    Operator = RuleConditionOperator.GreaterThanOrEqual,
                    ComparisonValue = "3"
                }
            ]
        };

        var inactiveRule = new Rule
        {
            Id = Guid.NewGuid(),
            Title = "Inactive Location Rule",
            IsActive = false,
            Conditions =
            [
                new RuleCondition
                {
                    Field = RuleConditionField.LocationCount,
                    Operator = RuleConditionOperator.GreaterThanOrEqual,
                    ComparisonValue = "3"
                }
            ]
        };

        var businessEvent = new BusinessEvent
        {
            Id = Guid.NewGuid(),
            BusinessId = business.Id,
            EventType = BusinessEventType.LocationCountChanged
        };

        await _businessRepository.AddAsync(business);
        await _profileRepository.AddAsync(profile);
        await _ruleRepository.AddAsync(activeRule);
        await _ruleRepository.AddAsync(inactiveRule);

        // Act
        var results = await _evaluator.EvaluateEventsAsync(
            business.Id,
            [businessEvent]
        );

        // Assert
        var result = Assert.Single(results);

        Assert.Equal(activeRule.Id, result.RuleId);
        Assert.Equal(business.Id, result.BusinessId);

        Assert.Equal(
            RuleApplicability.Applicable,
            result.EvaluationResult.Applicability
        );

        Assert.DoesNotContain(
            results,
            evaluation => evaluation.RuleId == inactiveRule.Id
        );
    }


    [Fact]
    public async Task EvaluateEventsAsync_WhenMultipleRulesAreRelevant_EvaluatesAllRelevantRules()
    {
        // Arrange
        var business = new Business
        {
            Id = Guid.NewGuid(),
            LegalName = "Test Business",
            EmployeeCount = 25
        };

        var profile = new BusinessOperationalProfile
        {
            Id = Guid.NewGuid(),
            BusinessId = business.Id,
            Industry = "Technology",
            LocationCount = 5
        };

        var industryRule = new Rule
        {
            Id = Guid.NewGuid(),
            Title = "Technology Industry Rule",
            IsActive = true,
            Conditions =
            [
                new RuleCondition
                {
                    Field = RuleConditionField.Industry,
                    Operator = RuleConditionOperator.Equal,
                    ComparisonValue = "Technology"
                }
            ]
        };

        var locationRule = new Rule
        {
            Id = Guid.NewGuid(),
            Title = "Multiple Location Rule",
            IsActive = true,
            Conditions =
            [
                new RuleCondition
                {
                    Field = RuleConditionField.LocationCount,
                    Operator = RuleConditionOperator.GreaterThanOrEqual,
                    ComparisonValue = "10"
                }
            ]
        };

        var employeeRule = new Rule
        {
            Id = Guid.NewGuid(),
            Title = "Employee Count Rule",
            IsActive = true,
            Conditions =
            [
                new RuleCondition
                {
                    Field = RuleConditionField.EmployeeCount,
                    Operator = RuleConditionOperator.GreaterThanOrEqual,
                    ComparisonValue = "20"
                }
            ]
        };

        var events = new List<BusinessEvent>
        {
            new()
            {
                Id = Guid.NewGuid(),
                BusinessId = business.Id,
                EventType = BusinessEventType.IndustryChanged
            },
            new()
            {
                Id = Guid.NewGuid(),
                BusinessId = business.Id,
                EventType = BusinessEventType.LocationCountChanged
            }
        };

        await _businessRepository.AddAsync(business);
        await _profileRepository.AddAsync(profile);
        await _ruleRepository.AddAsync(industryRule);
        await _ruleRepository.AddAsync(locationRule);
        await _ruleRepository.AddAsync(employeeRule);

        // Act
        var results = await _evaluator.EvaluateEventsAsync(
            business.Id,
            events
        );

        // Assert
        Assert.Equal(2, results.Count);

        var industryResult = Assert.Single(
            results,
            result => result.RuleId == industryRule.Id
        );

        var locationResult = Assert.Single(
            results,
            result => result.RuleId == locationRule.Id
        );

        Assert.Equal(
            RuleApplicability.Applicable,
            industryResult.EvaluationResult.Applicability
        );

        Assert.Equal(
            RuleApplicability.NotApplicable,
            locationResult.EvaluationResult.Applicability
        );

        Assert.DoesNotContain(
            results,
            result => result.RuleId == employeeRule.Id
        );

        Assert.All(
            results,
            result => Assert.Equal(business.Id, result.BusinessId)
        );
    }


    [Fact]
    public async Task EvaluateEventsAsync_WhenMultipleEventsMatchSameRule_EvaluatesRuleOnce()
    {
        // Arrange
        var business = new Business
        {
            Id = Guid.NewGuid(),
            LegalName = "Test Business"
        };

        var profile = new BusinessOperationalProfile
        {
            Id = Guid.NewGuid(),
            BusinessId = business.Id,
            Industry = "Technology",
            LocationCount = 5
        };

        var rule = new Rule
        {
            Id = Guid.NewGuid(),
            Title = "Technology and Location Rule",
            IsActive = true,
            Conditions =
            [
                new RuleCondition
                {
                    Field = RuleConditionField.Industry,
                    Operator = RuleConditionOperator.Equal,
                    ComparisonValue = "Technology"
                },
                new RuleCondition
                {
                    Field = RuleConditionField.LocationCount,
                    Operator = RuleConditionOperator.GreaterThanOrEqual,
                    ComparisonValue = "3"
                }
            ]
        };

        var events = new List<BusinessEvent>
        {
            new()
            {
                Id = Guid.NewGuid(),
                BusinessId = business.Id,
                EventType = BusinessEventType.IndustryChanged
            },
            new()
            {
                Id = Guid.NewGuid(),
                BusinessId = business.Id,
                EventType = BusinessEventType.LocationCountChanged
            }
        };

        await _businessRepository.AddAsync(business);
        await _profileRepository.AddAsync(profile);
        await _ruleRepository.AddAsync(rule);

        // Act
        var results = await _evaluator.EvaluateEventsAsync(
            business.Id,
            events
        );

        // Assert
        var result = Assert.Single(results);

        Assert.Equal(rule.Id, result.RuleId);
        Assert.Equal(business.Id, result.BusinessId);

        Assert.Equal(
            RuleApplicability.Applicable,
            result.EvaluationResult.Applicability
        );

        Assert.Equal(2, result.EvaluationResult.Conditions.Count);

        Assert.All(
            result.EvaluationResult.Conditions,
            condition => Assert.True(condition.IsSatisfied)
        );
    }

    [Fact]
    public async Task EvaluateEventsAsync_WhenOnlyOneFieldChanges_EvaluatesAllRuleConditions()
    {
        // Arrange
        var business = new Business
        {
            Id = Guid.NewGuid(),
            LegalName = "Test Business",
            EmployeeCount = 15
        };

        var profile = new BusinessOperationalProfile
        {
            Id = Guid.NewGuid(),
            BusinessId = business.Id,
            LocationCount = 5
        };

        var rule = new Rule
        {
            Id = Guid.NewGuid(),
            Title = "Employee and Location Rule",
            IsActive = true,
            Conditions =
            [
                new RuleCondition
                {
                    Field = RuleConditionField.LocationCount,
                    Operator = RuleConditionOperator.GreaterThanOrEqual,
                    ComparisonValue = "3"
                },
                new RuleCondition
                {
                    Field = RuleConditionField.EmployeeCount,
                    Operator = RuleConditionOperator.GreaterThanOrEqual,
                    ComparisonValue = "20"
                }
            ]
        };

        var businessEvent = new BusinessEvent
        {
            Id = Guid.NewGuid(),
            BusinessId = business.Id,
            EventType = BusinessEventType.LocationCountChanged
        };

        await _businessRepository.AddAsync(business);
        await _profileRepository.AddAsync(profile);
        await _ruleRepository.AddAsync(rule);

        // Act
        var results = await _evaluator.EvaluateEventsAsync(
            business.Id,
            [businessEvent]
        );

        // Assert
        var result = Assert.Single(results);

        Assert.Equal(rule.Id, result.RuleId);

        Assert.Equal(
            RuleApplicability.NotApplicable,
            result.EvaluationResult.Applicability
        );

        Assert.Equal(2, result.EvaluationResult.Conditions.Count);

        var locationCondition = Assert.Single(
            result.EvaluationResult.Conditions,
            condition => condition.Field == RuleConditionField.LocationCount
        );

        var employeeCondition = Assert.Single(
            result.EvaluationResult.Conditions,
            condition => condition.Field == RuleConditionField.EmployeeCount
        );

        Assert.True(locationCondition.IsSatisfied);
        Assert.Equal("5", locationCondition.ActualValue);

        Assert.False(employeeCondition.IsSatisfied);
        Assert.Equal("15", employeeCondition.ActualValue);
    }

    [Fact]
    public async Task EvaluateEventsAsync_WhenHistoricalPayloadDiffers_UsesCurrentBusinessState()
    {
        // Arrange
        var business = new Business
        {
            Id = Guid.NewGuid(),
            LegalName = "Test Business"
        };

        var profile = new BusinessOperationalProfile
        {
            Id = Guid.NewGuid(),
            BusinessId = business.Id,
            LocationCount = 8
        };

        var rule = new Rule
        {
            Id = Guid.NewGuid(),
            Title = "Multiple Location Rule",
            IsActive = true,
            Conditions =
            [
                new RuleCondition
                {
                    Field = RuleConditionField.LocationCount,
                    Operator = RuleConditionOperator.GreaterThanOrEqual,
                    ComparisonValue = "7"
                }
            ]
        };

        var businessEvent = new BusinessEvent
        {
            Id = Guid.NewGuid(),
            BusinessId = business.Id,
            EventType = BusinessEventType.LocationCountChanged,
            OccurredAtUtc = DateTime.UtcNow.AddDays(-1),
            EventData = """
                {"previousValue":2,"newValue":5}
                """
        };

        await _businessRepository.AddAsync(business);
        await _profileRepository.AddAsync(profile);
        await _ruleRepository.AddAsync(rule);

        // Act
        var results = await _evaluator.EvaluateEventsAsync(
            business.Id,
            [businessEvent]
        );

        // Assert
        var result = Assert.Single(results);

        Assert.Equal(rule.Id, result.RuleId);
        Assert.Equal(business.Id, result.BusinessId);

        Assert.Equal(
            RuleApplicability.Applicable,
            result.EvaluationResult.Applicability
        );

        var condition = Assert.Single(
            result.EvaluationResult.Conditions
        );

        Assert.True(condition.IsSatisfied);
        Assert.Equal("8", condition.ActualValue);
        Assert.Equal("7", condition.ExpectedValue);
    }

    [Fact]
    public async Task EvaluateEventsAsync_WhenEventsBelongToDifferentBusinesses_ThrowsArgumentException()
    {
        // Arrange
        var firstBusiness = new Business
        {
            Id = Guid.NewGuid(),
            LegalName = "First Business"
        };

        var secondBusiness = new Business
        {
            Id = Guid.NewGuid(),
            LegalName = "Second Business"
        };

        var events = new List<BusinessEvent>
        {
            new()
            {
                Id = Guid.NewGuid(),
                BusinessId = firstBusiness.Id,
                EventType = BusinessEventType.LocationCountChanged
            },
            new()
            {
                Id = Guid.NewGuid(),
                BusinessId = secondBusiness.Id,
                EventType = BusinessEventType.IndustryChanged
            }
        };

        await _businessRepository.AddAsync(firstBusiness);
        await _businessRepository.AddAsync(secondBusiness);

        // Act
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => _evaluator.EvaluateEventsAsync(
                firstBusiness.Id,
                events
            )
        );

        // Assert
        Assert.Equal("events", exception.ParamName);
    }

    [Fact]
    public async Task EvaluateEventsAsync_WhenBusinessDoesNotExist_ThrowsKeyNotFoundException()
    {
        // Arrange
        var businessId = Guid.NewGuid();

        var businessEvent = new BusinessEvent
        {
            Id = Guid.NewGuid(),
            BusinessId = businessId,
            EventType = BusinessEventType.LocationCountChanged
        };

        // Act
        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _evaluator.EvaluateEventsAsync(
                businessId,
                [businessEvent]
            )
        );

        // Assert
        Assert.Equal("Business not found.", exception.Message);
    }

    [Fact]
    public async Task EvaluateEventsAsync_WhenOperationalProfileIsMissing_ReturnsNotApplicableResult()
    {
        // Arrange
        var business = new Business
        {
            Id = Guid.NewGuid(),
            LegalName = "Test Business"
        };

        var rule = new Rule
        {
            Id = Guid.NewGuid(),
            Title = "Multiple Location Rule",
            IsActive = true,
            Conditions =
            [
                new RuleCondition
            {
                Field = RuleConditionField.LocationCount,
                Operator = RuleConditionOperator.GreaterThanOrEqual,
                ComparisonValue = "3"
            }
            ]
        };

        var businessEvent = new BusinessEvent
        {
            Id = Guid.NewGuid(),
            BusinessId = business.Id,
            EventType = BusinessEventType.LocationCountChanged
        };

        await _businessRepository.AddAsync(business);
        await _ruleRepository.AddAsync(rule);

        // Act
        var results = await _evaluator.EvaluateEventsAsync(
            business.Id,
            [businessEvent]
        );

        // Assert
        var result = Assert.Single(results);

        Assert.Equal(rule.Id, result.RuleId);
        Assert.Equal(business.Id, result.BusinessId);

        Assert.Equal(
            RuleApplicability.NotApplicable,
            result.EvaluationResult.Applicability
        );

        var condition = Assert.Single(
            result.EvaluationResult.Conditions
        );

        Assert.False(condition.IsSatisfied);
        Assert.Null(condition.ActualValue);
        Assert.Equal("3", condition.ExpectedValue);
    }

    [Fact]
    public async Task EvaluateEventsAsync_WhenNoEventsExist_ReturnsNoResults()
    {
        // Arrange
        var businessId = Guid.NewGuid();

        // Act
        var results = await _evaluator.EvaluateEventsAsync(
            businessId,
            []
        );

        // Assert
        Assert.Empty(results);
    }
}
