using System.ComponentModel.DataAnnotations;

namespace WorkplaceOps.Application.Businesses;

public class UpdateBusinessOperationalProfileRequest
{
    [MaxLength(200)]
    public string? Industry { get; set; }

    [Range(1, 10_000)]
    public int LocationCount { get; set; }

    public bool HasRemoteEmployees { get; set; }

    public bool HasUnionizedEmployees { get; set; }
}
