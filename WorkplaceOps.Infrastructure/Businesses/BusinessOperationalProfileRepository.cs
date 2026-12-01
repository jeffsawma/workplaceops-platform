using Microsoft.EntityFrameworkCore;
using WorkplaceOps.Application.Businesses;
using WorkplaceOps.Domain.Businesses;
using WorkplaceOps.Infrastructure.Persistence;
using WorkplaceOps.Domain.Events;

namespace WorkplaceOps.Infrastructure.Businesses;
public class BusinessOperationalProfileRepository : IBusinessOperationalProfileRepository
{
    private readonly AppDbContext _context;

    public BusinessOperationalProfileRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(BusinessOperationalProfile businessOperationalProfile)
    {
        await _context.BusinessOperationalProfiles.AddAsync(businessOperationalProfile);
        await _context.SaveChangesAsync();
    }

    public async Task<BusinessOperationalProfile?> GetByBusinessIdAsync(Guid businessId)
    {
        return await _context.BusinessOperationalProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(businessOperationalProfile => businessOperationalProfile.BusinessId == businessId);
    }

    public async Task UpdateWithEventsAsync(
    BusinessOperationalProfile profile,
    IReadOnlyList<BusinessEvent> events)
    {
        _context.BusinessOperationalProfiles.Attach(profile);

        var entry = _context.Entry(profile);

        entry.Property(p => p.Industry).IsModified = true;
        entry.Property(p => p.LocationCount).IsModified = true;
        entry.Property(p => p.HasRemoteEmployees).IsModified = true;
        entry.Property(p => p.HasUnionizedEmployees).IsModified = true;

        await _context.BusinessEvents.AddRangeAsync(events);

        await _context.SaveChangesAsync(); // Atomicity
    }
}

