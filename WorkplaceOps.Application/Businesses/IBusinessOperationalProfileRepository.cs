using WorkplaceOps.Domain.Businesses;
using WorkplaceOps.Domain.Events;

namespace WorkplaceOps.Application.Businesses
{
    public interface IBusinessOperationalProfileRepository
    {
        Task AddAsync(BusinessOperationalProfile businessOperationalProfile);

        Task<BusinessOperationalProfile?> GetByBusinessIdAsync(Guid businessId); // Finding the profile that belongs to one specific business

        Task UpdateWithEventsAsync(
            BusinessOperationalProfile profile,
            IReadOnlyList<BusinessEvent> events);
    }
}
