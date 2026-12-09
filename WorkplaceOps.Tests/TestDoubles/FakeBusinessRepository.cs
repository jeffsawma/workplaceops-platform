using WorkplaceOps.Application.Businesses;
using WorkplaceOps.Domain.Businesses;

namespace WorkplaceOps.Tests.TestDoubles;

public class FakeBusinessRepository : IBusinessRepository
{
    private readonly List<Business> _businesses = [];

    public Task AddAsync(Business business)
    {
        _businesses.Add(business);

        return Task.CompletedTask; // Returns a completed task without a result
    }

    public Task<List<Business>> GetAllAsync()
    {
        return Task.FromResult(_businesses.ToList()); // Returns a completed task containing a result
    }

    public Task<Business?> GetByIdAsync(Guid id)
    {
        var business = _businesses.FirstOrDefault(b => b.Id == id);

        return Task.FromResult(business);
    }
}

// FakeBusinessRepository is a fake repository implementation of the IBusinessRepository interface. It is used for testing purposes and provides in-memory storage for Business entities
