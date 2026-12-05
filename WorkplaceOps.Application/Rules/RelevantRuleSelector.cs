using WorkplaceOps.Domain.Events;
using WorkplaceOps.Domain.Rules;

namespace WorkplaceOps.Application.Rules;

public class RelevantRuleSelector
{

    public IReadOnlyList<Rule> SelectRelevantRules(
        IEnumerable<Rule> rules,
        IEnumerable<BusinessEvent> events)
    {
        var affectedFields = events
            .Select(businessEvent => GetAffectedField(businessEvent.EventType))
            .Where(field => field.HasValue)
            .Select(field => field.GetValueOrDefault())
            .ToHashSet();

        return rules
            .Where(rule =>
                rule.IsActive &&
                rule.Conditions.Any(condition =>
                    affectedFields.Contains(condition.Field)))
            .ToList();
    }


    private static RuleConditionField? GetAffectedField(
        BusinessEventType eventType)
    {
        return eventType switch
        {
            BusinessEventType.EmployeeCountChanged =>
                RuleConditionField.EmployeeCount,

            BusinessEventType.IndustryChanged =>
                RuleConditionField.Industry,

            BusinessEventType.LocationCountChanged =>
                RuleConditionField.LocationCount,

            BusinessEventType.RemoteEmployeesStatusChanged =>
                RuleConditionField.HasRemoteEmployees,

            BusinessEventType.UnionizedEmployeesStatusChanged =>
                RuleConditionField.HasUnionizedEmployees,

            _ => null
        };
    }
}


