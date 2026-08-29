namespace Keneesty.ChurchDirectory.Api.Domain;

public sealed class Diocese
{
    public Guid Id { get; set; }
    public required string DirectoryCode { get; set; }
    public required string Name { get; set; }
    public required string NormalizedName { get; set; }
    public string? BishopName { get; set; }
    public required string CountryCode { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public ICollection<Church> Churches { get; set; } = [];
}

public sealed class Church
{
    public Guid Id { get; set; }
    public required string DirectoryCode { get; set; }
    public Guid? DioceseId { get; set; }
    public required string Name { get; set; }
    public required string NormalizedName { get; set; }
    public string? RegistrationNumber { get; set; }
    public required string CountryCode { get; set; }
    public string? City { get; set; }
    public string? NormalizedCity { get; set; }
    public required string ChurchType { get; set; }
    public required string VerificationStatus { get; set; }
    public string? Address { get; set; }
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public Diocese? Diocese { get; set; }
}

public sealed class DirectoryAuditEvent
{
    public long Id { get; set; }
    public required string Action { get; set; }
    public required string EntityType { get; set; }
    public Guid EntityId { get; set; }
    public required string Description { get; set; }
    public DateTimeOffset OccurredAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
