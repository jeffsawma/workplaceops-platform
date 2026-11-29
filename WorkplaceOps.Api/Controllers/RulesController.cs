using Microsoft.AspNetCore.Mvc;
using WorkplaceOps.Application.Rules;

namespace WorkplaceOps.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RulesController : ControllerBase
{
    private readonly RuleService _ruleService;

    public RulesController(RuleService ruleService)
    {
        _ruleService = ruleService;
    }

    // POST: api/rules
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateRule(CreateRuleRequest request)
    {
        var rule = await _ruleService.CreateRuleAsync(request);

        return CreatedAtAction(
            nameof(GetRuleById),
            new { id = rule.Id },
            rule);
    }

    // GET: api/rules
    [HttpGet]
    public async Task<IActionResult> GetRules()
    {
        var rules = await _ruleService.GetAllRulesAsync();

        return Ok(rules);
    }

    // GET: api/rules/{id}
    [HttpGet("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRuleById(Guid id)
    {
        var rule = await _ruleService.GetRuleByIdAsync(id);

        if (rule is null)
        {
            return NotFound();
        }

        return Ok(rule);
    }

    // POST: api/rules/{ruleId}/conditions
    [HttpPost("{ruleId:guid}/conditions")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddCondition(
        Guid ruleId,
        CreateRuleConditionRequest request)
    {
        try
        {
            var condition = await _ruleService.AddConditionAsync(ruleId, request);

            return StatusCode(StatusCodes.Status201Created, condition);
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
    }

    // Basic applicability result
    // GET: api/rules/{ruleId}/evaluate/{businessId}
    [HttpGet("{ruleId:guid}/evaluate/{businessId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> EvaluateRuleForBusiness(
        Guid ruleId,
        Guid businessId)
    {
        try
        {
            var applicability = await _ruleService.EvaluateRuleForBusinessAsync(
                ruleId,
                businessId);

            return Ok(new
            {
                ruleId,
                businessId,
                applicability = applicability.ToString()
            });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
    }

    // Detailed evaluation explanations
    // GET: api/rules/{ruleId}/explain/{businessId}
    [HttpGet("{ruleId:guid}/explain/{businessId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ExplainRuleForBusiness(
        Guid ruleId,
        Guid businessId)
    {
        try
        {
            var result = await _ruleService.ExplainRuleForBusinessAsync(
                ruleId,
                businessId);

            return Ok(new
            {
                ruleId,
                businessId,
                applicability = result.Applicability.ToString(),
                explanation = result.Explanation,
                conditions = result.Conditions.Select(condition => new
                {
                    field = condition.Field.ToString(),
                    @operator = condition.Operator.ToString(),
                    actualValue = condition.ActualValue,
                    expectedValue = condition.ExpectedValue,
                    isSatisfied = condition.IsSatisfied,
                    explanation = condition.Explanation
                })
            });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
    }
}
