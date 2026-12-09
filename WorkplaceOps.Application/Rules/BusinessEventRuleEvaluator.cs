using WorkplaceOps.Application.Businesses;
using WorkplaceOps.Domain.Events;

namespace WorkplaceOps.Application.Rules;

public class BusinessEventRuleEvaluator
{
    private readonly IRuleRepository _ruleRepository;
    private readonly IBusinessRepository _businessRepository;
    private readonly IBusinessOperationalProfileRepository _profileRepository;
    private readonly RelevantRuleSelector _relevantRuleSelector;
    private readonly RuleEvaluator _ruleEvaluator;

    public BusinessEventRuleEvaluator(
        IRuleRepository ruleRepository,
        IBusinessRepository businessRepository,
        IBusinessOperationalProfileRepository profileRepository,
        RelevantRuleSelector relevantRuleSelector,
        RuleEvaluator ruleEvaluator)
    {
        _ruleRepository = ruleRepository;
        _businessRepository = businessRepository;
        _profileRepository = profileRepository;
        _relevantRuleSelector = relevantRuleSelector;
        _ruleEvaluator = ruleEvaluator;
    }

    public async Task<IReadOnlyList<BusinessEventRuleEvaluationResult>> EvaluateEventsAsync(
        Guid businessId,
        IReadOnlyList<BusinessEvent> events)
    {
        if (events.Count == 0)
        {
            return [];
        }

        if (events.Any(e => e.BusinessId != businessId))
        {
            throw new ArgumentException(
                "All events must belong to the affected business!",
                nameof(events));
        }

        var business = await _businessRepository.GetByIdAsync(businessId);

        if (business == null)
        {
            throw new KeyNotFoundException("Business not found.");
        }

        var profile = await _profileRepository.GetByBusinessIdAsync(businessId);

        var rules = await _ruleRepository.GetAllAsync();

        var relevantRules = _relevantRuleSelector.SelectRelevantRules(rules, events);

        var results = new List<BusinessEventRuleEvaluationResult>();

        foreach (var rule in relevantRules)
        {
            var evaluationResult = _ruleEvaluator.EvaluateWithExplanation(
                rule,
                business,
                profile
            );

            results.Add(new BusinessEventRuleEvaluationResult(
                rule.Id,
                businessId,
                evaluationResult
            ));
        }

        return results;
    }
}
