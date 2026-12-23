using WorkplaceOps.Application.Rules;
using WorkplaceOps.Domain.Rules;

namespace WorkplaceOps.Tests.TestDoubles;

public class FakeRuleRepository : IRuleRepository
{
    private readonly List<Rule> _rules = [];

    public int GetAllCount { get; private set; }

    public Exception? ReadFailure { get; set; }

    public Task AddAsync(Rule rule)
    {
        _rules.Add(rule);

        return Task.CompletedTask;
    }

    public Task<List<Rule>> GetAllAsync()
    {
        GetAllCount++;

        if (ReadFailure is not null)
        {
            return Task.FromException<List<Rule>>(ReadFailure);
        }

        return Task.FromResult(_rules.ToList());
    }

    public Task<Rule?> GetByIdAsync(Guid id)
    {
        var rule = _rules.FirstOrDefault(r => r.Id == id);

        return Task.FromResult(rule);
    }

    public Task AddConditionAsync(RuleCondition condition)
    {
        var rule = _rules.FirstOrDefault(r => r.Id == condition.RuleId);

        if (rule is null)
        {
            throw new KeyNotFoundException("Rule not found.");
        }

        rule.Conditions.Add(condition);

        return Task.CompletedTask;
    }
}
