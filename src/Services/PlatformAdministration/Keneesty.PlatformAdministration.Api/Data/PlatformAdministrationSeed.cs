using Keneesty.PlatformAdministration.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Keneesty.PlatformAdministration.Api.Data;

public static class PlatformAdministrationSeed
{
    public static readonly Guid SuperAdminUserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid PlatformStaffTypeId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid SuperAdminRoleId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    public static async Task InitialiseAsync(IServiceProvider services, IConfiguration configuration)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformAdministrationDbContext>();
        await db.Database.MigrateAsync();

        if (!await db.UserTypes.AnyAsync())
            db.UserTypes.AddRange(new UserType { Id = PlatformStaffTypeId, Code = "PLATFORM_STAFF", Name = "Platform Staff", IsProtected = true });

        if (!await db.PlatformRoles.AnyAsync())
        {
            db.PlatformRoles.AddRange(
                new PlatformRole { Id = SuperAdminRoleId, Code = "SUPER_ADMIN", Name = "Super Admin", IsProtected = true },
                NewRole("REVIEWER", "Reviewer"), NewRole("APPROVER", "Approver"), NewRole("TECHNICAL", "Technical Provisioning"),
                NewRole("SUPPORT", "Support Supervisor"), NewRole("AUDITOR", "Platform Auditor"));
        }

        if (!await db.Pages.AnyAsync())
        {
            var names = new[] { "Dashboard", "Platform Users", "User Editor", "User Types", "Roles", "Page Permissions", "Dioceses", "Diocese Editor", "Churches", "Church Editor", "My Requests", "All Requests", "Activation Request", "Request Review", "Approval", "Tenant Provisioning", "Database Setup", "Secure Connection Details", "Activation Confirmation", "Tenant Support", "Audit Log", "Reports" };
            for (var index = 0; index < names.Length; index++)
            {
                var code = $"SCR-{index + 1:00}";
                var page = new PageDefinition { Id = Guid.NewGuid(), Code = code, Name = names[index], Route = $"/admin/{code.ToLowerInvariant()}", DisplayOrder = index + 1 };
                db.Pages.Add(page);
                db.Permissions.Add(new Permission { Id = Guid.NewGuid(), PageDefinitionId = page.Id, Code = $"{code}.VIEW", Action = "VIEW" });
                db.Permissions.Add(new Permission { Id = Guid.NewGuid(), PageDefinitionId = page.Id, Code = $"{code}.MANAGE", Action = "MANAGE" });
            }
        }

        if(!await db.SystemConfigurations.AnyAsync())
            db.SystemConfigurations.AddRange(
                Setting("GENERAL.DEFAULT_TIME_ZONE","المنطقة الزمنية الافتراضية","General","Africa/Cairo",ConfigurationValueType.Text,"المنطقة الزمنية المستخدمة في العرض والتنبيهات.",true),
                Setting("GENERAL.DEFAULT_LANGUAGE","اللغة الافتراضية","General","ar-EG",ConfigurationValueType.Text,"لغة بوابة الإدارة الافتراضية.",true),
                Setting("WORKFLOW.AUTO_ASSIGNMENT_ENABLED","التوزيع التلقائي للطلبات","Workflow","true",ConfigurationValueType.Boolean,"تفعيل التوزيع العادل حسب عبء العمل."),
                Setting("SLA.REVIEW_MINUTES","مهلة المراجعة بالدقائق","SLA","1440",ConfigurationValueType.DurationMinutes,"المدة المستهدفة للمراجعة الأولية."),
                Setting("SLA.PROVISIONING_MINUTES","مهلة التجهيز بالدقائق","SLA","2880",ConfigurationValueType.DurationMinutes,"المدة المستهدفة للتجهيز التقني."),
                Setting("NOTIFICATIONS.DEFAULT_FROM_NAME","اسم مرسل الإشعارات","Notifications","كنيستي",ConfigurationValueType.Text,"اسم المرسل الظاهر فقط؛ لا تُخزن بيانات SMTP هنا."),
                Setting("HOSTING.PLATFORM_HOSTED_ENABLED","إتاحة الاستضافة على المنصة","Hosting","true",ConfigurationValueType.Boolean,null),
                Setting("HOSTING.ON_PREMISES_ENABLED","إتاحة الاستضافة داخل مقر العميل","Hosting","true",ConfigurationValueType.Boolean,null),
                Setting("DATABASE.DEFAULT_ENGINE","محرك قاعدة البيانات الافتراضي","DatabaseCatalog","SqlServer",ConfigurationValueType.Text,"اسم المحرك فقط، دون أي بيانات اتصال."),
                Setting("FEATURES.REGISTRATION_REQUESTS","طلبات التسجيل والتفعيل","FeatureFlags","true",ConfigurationValueType.Boolean,null));

        await db.SaveChangesAsync();

        if (!await db.PlatformUsers.AnyAsync(x => x.Id == SuperAdminUserId))
        {
            var email = configuration["BootstrapAdmin:Email"] ?? "admin@keneesty.local";
            db.PlatformUsers.Add(new PlatformUser { Id = SuperAdminUserId, IdentityUserId = SuperAdminUserId, UserTypeId = PlatformStaffTypeId, Email = email, DisplayName = configuration["BootstrapAdmin:DisplayName"] ?? "Platform Super Admin", Status = PlatformUserStatus.Active });
            db.UserRoleAssignments.Add(new UserRoleAssignment { PlatformUserId = SuperAdminUserId, PlatformRoleId = SuperAdminRoleId });
        }

        var existingPermissionIds = await db.RolePermissions.Where(x => x.PlatformRoleId == SuperAdminRoleId).Select(x => x.PermissionId).ToListAsync();
        var missingPermissionIds = await db.Permissions.Where(x => !existingPermissionIds.Contains(x.Id)).Select(x => x.Id).ToListAsync();
        db.RolePermissions.AddRange(missingPermissionIds.Select(id => new RolePermission { PlatformRoleId = SuperAdminRoleId, PermissionId = id }));
        await db.SaveChangesAsync();
    }

    private static PlatformRole NewRole(string code, string name) => new() { Id = Guid.NewGuid(), Code = code, Name = name };
    private static SystemConfiguration Setting(string key,string name,string category,string value,ConfigurationValueType type,string? description,bool isProtected=false)=>new(){Id=Guid.NewGuid(),Key=key,DisplayName=name,Category=category,Value=value,ValueType=type,Description=description,IsProtected=isProtected};
}
