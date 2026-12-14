using WorkplaceOps.Application.Businesses;
using WorkplaceOps.Domain.Businesses;
using WorkplaceOps.Domain.Events;

namespace WorkplaceOps.Tests.Businesses;

public class BusinessOperationalProfileChangeDetectorTests
{
    private readonly BusinessOperationalProfileChangeDetector _changeDetector = new();


    [Fact]
    public void DetectChanges_WhenProfileIsUnchanged_ReturnsNoChanges()
    {
        var existingProfile = new BusinessOperationalProfile
        {
            Industry = "Technology",
            LocationCount = 2,
            HasRemoteEmployees = true,
            HasUnionizedEmployees = false
        };

        var request = new UpdateBusinessOperationalProfileRequest
        {
            Industry = "Technology",
            LocationCount = 2,
            HasRemoteEmployees = true,
            HasUnionizedEmployees = false
        };

        var changes = _changeDetector.DetectChanges(
            existingProfile,
            request
        );

        Assert.Empty(changes);
    }

    [Fact]
    public void DetectChanges_WhenIndustryChanges_ReturnsIndustryChanged()
    {
        var existingProfile = new BusinessOperationalProfile
        {
            Industry = "Retail",
            LocationCount = 2,
            HasRemoteEmployees = true,
            HasUnionizedEmployees = false
        };

        var request = new UpdateBusinessOperationalProfileRequest
        {
            Industry = "Technology",
            LocationCount = 2,
            HasRemoteEmployees = true,
            HasUnionizedEmployees = false
        };

        var changes = _changeDetector.DetectChanges(
            existingProfile,
            request
        );

        Assert.Single(changes);

        Assert.Contains(
            BusinessEventType.IndustryChanged,
            changes
        );
    }

    [Theory]
    [InlineData(2, 5)]
    [InlineData(5, 2)]
    [InlineData(1, 10_000)]
    public void DetectChanges_WhenLocationCountChanges_ReturnsLocationCountChanged(
        int previousLocationCount,
        int newLocationCount)
    {
        var existingProfile = new BusinessOperationalProfile
        {
            LocationCount = previousLocationCount
        };

        var request = new UpdateBusinessOperationalProfileRequest
        {
            LocationCount = newLocationCount
        };

        var changes = _changeDetector.DetectChanges(
            existingProfile,
            request
        );

        Assert.Single(changes);

        Assert.Contains(
            BusinessEventType.LocationCountChanged,
            changes
        );
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void DetectChanges_WhenRemoteEmployeesStatusChanges_ReturnsRemoteEmployeesStatusChanged(
        bool previousStatus,
        bool newStatus)
    {
        var existingProfile = new BusinessOperationalProfile
        {
            HasRemoteEmployees = previousStatus
        };

        var request = new UpdateBusinessOperationalProfileRequest
        {
            HasRemoteEmployees = newStatus
        };

        var changes = _changeDetector.DetectChanges(
            existingProfile,
            request
        );

        Assert.Single(changes);

        Assert.Contains(
            BusinessEventType.RemoteEmployeesStatusChanged,
            changes
        );
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void DetectChanges_WhenUnionizedEmployeesStatusChanges_ReturnsUnionizedEmployeesStatusChanged(
        bool previousStatus,
        bool newStatus)
    {
        var existingProfile = new BusinessOperationalProfile
        {
            HasUnionizedEmployees = previousStatus
        };

        var request = new UpdateBusinessOperationalProfileRequest
        {
            HasUnionizedEmployees = newStatus
        };

        var changes = _changeDetector.DetectChanges(
            existingProfile,
            request
        );

        Assert.Single(changes);

        Assert.Contains(
            BusinessEventType.UnionizedEmployeesStatusChanged,
            changes
        );
    }

    [Fact]
    public void DetectChanges_WhenAllPropertiesChange_ReturnsAllFourChanges()
    {
        var existingProfile = new BusinessOperationalProfile
        {
            Industry = "Retail",
            LocationCount = 2,
            HasRemoteEmployees = false,
            HasUnionizedEmployees = false
        };

        var request = new UpdateBusinessOperationalProfileRequest
        {
            Industry = "Technology",
            LocationCount = 5,
            HasRemoteEmployees = true,
            HasUnionizedEmployees = true
        };

        var changes = _changeDetector.DetectChanges(
            existingProfile,
            request
        );

        Assert.Equal(4, changes.Count);

        Assert.Contains(BusinessEventType.IndustryChanged, changes);

        Assert.Contains(BusinessEventType.LocationCountChanged, changes);

        Assert.Contains(BusinessEventType.RemoteEmployeesStatusChanged, changes);

        Assert.Contains(BusinessEventType.UnionizedEmployeesStatusChanged, changes);
    }

    [Theory]
    [InlineData("Technology", "technology")]
    [InlineData("Technology", "TECHNOLOGY")]
    [InlineData("retail", "Retail")]
    public void DetectChanges_WhenOnlyIndustryCapitalizationChanges_ReturnsNoChanges(
        string previousIndustry,
        string newIndustry)
    {
        var existingProfile = new BusinessOperationalProfile
        {
            Industry = previousIndustry
        };

        var request = new UpdateBusinessOperationalProfileRequest
        {
            Industry = newIndustry
        };

        var changes = _changeDetector.DetectChanges(
            existingProfile,
            request
        );

        Assert.Empty(changes);
    }

    [Theory]
    [InlineData(null, "Technology")]
    [InlineData("Technology", null)]
    public void DetectChanges_WhenIndustryTransitionsBetweenNullAndValue_ReturnsIndustryChanged(
        string? previousIndustry,
        string? newIndustry)
    {
        var existingProfile = new BusinessOperationalProfile
        {
            Industry = previousIndustry
        };

        var request = new UpdateBusinessOperationalProfileRequest
        {
            Industry = newIndustry
        };

        var changes = _changeDetector.DetectChanges(
            existingProfile,
            request
        );

        Assert.Single(changes);

        Assert.Contains(
            BusinessEventType.IndustryChanged,
            changes
        );
    }
}



