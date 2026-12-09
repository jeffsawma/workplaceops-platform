using WorkplaceOps.Application.Businesses;
using WorkplaceOps.Domain.Businesses;
using WorkplaceOps.Domain.Events;

namespace WorkplaceOps.Tests.TestDoubles;

public class FakeBusinessOperationalProfileRepository : IBusinessOperationalProfileRepository
{
    private readonly List<BusinessOperationalProfile> _profiles = [];

    public Task AddAsync(BusinessOperationalProfile profile)
    {
        _profiles.Add(profile);

        return Task.CompletedTask;
    }

    public Task<BusinessOperationalProfile?> GetByBusinessIdAsync(Guid businessId)
    {
        var profile = _profiles.FirstOrDefault(p => p.BusinessId == businessId);

        return Task.FromResult(profile);
    }

    public Task UpdateWithEventsAsync(BusinessOperationalProfile profile, IReadOnlyList<BusinessEvent> events)
    {
        throw new NotSupportedException();
    }
}
