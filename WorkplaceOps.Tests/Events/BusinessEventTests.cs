using System.Text.Json;
using WorkplaceOps.Domain.Businesses;
using WorkplaceOps.Domain.Events;

namespace WorkplaceOps.Tests.Events;

public class BusinessEventTests
{
    [Fact]
    public void BusinessEvent_StoresExpectedEventInformation()
    {
        var business = new Business
        {
            Id = Guid.NewGuid(),
            LegalName = "Test Business"
        };

        var occurredAtUtc = DateTime.UtcNow;

        var businessEvent = new BusinessEvent
        {
            Id = Guid.NewGuid(),
            BusinessId = business.Id,
            EventType = BusinessEventType.EmployeeCountChanged,
            OccurredAtUtc = occurredAtUtc,
            EventData = """
                {
                    "previousEmployeeCount": 19,
                    "newEmployeeCount": 25
                }
                """,
            Business = business
        };

        Assert.NotEqual(Guid.Empty, businessEvent.Id);
        Assert.Equal(business.Id, businessEvent.BusinessId);

        Assert.Equal(
            BusinessEventType.EmployeeCountChanged,
            businessEvent.EventType
        );

        Assert.Equal(occurredAtUtc, businessEvent.OccurredAtUtc);
        Assert.NotNull(businessEvent.EventData);
        Assert.Same(business, businessEvent.Business);
    }

    [Fact]
    public void BusinessEvent_EventDataContainsExpectedEmployeeCountChange()
    {
        var businessEvent = new BusinessEvent
        {
            EventType = BusinessEventType.EmployeeCountChanged,
            EventData = """
                {
                    "previousEmployeeCount": 19,
                    "newEmployeeCount": 25
                }
                """
        };

        Assert.NotNull(businessEvent.EventData);

        using var document = JsonDocument.Parse(businessEvent.EventData);

        var root = document.RootElement;

        Assert.Equal(
            19,
            root.GetProperty("previousEmployeeCount").GetInt32()
        );

        Assert.Equal(
            25,
            root.GetProperty("newEmployeeCount").GetInt32()
        );
    }

    [Fact]
    public void Business_CanContainMultipleBusinessEvents()
    {
        var business = new Business
        {
            Id = Guid.NewGuid(),
            LegalName = "Test Business"
        };

        var firstEvent = new BusinessEvent
        {
            Id = Guid.NewGuid(),
            BusinessId = business.Id,
            EventType = BusinessEventType.EmployeeCountChanged,
            Business = business
        };

        var secondEvent = new BusinessEvent
        {
            Id = Guid.NewGuid(),
            BusinessId = business.Id,
            EventType = BusinessEventType.LocationCountChanged,
            Business = business
        };

        business.BusinessEvents.Add(firstEvent);
        business.BusinessEvents.Add(secondEvent);

        Assert.Equal(2, business.BusinessEvents.Count);

        Assert.Contains(firstEvent, business.BusinessEvents);
        Assert.Contains(secondEvent, business.BusinessEvents);

        Assert.All(business.BusinessEvents, businessEvent =>
        {
            Assert.Equal(business.Id, businessEvent.BusinessId);
            Assert.Same(business, businessEvent.Business);
        });
    }
}
