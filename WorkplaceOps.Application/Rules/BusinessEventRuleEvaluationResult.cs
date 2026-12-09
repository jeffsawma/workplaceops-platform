namespace WorkplaceOps.Application.Rules;

public sealed record BusinessEventRuleEvaluationResult(
    Guid RuleId,
    Guid BusinessId,
    RuleEvaluationResult EvaluationResult
);
