using WorkplaceOps.Application.Rules;
using WorkplaceOps.Domain.Businesses;

namespace WorkplaceOps.Application.Businesses;

public sealed record BusinessOperationalProfileUpdateResult(
    BusinessOperationalProfile Profile,
    RuleEvaluationStatus EvaluationStatus,
    IReadOnlyList<BusinessEventRuleEvaluationResult> RuleEvaluations,
    Exception? EvaluationException = null
);
