using System.Text.Json;
using WorkplaceOps.Domain.Businesses;
using WorkplaceOps.Domain.Events;

namespace WorkplaceOps.Application.Businesses;

public class BusinessOperationalProfileEventFactory
{
    private readonly BusinessOperationalProfileChangeDetector _changeDetector;

    public BusinessOperationalProfileEventFactory(
        BusinessOperationalProfileChangeDetector changeDetector)
    {
        _changeDetector = changeDetector;
    }

    public IReadOnlyList<BusinessEvent> CreateEvents(
    BusinessOperationalProfile existingProfile,
    UpdateBusinessOperationalProfileRequest request)
    {
        var changes = _changeDetector.DetectChanges(
            existingProfile,
            request
        );

        var events = new List<BusinessEvent>();

        var occurredAtUtc = DateTime.UtcNow;

        foreach (var change in changes)
        {
            var businessEvent = change switch
            {
                BusinessEventType.IndustryChanged =>
                    CreateEvent(
                        existingProfile.BusinessId,
                        change,
                        existingProfile.Industry,
                        request.Industry,
                        occurredAtUtc),

                BusinessEventType.LocationCountChanged =>
                    CreateEvent(
                        existingProfile.BusinessId,
                        change,
                        existingProfile.LocationCount,
                        request.LocationCount,
                        occurredAtUtc),

                BusinessEventType.RemoteEmployeesStatusChanged =>
                    CreateEvent(
                        existingProfile.BusinessId,
                        change,
                        existingProfile.HasRemoteEmployees,
                        request.HasRemoteEmployees,
                        occurredAtUtc),

                BusinessEventType.UnionizedEmployeesStatusChanged =>
                    CreateEvent(
                        existingProfile.BusinessId,
                        change,
                        existingProfile.HasUnionizedEmployees,
                        request.HasUnionizedEmployees,
                        occurredAtUtc),

                _ => throw new InvalidOperationException(
                    $"Unsupported operational profile change: {change}")
            };

            events.Add(businessEvent);
        }

        return events;
    }

    private static BusinessEvent CreateEvent<T>(
        Guid businessId,
        BusinessEventType eventType,
        T previousValue,
        T newValue,
        DateTime occurredAtUtc)
    {
        return new BusinessEvent
        {
            Id = Guid.NewGuid(),
            BusinessId = businessId,
            EventType = eventType,
            OccurredAtUtc = occurredAtUtc,
            EventData = JsonSerializer.Serialize(new
            {
                previousValue,
                newValue
            })
        };
    }
}
