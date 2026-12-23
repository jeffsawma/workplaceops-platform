using static System.Runtime.InteropServices.JavaScript.JSType;

namespace WorkplaceOps.Application.Rules;

public enum RuleEvaluationStatus
{
    NotRequired = 0,
    Completed = 1,
    Failed = 2
}

// NotRequired: No relevant profile changes occurred, so no evaluation was needed
// Completed: Rule evaluation completed successfully, even if no relevant rules were found
// Failed: The profile and events were saved, but subsequent rule evaluation failed

