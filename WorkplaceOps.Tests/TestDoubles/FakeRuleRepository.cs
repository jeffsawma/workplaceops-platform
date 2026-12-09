using WorkplaceOps.Application.Rules;
using WorkplaceOps.Domain.Rules;

namespace WorkplaceOps.Tests.TestDoubles;

public class FakeRuleRepository : IRuleRepository
{
    private readonly List<Rule> _rules = [];

    public Task AddAsync(Rule rule)
    {
        _rules.Add(rule);
        return Task.CompletedTask;
    }

    public Task<List<Rule>> GetAllAsync()
    {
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

// Simulating the relationship between a Rule and its RuleCondition entities without requiring EF Core or SQL Server
