using WorkplaceOps.Domain.Businesses;
using WorkplaceOps.Domain.Events;

namespace WorkplaceOps.Application.Businesses;

public class BusinessOperationalProfileChangeDetector
{
    public IReadOnlyList<BusinessEventType> DetectChanges(
        BusinessOperationalProfile existingProfile,
        UpdateBusinessOperationalProfileRequest request)
    {
        var changes = new List<BusinessEventType>();

        if (!string.Equals(
            existingProfile.Industry,
            request.Industry,
            StringComparison.OrdinalIgnoreCase))
        {
            changes.Add(BusinessEventType.IndustryChanged);
        }

        if (existingProfile.LocationCount != request.LocationCount)
        {
            changes.Add(BusinessEventType.LocationCountChanged);
        }

        if (existingProfile.HasRemoteEmployees != request.HasRemoteEmployees)
        {
            changes.Add(BusinessEventType.RemoteEmployeesStatusChanged);
        }

        if (existingProfile.HasUnionizedEmployees != request.HasUnionizedEmployees)
        {
            changes.Add(BusinessEventType.UnionizedEmployeesStatusChanged);
        }

        return changes;
    }
}

// This method doesn't modify the exsisting profile, create actual BusinessEvent entities or interact wth SQL Server,
// Its sole purpose is to identify relevant changes
