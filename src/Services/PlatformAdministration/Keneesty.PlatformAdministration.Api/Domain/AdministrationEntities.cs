namespace Keneesty.PlatformAdministration.Api.Domain;

public enum PlatformUserStatus { Invited = 1, Active = 2, Suspended = 3, Deactivated = 4 }

public sealed class PlatformUser
{
    public Guid Id { get; set; }
    public Guid IdentityUserId { get; set; }
    public Guid UserTypeId { get; set; }
    public required string Email { get; set; }
    public required string DisplayName { get; set; }
    public PlatformUserStatus Status { get; set; } = PlatformUserStatus.Invited;
    public bool IsAvailableForAssignment { get; set; }
    public int MaximumOpenAssignments { get; set; } = 20;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public UserType UserType { get; set; } = null!;
    public ICollection<UserRoleAssignment> RoleAssignments { get; set; } = [];
}

public sealed class UserType
{
    public Guid Id { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    public bool IsProtected { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class PlatformRole
{
    public Guid Id { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    public bool IsProtected { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<RolePermission> Permissions { get; set; } = [];
}

public sealed class PageDefinition
{
    public Guid Id { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    public required string Route { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class Permission
{
    public Guid Id { get; set; }
    public Guid PageDefinitionId { get; set; }
    public required string Code { get; set; }
    public required string Action { get; set; }
    public PageDefinition PageDefinition { get; set; } = null!;
}

public sealed class UserRoleAssignment
{
    public Guid PlatformUserId { get; set; }
    public Guid PlatformRoleId { get; set; }
    public DateTimeOffset AssignedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public Guid? AssignedByUserId { get; set; }
    public PlatformUser PlatformUser { get; set; } = null!;
    public PlatformRole PlatformRole { get; set; } = null!;
}

public sealed class RolePermission
{
    public Guid PlatformRoleId { get; set; }
    public Guid PermissionId { get; set; }
    public PlatformRole PlatformRole { get; set; } = null!;
    public Permission Permission { get; set; } = null!;
}

public sealed class AdministrationAuditEvent
{
    public long Id { get; set; }
    public Guid? ActorUserId { get; set; }
    public Guid? TargetId { get; set; }
    public required string Action { get; set; }
    public required string EntityType { get; set; }
    public required string Description { get; set; }
    public DateTimeOffset OccurredAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public enum ConfigurationValueType { Text=1,Number=2,Boolean=3,DurationMinutes=4,Email=5,Url=6 }
public sealed class SystemConfiguration
{
    public Guid Id{get;set;}
    public required string Key{get;set;}
    public required string DisplayName{get;set;}
    public required string Category{get;set;}
    public required string Value{get;set;}
    public ConfigurationValueType ValueType{get;set;}=ConfigurationValueType.Text;
    public string? Description{get;set;}
    public bool IsActive{get;set;}=true;
    public bool IsProtected{get;set;}
    public DateTimeOffset UpdatedAtUtc{get;set;}=DateTimeOffset.UtcNow;
}
