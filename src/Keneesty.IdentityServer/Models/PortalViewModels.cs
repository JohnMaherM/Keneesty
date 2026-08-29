using System.ComponentModel.DataAnnotations;

namespace Keneesty.IdentityServer.Models;

public sealed record PortalDashboardViewModel(
    int UserCount,
    int ActiveUserCount,
    int RoleCount,
    IReadOnlyList<PortalModuleViewModel> Modules);

public sealed record PortalModuleViewModel(string Title, string Description, string Icon, string Url, bool Ready);

public sealed record PortalUserViewModel(Guid Id, string DisplayName, string Email, bool Active, bool Locked, bool SuperAdmin, IReadOnlyList<string> Roles);
public sealed class PortalUsersPageViewModel : GridPageViewModel { public IReadOnlyList<PortalUserViewModel> Items { get; set; } = [];public string? DisplayName{get;set;}public string? Email{get;set;}public string? Role{get;set;} public bool? Active { get; set; }public bool? Locked{get;set;}public bool? SuperAdmin{get;set;} }

public sealed class CreatePortalUserViewModel
{
    [Required, StringLength(200)] public string DisplayName { get; set; } = string.Empty;
    [Required, EmailAddress, StringLength(256)] public string Email { get; set; } = string.Empty;
    [Required, DataType(DataType.Password), MinLength(12)] public string TemporaryPassword { get; set; } = string.Empty;
    public bool IsSuperAdmin { get; set; }
    public List<string> SelectedRoles { get; set; } = [];
    public IReadOnlyList<string> AvailableRoles { get; set; } = [];
}

public sealed class EditPortalUserViewModel
{
    public Guid Id { get; set; }
    [Required, StringLength(200)] public string DisplayName { get; set; } = string.Empty;
    [Required, EmailAddress, StringLength(256)] public string Email { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsSuperAdmin { get; set; }
    public List<string> SelectedRoles { get; set; } = [];
    public IReadOnlyList<string> AvailableRoles { get; set; } = [];
}

public sealed class ResetPortalUserPasswordViewModel
{
    public Guid Id { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    [Required, DataType(DataType.Password), MinLength(12)] public string NewTemporaryPassword { get; set; } = string.Empty;
    [Required, DataType(DataType.Password), Compare(nameof(NewTemporaryPassword))] public string ConfirmPassword { get; set; } = string.Empty;
}
