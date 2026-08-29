using Keneesty.IdentityServer.Data;
using Keneesty.IdentityServer.Models;
using Keneesty.IdentityServer.Security;
using Keneesty.IdentityServer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Keneesty.IdentityServer.Controllers;

[Authorize(Policy = PlatformPolicies.SuperAdminOnly)]
[Route("portal")]
public sealed class PortalController(
    PlatformIdentityDbContext db,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole<Guid>> roleManager,
    PlatformAdministrationClient platformAdministration) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var model = new PortalDashboardViewModel(
            await db.Users.CountAsync(),
            await db.Users.CountAsync(user => user.LockoutEnd == null || user.LockoutEnd <= DateTimeOffset.UtcNow),
            await roleManager.Roles.CountAsync(),
            [
                new("المستخدمون", "إنشاء مستخدمي المنصة وإدارة حالاتهم وتعييناتهم.", "users", Url.Action(nameof(Users))!, true),
                new("الأدوار والصلاحيات", "تعريف أدوار ديناميكية وربطها بالصلاحيات والصفحات.", "shield", "#", false),
                new("طلبات التفعيل", "مراجعة طلبات الكنائس ومتابعة التخصيص والتجهيز والإغلاق.", "requests", "#", false),
                new("الكنائس والإيبارشيات", "إدارة الدليل المركزي ومنع التسجيلات المكررة.", "church", "#", false),
                new("إعدادات النظام", "إدارة سير العمل والقوالب وقواعد SLA والكتالوجات.", "settings", "#", false),
                new("سجل التدقيق", "متابعة الأحداث الإدارية الآمنة دون تسجيل الأسرار.", "audit", "#", false)
            ]);
        return View(model);
    }

    [HttpGet("users")]
    public async Task<IActionResult> Users(string? displayName,string? email,string? role,bool? active,bool? locked,bool? superAdmin,int page=1,int pageSize=25)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 10, 100);
        var superAdminIds = await db.UserClaims.Where(claim=>claim.ClaimType==PlatformClaimTypes.IsSuperAdmin&&claim.ClaimValue=="true").Select(claim=>claim.UserId).ToListAsync();
        var query = db.Users.AsNoTracking();
        if(!string.IsNullOrWhiteSpace(displayName))query=query.Where(user=>user.DisplayName.Contains(displayName));
        if(!string.IsNullOrWhiteSpace(email))query=query.Where(user=>user.Email!=null&&user.Email.Contains(email));
        if(!string.IsNullOrWhiteSpace(role)){var roleId=await db.Roles.Where(x=>x.Name!=null&&x.Name.Contains(role)).Select(x=>x.Id).ToListAsync();query=query.Where(user=>db.UserRoles.Any(ur=>ur.UserId==user.Id&&roleId.Contains(ur.RoleId)));}
        if (active.HasValue) query = query.Where(user => user.IsActive == active);
        if(locked.HasValue)query=locked.Value?query.Where(user=>user.LockoutEnd>DateTimeOffset.UtcNow):query.Where(user=>user.LockoutEnd==null||user.LockoutEnd<=DateTimeOffset.UtcNow);
        if(superAdmin.HasValue)query=superAdmin.Value?query.Where(user=>superAdminIds.Contains(user.Id)):query.Where(user=>!superAdminIds.Contains(user.Id));
        var totalCount = await query.CountAsync();
        var users = await query.OrderBy(user => user.DisplayName).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        var result = new List<PortalUserViewModel>(users.Count);
        foreach (var user in users)
            result.Add(new PortalUserViewModel(
                user.Id, user.DisplayName, user.Email ?? string.Empty, user.IsActive,
                user.LockoutEnd > DateTimeOffset.UtcNow, superAdminIds.Contains(user.Id),
                [.. await userManager.GetRolesAsync(user)]));
        return View(new PortalUsersPageViewModel { Items=result,DisplayName=displayName,Email=email,Role=role,Active=active,Locked=locked,SuperAdmin=superAdmin,Page=page,PageSize=pageSize,TotalCount=totalCount,TotalPages=(int)Math.Ceiling(totalCount/(double)pageSize) });
    }

    [HttpGet("users/create")]
    public async Task<IActionResult> CreateUser() => View(new CreatePortalUserViewModel
    {
        AvailableRoles = await AvailableRolesAsync()
    });

    [HttpPost("users/create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateUser(CreatePortalUserViewModel model)
    {
        model.AvailableRoles = await AvailableRolesAsync();
        if (!model.SelectedRoles.All(model.AvailableRoles.Contains))
            ModelState.AddModelError(nameof(model.SelectedRoles), "One or more selected roles are invalid.");
        if (!ModelState.IsValid) return View(model);

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            EmailConfirmed = true,
            DisplayName = model.DisplayName.Trim(),
            IsActive = true,
            IsPlatformUser = true
        };
        var created = await userManager.CreateAsync(user, model.TemporaryPassword);
        if (!created.Succeeded)
        {
            AddIdentityErrors(created);
            return View(model);
        }

        var assignment = await userManager.AddToRolesAsync(user, model.SelectedRoles);
        if (!assignment.Succeeded)
        {
            await userManager.DeleteAsync(user);
            AddIdentityErrors(assignment);
            return View(model);
        }
        if (model.IsSuperAdmin)
            await userManager.AddClaimAsync(user, new System.Security.Claims.Claim(PlatformClaimTypes.IsSuperAdmin, "true"));

        try
        {
            var userTypes = await platformAdministration.GetUserTypesAsync() ?? [];
            var platformStaffType = userTypes.FirstOrDefault(type => type.Code == "PLATFORM_STAFF" && type.IsActive)
                ?? throw new InvalidOperationException("The protected PLATFORM_STAFF user type is not available.");
            await platformAdministration.CreateUserAsync(user.Id, platformStaffType.Id, user.Email!, user.DisplayName);
        }
        catch
        {
            await userManager.DeleteAsync(user);
            throw;
        }

        await AuditAsync("user.created", user.Id, $"Platform user created: {user.Email}");
        TempData["Success"] = "تم إنشاء المستخدم بنجاح.";
        return RedirectToAction(nameof(Users));
    }

    [HttpGet("users/{id:guid}/edit")]
    public async Task<IActionResult> EditUser(Guid id)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null) return NotFound();
        return View(new EditPortalUserViewModel
        {
            Id = user.Id,
            DisplayName = user.DisplayName,
            Email = user.Email ?? string.Empty,
            IsActive = user.IsActive,
            IsSuperAdmin = await IsSuperAdminAsync(user),
            SelectedRoles = [.. await userManager.GetRolesAsync(user)],
            AvailableRoles = await AvailableRolesAsync()
        });
    }

    [HttpPost("users/{id:guid}/edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditUser(Guid id, EditPortalUserViewModel model)
    {
        if (id != model.Id) return BadRequest();
        model.AvailableRoles = await AvailableRolesAsync();
        if (!model.SelectedRoles.All(model.AvailableRoles.Contains))
            ModelState.AddModelError(nameof(model.SelectedRoles), "One or more selected roles are invalid.");
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null) return NotFound();
        var actorId = CurrentUserId();
        if (actorId == id && (!model.IsActive || !model.IsSuperAdmin))
            ModelState.AddModelError(string.Empty, "لا يمكنك تعطيل حسابك أو إزالة صلاحية Super Admin من حسابك الحالي.");
        if (!ModelState.IsValid) return View(model);

        user.DisplayName = model.DisplayName.Trim();
        user.IsActive = model.IsActive;
        user.DeactivatedAtUtc = model.IsActive ? null : DateTimeOffset.UtcNow;
        user.LockoutEnd = model.IsActive ? null : DateTimeOffset.MaxValue;
        user.Email = model.Email.Trim();
        user.UserName = model.Email.Trim();
        var updated = await userManager.UpdateAsync(user);
        if (!updated.Succeeded)
        {
            AddIdentityErrors(updated);
            return View(model);
        }

        var currentRoles = await userManager.GetRolesAsync(user);
        var removed = await userManager.RemoveFromRolesAsync(user, currentRoles.Except(model.SelectedRoles));
        var added = await userManager.AddToRolesAsync(user, model.SelectedRoles.Except(currentRoles));
        if (!removed.Succeeded || !added.Succeeded)
            throw new InvalidOperationException("Role assignment failed after validating the selected roles.");
        await SetSuperAdminAsync(user, model.IsSuperAdmin);
        await userManager.UpdateSecurityStampAsync(user);
        await AuditAsync("user.updated", user.Id, $"Platform user updated: {user.Email}");
        TempData["Success"] = "تم تحديث المستخدم بنجاح.";
        return RedirectToAction(nameof(Users));
    }

    [HttpPost("users/{id:guid}/unlock")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UnlockUser(Guid id)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null) return NotFound();
        if (!user.IsActive) return BadRequest();
        await userManager.SetLockoutEndDateAsync(user, null);
        await userManager.ResetAccessFailedCountAsync(user);
        await AuditAsync("user.unlocked", user.Id, $"Platform user unlocked: {user.Email}");
        TempData["Success"] = "تم إلغاء قفل المستخدم.";
        return RedirectToAction(nameof(Users));
    }

    [HttpGet("users/{id:guid}/reset-password")]
    public async Task<IActionResult> ResetPassword(Guid id)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        return user is null ? NotFound() : View(new ResetPortalUserPasswordViewModel { Id = id, DisplayName = user.DisplayName });
    }

    [HttpPost("users/{id:guid}/reset-password")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(Guid id, ResetPortalUserPasswordViewModel model)
    {
        if (id != model.Id) return BadRequest();
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null) return NotFound();
        model.DisplayName = user.DisplayName;
        if (!ModelState.IsValid) return View(model);
        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var reset = await userManager.ResetPasswordAsync(user, token, model.NewTemporaryPassword);
        if (!reset.Succeeded)
        {
            AddIdentityErrors(reset);
            return View(model);
        }
        await userManager.UpdateSecurityStampAsync(user);
        await AuditAsync("user.password-reset", user.Id, $"Password reset completed for platform user: {user.Email}");
        TempData["Success"] = "تم تعيين كلمة المرور المؤقتة. لم يتم حفظها في سجل التدقيق.";
        return RedirectToAction(nameof(Users));
    }

    private async Task<IReadOnlyList<string>> AvailableRolesAsync() =>
        await roleManager.Roles.Where(role => role.Name != null).OrderBy(role => role.Name).Select(role => role.Name!).ToListAsync();

    private async Task<bool> IsSuperAdminAsync(ApplicationUser user) =>
        (await userManager.GetClaimsAsync(user)).Any(claim => claim.Type == PlatformClaimTypes.IsSuperAdmin && claim.Value == "true");

    private async Task SetSuperAdminAsync(ApplicationUser user, bool enabled)
    {
        var claims = await userManager.GetClaimsAsync(user);
        var existing = claims.Where(claim => claim.Type == PlatformClaimTypes.IsSuperAdmin).ToList();
        if (existing.Count > 0) await userManager.RemoveClaimsAsync(user, existing);
        if (enabled) await userManager.AddClaimAsync(user, new System.Security.Claims.Claim(PlatformClaimTypes.IsSuperAdmin, "true"));
    }

    private Guid? CurrentUserId() => Guid.TryParse(userManager.GetUserId(User), out var id) ? id : null;

    private async Task AuditAsync(string action, Guid targetId, string description)
    {
        db.SecurityAuditEvents.Add(new SecurityAuditEvent { ActorUserId = CurrentUserId(), TargetUserId = targetId, Action = action, Description = description });
        await db.SaveChangesAsync();
    }

    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
    }
}
