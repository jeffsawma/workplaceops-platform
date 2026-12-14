using System.Text.Json;
using WorkplaceOps.Application.Businesses;
using WorkplaceOps.Domain.Businesses;
using WorkplaceOps.Domain.Events;

namespace WorkplaceOps.Tests.Businesses;

public class BusinessOperationalProfileEventFactoryTests
{
    private readonly BusinessOperationalProfileEventFactory _eventFactory =
        new(new BusinessOperationalProfileChangeDetector());

    [Fact]
    public void CreateEvents_WhenProfileIsUnchanged_ReturnsNoEvents()
    {
        var existingProfile = new BusinessOperationalProfile
        {
            Industry = "Technology",
            LocationCount = 2,
            HasRemoteEmployees = true
        };

        var request = new UpdateBusinessOperationalProfileRequest
        {
            Industry = "Technology",
            LocationCount = 2,
            HasRemoteEmployees = true
        };

        var events = _eventFactory.CreateEvents(existingProfile, request);

        Assert.Empty(events);
    }

    [Fact]
    public void CreateEvents_WhenLocationCountChanges_CreatesExpectedEvent()
    {
        var existingProfile = new BusinessOperationalProfile
        {
            BusinessId = Guid.NewGuid(),
            LocationCount = 2
        };

        var request = new UpdateBusinessOperationalProfileRequest
        {
            LocationCount = 5
        };

        var events = _eventFactory.CreateEvents(existingProfile, request);

        var businessEvent = Assert.Single(events);

        Assert.NotEqual(Guid.Empty, businessEvent.Id);
        Assert.Equal(existingProfile.BusinessId, businessEvent.BusinessId);
        Assert.Equal(BusinessEventType.LocationCountChanged, businessEvent.EventType);
        Assert.Equal(DateTimeKind.Utc, businessEvent.OccurredAtUtc.Kind);

        Assert.NotNull(businessEvent.EventData);

        using var document = JsonDocument.Parse(businessEvent.EventData);

        Assert.Equal(2, document.RootElement.GetProperty("previousValue").GetInt32());

        Assert.Equal(5, document.RootElement.GetProperty("newValue").GetInt32());
    }

    [Fact]
    public void CreateEvents_WhenAllPropertiesChange_CreatesFourEvents()
    {
        var existingProfile = new BusinessOperationalProfile
        {
            BusinessId = Guid.NewGuid(),
            Industry = "Retail",
            LocationCount = 2,
            HasRemoteEmployees = false,
            HasUnionizedEmployees = true
        };

        var request = new UpdateBusinessOperationalProfileRequest
        {
            Industry = "Technology",
            LocationCount = 5,
            HasRemoteEmployees = true,
            HasUnionizedEmployees = false
        };

        var events = _eventFactory.CreateEvents(existingProfile, request);

        Assert.Equal(4, events.Count);

        Assert.Contains(events, e => e.EventType == BusinessEventType.IndustryChanged);

        Assert.Contains(events, e => e.EventType == BusinessEventType.LocationCountChanged);

        Assert.Contains(events, e => e.EventType == BusinessEventType.RemoteEmployeesStatusChanged);

        Assert.Contains(events, e => e.EventType == BusinessEventType.UnionizedEmployeesStatusChanged);

        Assert.All(events, e =>
        {
            Assert.NotEqual(Guid.Empty, e.Id);
            Assert.Equal(existingProfile.BusinessId, e.BusinessId);
            Assert.Equal(DateTimeKind.Utc, e.OccurredAtUtc.Kind);
            Assert.NotNull(e.EventData);
        });

        Assert.Equal(4, events.Select(e => e.Id).Distinct().Count());

        Assert.Single(events.Select(e => e.OccurredAtUtc).Distinct());
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void CreateEvents_WhenEmployeeStatusesChange_CreatesExpectedPayloads(
        bool previousStatus,
        bool newStatus)
    {
        var existingProfile = new BusinessOperationalProfile
        {
            BusinessId = Guid.NewGuid(),
            LocationCount = 2,
            HasRemoteEmployees = previousStatus,
            HasUnionizedEmployees = previousStatus
        };

        var request = new UpdateBusinessOperationalProfileRequest
        {
            LocationCount = 2,
            HasRemoteEmployees = newStatus,
            HasUnionizedEmployees = newStatus
        };

        var events = _eventFactory.CreateEvents(existingProfile, request);

        Assert.Equal(2, events.Count);

        Assert.Contains(events, e =>
            e.EventType == BusinessEventType.RemoteEmployeesStatusChanged);

        Assert.Contains(events, e =>
            e.EventType == BusinessEventType.UnionizedEmployeesStatusChanged);

        Assert.All(events, businessEvent =>
        {
            Assert.NotNull(businessEvent.EventData);

            using var document = JsonDocument.Parse(businessEvent.EventData);

            Assert.Equal(
                previousStatus,
                document.RootElement.GetProperty("previousValue").GetBoolean()
            );

            Assert.Equal(
                newStatus,
                document.RootElement.GetProperty("newValue").GetBoolean()
            );
        });
    }

    [Theory]
    [InlineData(null, "Technology")]
    [InlineData("Technology", null)]
    public void CreateEvents_WhenIndustryChanges_CreatesExpectedPayload(
        string? previousIndustry,
        string? newIndustry)
    {
        var existingProfile = new BusinessOperationalProfile
        {
            BusinessId = Guid.NewGuid(),
            Industry = previousIndustry,
            LocationCount = 2
        };

        var request = new UpdateBusinessOperationalProfileRequest
        {
            Industry = newIndustry,
            LocationCount = 2
        };

        var events = _eventFactory.CreateEvents(existingProfile, request);

        var businessEvent = Assert.Single(events);

        Assert.Equal(BusinessEventType.IndustryChanged, businessEvent.EventType);

        Assert.NotNull(businessEvent.EventData);

        using var document = JsonDocument.Parse(businessEvent.EventData);

        Assert.Equal(previousIndustry,
            document.RootElement.GetProperty("previousValue").GetString());

        Assert.Equal(newIndustry,
            document.RootElement.GetProperty("newValue").GetString());
    }
}

