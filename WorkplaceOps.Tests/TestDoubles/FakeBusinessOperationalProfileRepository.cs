using WorkplaceOps.Application.Businesses;
using WorkplaceOps.Domain.Businesses;
using WorkplaceOps.Domain.Events;

namespace WorkplaceOps.Tests.TestDoubles;

public class FakeBusinessOperationalProfileRepository
    : IBusinessOperationalProfileRepository
{
    private readonly Dictionary<Guid, BusinessOperationalProfile> _profiles = [];
    private readonly List<BusinessEvent> _savedEvents = [];

    public IReadOnlyList<BusinessEvent> SavedEvents => _savedEvents;

    public int UpdateCount { get; private set; }

    public Exception? SaveFailure { get; set; }

    public Task AddAsync(BusinessOperationalProfile profile)
    {
        _profiles.Add(profile.BusinessId, Copy(profile));

        return Task.CompletedTask;
    }

    public Task<BusinessOperationalProfile?> GetByBusinessIdAsync(Guid businessId)
    {
        return Task.FromResult<BusinessOperationalProfile?>(
            _profiles.TryGetValue(businessId, out var profile)
                ? Copy(profile)
                : null);
    }

    public Task UpdateWithEventsAsync(
        BusinessOperationalProfile profile,
        IReadOnlyList<BusinessEvent> events)
    {
        UpdateCount++;

        if (SaveFailure is not null)
        {
            return Task.FromException(SaveFailure);
        }

        _profiles[profile.BusinessId] = Copy(profile);

        _savedEvents.AddRange(events);

        return Task.CompletedTask;
    }

    private static BusinessOperationalProfile Copy(
        BusinessOperationalProfile profile)
    {
        return new BusinessOperationalProfile
        {
            Id = profile.Id,
            BusinessId = profile.BusinessId,
            Industry = profile.Industry,
            LocationCount = profile.LocationCount,
            HasRemoteEmployees = profile.HasRemoteEmployees,
            HasUnionizedEmployees = profile.HasUnionizedEmployees,
            CreatedAtUtc = profile.CreatedAtUtc
        };
    }
}
