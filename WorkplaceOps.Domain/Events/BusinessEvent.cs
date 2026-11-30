using WorkplaceOps.Domain.Businesses;

namespace WorkplaceOps.Domain.Events;

public class BusinessEvent
{
    public Guid Id { get; set; } // PK 
    public Guid BusinessId { get; set; } // FK for Business
    public BusinessEventType EventType { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    public string? EventData { get; set; } // Payload

    // Navigation relationship
    public Business? Business { get; set; }
}
