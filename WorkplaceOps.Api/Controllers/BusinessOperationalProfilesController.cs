using Microsoft.AspNetCore.Mvc;
using WorkplaceOps.Application.Businesses;
using WorkplaceOps.Application.Rules;

namespace WorkplaceOps.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BusinessOperationalProfilesController : ControllerBase
{
    private readonly BusinessOperationalProfileService _businessOperationalProfileService;
    private readonly ILogger<BusinessOperationalProfilesController> _logger;

    public BusinessOperationalProfilesController(
        BusinessOperationalProfileService businessOperationalProfileService,
        ILogger<BusinessOperationalProfilesController> logger)
    {
        _businessOperationalProfileService = businessOperationalProfileService;
        _logger = logger;
    }

    // POST: api/businessOperationalProfiles
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateBusinessOperationalProfile(CreateBusinessOperationalProfileRequest request)
    {
        try
        {
            var businessOperationalProfile = await _businessOperationalProfileService.CreateBusinessOperationalProfileAsync(request);

            return CreatedAtAction(
                nameof(GetBusinessOperationalProfileByBusinessId),
                new { businessId = businessOperationalProfile.BusinessId },
                businessOperationalProfile);
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    // GET: api/businessOperationalProfiles/business/{businessId}
    [HttpGet("business/{businessId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBusinessOperationalProfileByBusinessId(Guid businessId)
    {
        var businessOperationalProfile = await _businessOperationalProfileService.GetByBusinessIdAsync(businessId);

        if (businessOperationalProfile is null)
        {
            return NotFound();
        }

        return Ok(businessOperationalProfile);
    }

    // PUT: api/businessOperationalProfiles/business/{businessId}
    [HttpPut("business/{businessId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateBusinessOperationalProfile(
    Guid businessId,
    UpdateBusinessOperationalProfileRequest request)
    {
        try
        {
            var result = await _businessOperationalProfileService
                .UpdateBusinessOperationalProfileAsync(businessId, request);

            Response.Headers["X-Rule-Evaluation-Status"] =
                result.EvaluationStatus.ToString();

            if (result.EvaluationStatus == RuleEvaluationStatus.Failed)
            {
                _logger.LogError(
                    result.EvaluationException,
                    "Rule evaluation failed for business {BusinessId} after saving the operational profile.",
                    businessId);
            }
            else if (result.EvaluationStatus == RuleEvaluationStatus.Completed)
            {
                _logger.LogInformation(
                    "Evaluated {RuleCount} rules for business {BusinessId}.",
                    result.RuleEvaluations.Count,
                    businessId);

                foreach (var evaluation in result.RuleEvaluations)
                {
                    _logger.LogInformation(
                        "Rule {RuleId} for business {BusinessId} returned {Applicability}.",
                        evaluation.RuleId,
                        businessId,
                        evaluation.EvaluationResult.Applicability);
                }
            }

            return Ok(result.Profile);
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
    }
}
