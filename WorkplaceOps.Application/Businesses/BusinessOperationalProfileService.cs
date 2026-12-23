using WorkplaceOps.Domain.Businesses;
using WorkplaceOps.Application.Rules;

namespace WorkplaceOps.Application.Businesses;

public class BusinessOperationalProfileService
{
    private readonly IBusinessOperationalProfileRepository _businessOperationalProfileRepository;
    private readonly IBusinessRepository _businessRepository;
    private readonly BusinessOperationalProfileEventFactory _eventFactory;
    private readonly BusinessEventRuleEvaluator _businessEventRuleEvaluator;

    public BusinessOperationalProfileService(
        IBusinessOperationalProfileRepository businessOperationalProfileRepository,
        IBusinessRepository businessRepository,
        BusinessOperationalProfileEventFactory eventFactory,
        BusinessEventRuleEvaluator businessEventRuleEvaluator)
    {
        _businessOperationalProfileRepository = businessOperationalProfileRepository;

        _businessRepository = businessRepository;

        _eventFactory = eventFactory;

        _businessEventRuleEvaluator = businessEventRuleEvaluator;
    }

    public async Task<BusinessOperationalProfile> CreateBusinessOperationalProfileAsync(
        CreateBusinessOperationalProfileRequest request)
    {
        var business = await _businessRepository.GetByIdAsync(request.BusinessId);

        if (business is null)
        {
            throw new KeyNotFoundException(
                "The specified business does not exist.");
        }

        var existingProfile = await _businessOperationalProfileRepository.GetByBusinessIdAsync(request.BusinessId);

        if (existingProfile is not null)
        {
            throw new InvalidOperationException(
                "An operational profile already exists for this business.");
        }

        var profile = new BusinessOperationalProfile
        {
            Id = Guid.NewGuid(),
            BusinessId = request.BusinessId,
            Industry = request.Industry,
            LocationCount = request.LocationCount,
            HasRemoteEmployees = request.HasRemoteEmployees,
            HasUnionizedEmployees = request.HasUnionizedEmployees,
            CreatedAtUtc = DateTime.UtcNow
        };

        await _businessOperationalProfileRepository.AddAsync(profile);

        return profile;
    }

    public async Task<BusinessOperationalProfile?> GetByBusinessIdAsync(
    Guid businessId)
    {
        return await _businessOperationalProfileRepository.GetByBusinessIdAsync(businessId);
    }

    public async Task<BusinessOperationalProfileUpdateResult> UpdateBusinessOperationalProfileAsync(
    Guid businessId,
    UpdateBusinessOperationalProfileRequest request)
    {
        var profile = await _businessOperationalProfileRepository
            .GetByBusinessIdAsync(businessId);

        if (profile is null)
        {
            throw new KeyNotFoundException(
                "The specified operational profile does not exist.");
        }

        var events = _eventFactory.CreateEvents(profile, request);

        if (events.Count == 0)
        {
            return new BusinessOperationalProfileUpdateResult(
                profile,
                RuleEvaluationStatus.NotRequired,
                []);
        }

        profile.Industry = request.Industry;
        profile.LocationCount = request.LocationCount;
        profile.HasRemoteEmployees = request.HasRemoteEmployees;
        profile.HasUnionizedEmployees = request.HasUnionizedEmployees;

        await _businessOperationalProfileRepository
            .UpdateWithEventsAsync(profile, events);

        try
        {
            var evaluations = await _businessEventRuleEvaluator
                .EvaluateEventsAsync(businessId, events);

            return new BusinessOperationalProfileUpdateResult(
                profile,
                RuleEvaluationStatus.Completed,
                evaluations);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return new BusinessOperationalProfileUpdateResult(
                profile,
                RuleEvaluationStatus.Failed,
                [],
                exception);
        }
    }
}
