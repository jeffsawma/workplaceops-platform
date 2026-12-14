using WorkplaceOps.Application.Rules;
using WorkplaceOps.Domain.Events;
using WorkplaceOps.Domain.Rules;

namespace WorkplaceOps.Tests.Rules;

public class RelevantRuleSelectorTests
{
    private readonly RelevantRuleSelector _selector = new();

    [Fact]
    public void SelectRelevantRules_WhenEventMatchesConditionField_ReturnsRule()
    {
        var rule = new Rule
        {
            Id = Guid.NewGuid(),
            IsActive = true,
            Conditions =
            [
                new RuleCondition
                {
                    Field = RuleConditionField.LocationCount
                }
            ]
        };

        var businessEvent = new BusinessEvent
        {
            EventType = BusinessEventType.LocationCountChanged
        };

        var relevantRules = _selector.SelectRelevantRules(
            [rule],
            [businessEvent]
        );

        var selectedRule = Assert.Single(relevantRules);

        Assert.Same(rule, selectedRule);
    }

    [Fact]
    public void SelectRelevantRules_WhenEventDoesNotMatchConditionField_ReturnsNoRule()
    {
        var rule = new Rule
        {
            Id = Guid.NewGuid(),
            IsActive = true,
            Conditions =
            [
                new RuleCondition
                {
                    Field = RuleConditionField.EmployeeCount
                }
            ]
        };

        var businessEvent = new BusinessEvent
        {
            EventType = BusinessEventType.LocationCountChanged
        };

        var relevantRules = _selector.SelectRelevantRules(
            [rule],
            [businessEvent]
        );

        Assert.Empty(relevantRules);
    }

    // Passing
    [Theory]
    [InlineData(BusinessEventType.EmployeeCountChanged,
        RuleConditionField.EmployeeCount)]
    [InlineData(BusinessEventType.IndustryChanged,
        RuleConditionField.Industry)]
    [InlineData(BusinessEventType.LocationCountChanged,
        RuleConditionField.LocationCount)]
    [InlineData(BusinessEventType.RemoteEmployeesStatusChanged,
        RuleConditionField.HasRemoteEmployees)]
    [InlineData(BusinessEventType.UnionizedEmployeesStatusChanged,
        RuleConditionField.HasUnionizedEmployees)]
    public void SelectRelevantRules_WhenEventTypeMapsToField_ReturnsMatchingRule(
        BusinessEventType eventType,
        RuleConditionField field)
    {
        var rule = new Rule
        {
            Id = Guid.NewGuid(),
            IsActive = true,
            Conditions =
            [
                new RuleCondition
                {
                    Field = field
                }
            ]
        };

        var businessEvent = new BusinessEvent
        {
            EventType = eventType
        };

        var relevantRules = _selector.SelectRelevantRules(
            [rule],
            [businessEvent]
        );

        Assert.Same(rule, Assert.Single(relevantRules));
    }

    [Fact]
    public void SelectedRelevantRules_WhenMatchingRuleIsInactive_ReturnsNoRules()
    {
        var rule = new Rule
        {
            Id = Guid.NewGuid(),
            IsActive = false,
            Conditions =
            [
                new RuleCondition
                {
                    Field = RuleConditionField.LocationCount
                }
            ]
        };

        var businessEvent = new BusinessEvent
        {
            EventType = BusinessEventType.LocationCountChanged
        };

        var relevantRules = _selector.SelectRelevantRules(
            [rule],
            [businessEvent]
        );

        Assert.Empty(relevantRules);
    }

    [Fact]
    public void SelectRelevantRules_WhenMultipleEventsMatchSameRule_ReturnsRuleOnce()
    {
        var rule = new Rule
        {
            Id = Guid.NewGuid(),
            IsActive = true,
            Conditions =
            [
                new RuleCondition
                {
                    Field = RuleConditionField.Industry
                },
                new RuleCondition
                {
                    Field = RuleConditionField.LocationCount
                }
            ]
        };

        var events = new List<BusinessEvent>
        {
            new()
            {
                EventType = BusinessEventType.IndustryChanged
            },
            new()
            {
                EventType = BusinessEventType.LocationCountChanged
            },
            new()
            {
                EventType = BusinessEventType.LocationCountChanged
            }
        };

        var relevantRules = _selector.SelectRelevantRules(
            [rule],
            events
        );

        Assert.Same(rule, Assert.Single(relevantRules));
    }

    [Fact]
    public void SelectRelevantRules_WhenMultipleRulesMatch_ReturnsOnlyRelevantRules()
    {
        var industryRule = new Rule
        {
            Id = Guid.NewGuid(),
            IsActive = true,
            Conditions =
            [
                new RuleCondition
                {
                    Field = RuleConditionField.Industry
                }
            ]
        };

        var locationRule = new Rule
        {
            Id = Guid.NewGuid(),
            IsActive = true,
            Conditions =
            [
                new RuleCondition
                {
                    Field = RuleConditionField.LocationCount
                }
            ]
        };

        var employeeRule = new Rule
        {
            Id = Guid.NewGuid(),
            IsActive = true,
            Conditions =
            [
                new RuleCondition
                {
                    Field = RuleConditionField.EmployeeCount
                }
            ]
        };

        var events = new List<BusinessEvent>
        {
            new()
            {
                EventType = BusinessEventType.IndustryChanged
            },
            new()
            {
                EventType = BusinessEventType.LocationCountChanged
            }
        };

        var relevantRules = _selector.SelectRelevantRules(
            [industryRule, locationRule, employeeRule],
            events
        );

        Assert.Equal(2, relevantRules.Count);

        Assert.Contains(industryRule, relevantRules);
        Assert.Contains(locationRule, relevantRules);
        Assert.DoesNotContain(employeeRule, relevantRules);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(999)]
    public void SelectRelevantRules_WhenEventTypeIsUnsupported_ReturnsNoRules(
        int eventType)
    {
        var rule = new Rule
        {
            IsActive = true,
            Conditions =
            [
                new RuleCondition
                {
                    Field = RuleConditionField.EmployeeCount
                }
            ]
        };

        var businessEvent = new BusinessEvent
        {
            EventType = (BusinessEventType)eventType
        };

        var relevantRules = _selector.SelectRelevantRules(
            [rule],
            [businessEvent]
        );

        Assert.Empty(relevantRules);
    }

    [Fact]
    public void SelectRelevantRules_WhenNoEventsExist_ReturnsNoRules()
    {
        var rule = new Rule
        {
            IsActive = true,
            Conditions =
            [
                new RuleCondition
                {
                    Field = RuleConditionField.Industry
                }
            ]
        };

        var relevantRules = _selector.SelectRelevantRules(
            [rule],
            []
        );

        Assert.Empty(relevantRules);
    }

    [Fact]
    public void SelectRelevantRules_WhenRuleHasNoConditions_ReturnsNoRules()
    {
        var rule = new Rule
        {
            IsActive = true,
            Conditions = []
        };

        var businessEvent = new BusinessEvent
        {
            EventType = BusinessEventType.IndustryChanged
        };

        var relevantRules = _selector.SelectRelevantRules(
            [rule],
            [businessEvent]
        );

        Assert.Empty(relevantRules);
    }

    [Fact]
    public void SelectRelevantRules_WhenNoRulesExist_ReturnsNoRules()
    {
        var businessEvent = new BusinessEvent
        {
            EventType = BusinessEventType.IndustryChanged
        };

        var relevantRules = _selector.SelectRelevantRules(
            [],
            [businessEvent]
        );

        Assert.Empty(relevantRules);
    }
}


