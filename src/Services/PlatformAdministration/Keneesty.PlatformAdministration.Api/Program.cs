using System.Text.Json.Serialization;
using Keneesty.BuildingBlocks;
using Keneesty.PlatformAdministration.Api.Data;
using Keneesty.PlatformAdministration.Api.Domain;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args).AddKeneestyServiceDefaults("platform-administration");
var connectionString = builder.Configuration.GetConnectionString("PlatformAdministrationDatabase")
    ?? throw new InvalidOperationException("ConnectionStrings:PlatformAdministrationDatabase is required.");
builder.Services.AddDbContext<PlatformAdministrationDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddControllers().AddJsonOptions(options=>options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddAuthorization(options => options.AddPolicy("SuperAdmin", p => p.RequireClaim("keneesty:is_super_admin", "true")));

var app = builder.Build().UseKeneestyServiceDefaults();
app.MapControllers();
var api = app.MapGroup("/api/platform").RequireAuthorization();
api.MapGet("/users", async (string? displayName,string? email,string? userType,string? role, PlatformUserStatus? status, int page, int pageSize, PlatformAdministrationDbContext db, CancellationToken ct) => { page=Grid.Page(page); pageSize=Grid.PageSize(pageSize); var query=db.PlatformUsers.AsNoTracking().Include(x=>x.UserType).Include(x=>x.RoleAssignments).ThenInclude(x=>x.PlatformRole).AsQueryable();if(!string.IsNullOrWhiteSpace(displayName))query=query.Where(x=>x.DisplayName.Contains(displayName));if(!string.IsNullOrWhiteSpace(email))query=query.Where(x=>x.Email.Contains(email));if(!string.IsNullOrWhiteSpace(userType))query=query.Where(x=>x.UserType.Code.Contains(userType));if(!string.IsNullOrWhiteSpace(role))query=query.Where(x=>x.RoleAssignments.Any(r=>r.PlatformRole.Code.Contains(role)));if(status.HasValue) query=query.Where(x=>x.Status==status); var total=await query.CountAsync(ct); var items=await query.OrderBy(x=>x.DisplayName).Skip((page-1)*pageSize).Take(pageSize).Select(x=>new{x.Id,x.IdentityUserId,x.Email,x.DisplayName,x.Status,UserType=x.UserType.Code,Roles=x.RoleAssignments.Select(r=>r.PlatformRole.Code),x.IsAvailableForAssignment,x.MaximumOpenAssignments}).ToListAsync(ct); return Results.Ok(new{items,totalCount=total,page,pageSize,totalPages=(int)Math.Ceiling(total/(double)pageSize)}); });
api.MapGet("/users/{id:guid}", async (Guid id, PlatformAdministrationDbContext db, CancellationToken ct) => { var item=await db.PlatformUsers.AsNoTracking().Where(x=>x.Id==id).Select(x=>new{x.Id,x.IdentityUserId,x.Email,x.DisplayName,x.Status,UserType=x.UserType.Code,Roles=x.RoleAssignments.Select(r=>r.PlatformRole.Code),x.IsAvailableForAssignment,x.MaximumOpenAssignments}).SingleOrDefaultAsync(ct);return item is null?Results.NotFound():Results.Ok(item); });
api.MapPost("/users", async (CreatePlatformUserRequest request, PlatformAdministrationDbContext db, CancellationToken ct) =>
{
    if (await db.PlatformUsers.AnyAsync(x => x.Email == request.Email || x.IdentityUserId == request.IdentityUserId, ct)) return Results.Conflict();
    if (!await db.UserTypes.AnyAsync(x => x.Id == request.UserTypeId && x.IsActive, ct)) return Results.BadRequest(new { error = "Invalid active user type." });
    var validRoleIds = await db.PlatformRoles.Where(x => request.RoleIds.Contains(x.Id) && x.IsActive).Select(x => x.Id).ToListAsync(ct);
    if (validRoleIds.Count != request.RoleIds.Distinct().Count()) return Results.BadRequest(new { error = "One or more roles are invalid." });
    var user = new PlatformUser { Id = Guid.NewGuid(), IdentityUserId = request.IdentityUserId, UserTypeId = request.UserTypeId, Email = request.Email.Trim(), DisplayName = request.DisplayName.Trim(), Status = PlatformUserStatus.Invited, IsAvailableForAssignment = request.IsAvailableForAssignment, MaximumOpenAssignments = request.MaximumOpenAssignments };
    db.PlatformUsers.Add(user);
    foreach (var roleId in validRoleIds) db.UserRoleAssignments.Add(new UserRoleAssignment { PlatformUserId = user.Id, PlatformRoleId = roleId, AssignedByUserId = PlatformAdministrationSeed.SuperAdminUserId });
    await db.SaveChangesAsync(ct);
    return Results.Created($"/api/platform/users/{user.Id}", new { user.Id });
}).RequireAuthorization("SuperAdmin");
api.MapGet("/user-types", async (string? code,string? name,bool? isActive,string? sortBy,string? sortDirection,int page,int pageSize,PlatformAdministrationDbContext db,CancellationToken ct)=>{page=Grid.Page(page);pageSize=Grid.PageSize(pageSize);var query=db.UserTypes.AsNoTracking().AsQueryable().WhereText(x=>x.Code,code).WhereText(x=>x.Name,name);if(isActive.HasValue)query=query.Where(x=>x.IsActive==isActive);var total=await query.CountAsync(ct);var desc=sortDirection=="desc";query=(sortBy?.ToLowerInvariant(),desc) switch{("code",false)=>query.OrderBy(x=>x.Code),("code",true)=>query.OrderByDescending(x=>x.Code),("isactive",false)=>query.OrderBy(x=>x.IsActive),("isactive",true)=>query.OrderByDescending(x=>x.IsActive),("name",true)=>query.OrderByDescending(x=>x.Name),_=>query.OrderBy(x=>x.Name)};var items=await query.Skip((page-1)*pageSize).Take(pageSize).ToListAsync(ct);return Results.Ok(new{items,totalCount=total,page,pageSize,totalPages=(int)Math.Ceiling(total/(double)pageSize)});});
api.MapGet("/user-types/lookup", async (PlatformAdministrationDbContext db,CancellationToken ct)=>await db.UserTypes.AsNoTracking().Where(x=>x.IsActive).OrderBy(x=>x.Name).ToListAsync(ct));
api.MapPost("/user-types", async (SaveUserTypeRequest request, PlatformAdministrationDbContext db, CancellationToken ct) =>
{
    var code = request.Code.Trim().ToUpperInvariant();
    if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(request.Name) || await db.UserTypes.AnyAsync(x => x.Code == code, ct)) return Results.BadRequest();
    var item = new UserType { Id = Guid.NewGuid(), Code = code, Name = request.Name.Trim(), IsActive = true };
    db.UserTypes.Add(item); AdminAudit.Add(db, "user-type.created", "UserType", item.Id, $"User type created: {code}"); await db.SaveChangesAsync(ct); return Results.Created($"/api/platform/user-types/{item.Id}", item);
}).RequireAuthorization("SuperAdmin");
api.MapPut("/user-types/{id:guid}", async (Guid id, SaveUserTypeRequest request, PlatformAdministrationDbContext db, CancellationToken ct) =>
{
    var item = await db.UserTypes.FindAsync([id], ct); if (item is null) return Results.NotFound();
    if (item.IsProtected && !request.IsActive) return Results.BadRequest(new { error = "Protected user types cannot be disabled." });
    item.Name = request.Name.Trim(); item.IsActive = request.IsActive; AdminAudit.Add(db, "user-type.updated", "UserType", id, $"User type updated: {item.Code}"); await db.SaveChangesAsync(ct); return Results.NoContent();
}).RequireAuthorization("SuperAdmin");
api.MapGet("/roles", async (string? code,string? name,bool? isActive,string? sortBy,string? sortDirection,int page,int pageSize,PlatformAdministrationDbContext db,CancellationToken ct)=>{page=Grid.Page(page);pageSize=Grid.PageSize(pageSize);var query=db.PlatformRoles.AsNoTracking().AsQueryable().WhereText(x=>x.Code,code).WhereText(x=>x.Name,name);if(isActive.HasValue)query=query.Where(x=>x.IsActive==isActive);var total=await query.CountAsync(ct);var desc=sortDirection=="desc";query=(sortBy?.ToLowerInvariant(),desc) switch{("code",false)=>query.OrderBy(x=>x.Code),("code",true)=>query.OrderByDescending(x=>x.Code),("isactive",false)=>query.OrderBy(x=>x.IsActive),("isactive",true)=>query.OrderByDescending(x=>x.IsActive),("name",true)=>query.OrderByDescending(x=>x.Name),_=>query.OrderBy(x=>x.Name)};var items=await query.Skip((page-1)*pageSize).Take(pageSize).ToListAsync(ct);return Results.Ok(new{items,totalCount=total,page,pageSize,totalPages=(int)Math.Ceiling(total/(double)pageSize)});});
api.MapGet("/roles/lookup",async(PlatformAdministrationDbContext db,CancellationToken ct)=>await db.PlatformRoles.AsNoTracking().Where(x=>x.IsActive).OrderBy(x=>x.Name).ToListAsync(ct));
api.MapGet("/roles/{id:guid}", async (Guid id, PlatformAdministrationDbContext db, CancellationToken ct) =>
{
    var role = await db.PlatformRoles.AsNoTracking().Where(x => x.Id == id).Select(x => new { x.Id, x.Code, x.Name, x.IsProtected, x.IsActive, PermissionIds = x.Permissions.Select(p => p.PermissionId) }).SingleOrDefaultAsync(ct); return role is null ? Results.NotFound() : Results.Ok(role);
});
api.MapPost("/roles", async (SaveRoleRequest request, PlatformAdministrationDbContext db, CancellationToken ct) =>
{
    var code = request.Code.Trim().ToUpperInvariant(); if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(request.Name) || await db.PlatformRoles.AnyAsync(x => x.Code == code, ct)) return Results.BadRequest();
    var valid = await db.Permissions.Where(x => request.PermissionIds.Contains(x.Id)).Select(x => x.Id).ToListAsync(ct); if (valid.Count != request.PermissionIds.Distinct().Count()) return Results.BadRequest();
    var role = new PlatformRole { Id = Guid.NewGuid(), Code = code, Name = request.Name.Trim() }; db.PlatformRoles.Add(role); db.RolePermissions.AddRange(valid.Select(x => new RolePermission { PlatformRoleId = role.Id, PermissionId = x })); AdminAudit.Add(db, "role.created", "Role", role.Id, $"Role created: {code}"); await db.SaveChangesAsync(ct); return Results.Created($"/api/platform/roles/{role.Id}", new { role.Id });
}).RequireAuthorization("SuperAdmin");
api.MapPut("/roles/{id:guid}", async (Guid id, SaveRoleRequest request, PlatformAdministrationDbContext db, CancellationToken ct) =>
{
    var role = await db.PlatformRoles.Include(x => x.Permissions).SingleOrDefaultAsync(x => x.Id == id, ct); if (role is null) return Results.NotFound(); if (role.IsProtected && !request.IsActive) return Results.BadRequest(new { error = "Protected roles cannot be disabled." });
    var valid = await db.Permissions.Where(x => request.PermissionIds.Contains(x.Id)).Select(x => x.Id).ToListAsync(ct); if (valid.Count != request.PermissionIds.Distinct().Count()) return Results.BadRequest();
    role.Name = request.Name.Trim(); role.IsActive = request.IsActive; db.RolePermissions.RemoveRange(role.Permissions); db.RolePermissions.AddRange(valid.Select(x => new RolePermission { PlatformRoleId = id, PermissionId = x })); AdminAudit.Add(db, "role.updated", "Role", id, $"Role updated: {role.Code}"); await db.SaveChangesAsync(ct); return Results.NoContent();
}).RequireAuthorization("SuperAdmin");
api.MapGet("/pages", async (PlatformAdministrationDbContext db, CancellationToken ct) => await db.Pages.AsNoTracking().OrderBy(x => x.DisplayOrder).ToListAsync(ct));
api.MapGet("/permissions", async (PlatformAdministrationDbContext db, CancellationToken ct) => await db.Permissions.AsNoTracking().Include(x => x.PageDefinition).OrderBy(x => x.PageDefinition.DisplayOrder).ThenBy(x => x.Action).Select(x => new { x.Id, x.Code, x.Action, PageCode = x.PageDefinition.Code, PageName = x.PageDefinition.Name, x.PageDefinition.DisplayOrder }).ToListAsync(ct));
api.MapPut("/users/{id:guid}/assignments", async (Guid id, AssignRolesRequest request, PlatformAdministrationDbContext db, CancellationToken ct) =>
{
    if (!await db.PlatformUsers.AnyAsync(x => x.Id == id, ct)) return Results.NotFound(); var valid = await db.PlatformRoles.Where(x => request.RoleIds.Contains(x.Id) && x.IsActive).Select(x => x.Id).ToListAsync(ct); if (valid.Count != request.RoleIds.Distinct().Count()) return Results.BadRequest();
    db.UserRoleAssignments.RemoveRange(db.UserRoleAssignments.Where(x => x.PlatformUserId == id)); db.UserRoleAssignments.AddRange(valid.Select(x => new UserRoleAssignment { PlatformUserId = id, PlatformRoleId = x, AssignedByUserId = PlatformAdministrationSeed.SuperAdminUserId })); AdminAudit.Add(db, "user.roles-assigned", "PlatformUser", id, $"Role assignments updated; count={valid.Count}"); await db.SaveChangesAsync(ct); return Results.NoContent();
}).RequireAuthorization("SuperAdmin");
api.MapGet("/audit", async (string? action,string? entityType,string? description,DateTimeOffset? occurredFrom,DateTimeOffset? occurredTo,int page,int pageSize,PlatformAdministrationDbContext db,CancellationToken ct)=>{page=Grid.Page(page);pageSize=Grid.PageSize(pageSize);var query=db.AuditEvents.AsNoTracking().AsQueryable();if(!string.IsNullOrWhiteSpace(action))query=query.Where(x=>x.Action.Contains(action));if(!string.IsNullOrWhiteSpace(entityType))query=query.Where(x=>x.EntityType.Contains(entityType));if(!string.IsNullOrWhiteSpace(description))query=query.Where(x=>x.Description.Contains(description));if(occurredFrom.HasValue)query=query.Where(x=>x.OccurredAtUtc>=occurredFrom);if(occurredTo.HasValue)query=query.Where(x=>x.OccurredAtUtc<occurredTo.Value.AddDays(1));var total=await query.CountAsync(ct);var items=await query.OrderByDescending(x=>x.OccurredAtUtc).Skip((page-1)*pageSize).Take(pageSize).ToListAsync(ct);return Results.Ok(new{items,totalCount=total,page,pageSize,totalPages=(int)Math.Ceiling(total/(double)pageSize)});}).RequireAuthorization("SuperAdmin");
api.MapGet("/capabilities", () => Results.Ok(new[] { "users", "user-types", "roles", "permissions", "assignments", "configuration" }));

await PlatformAdministrationSeed.InitialiseAsync(app.Services, app.Configuration);
await app.RunAsync();
public partial class Program;

public sealed record CreatePlatformUserRequest(Guid IdentityUserId, Guid UserTypeId, string Email, string DisplayName, IReadOnlyCollection<Guid> RoleIds, bool IsAvailableForAssignment = false, int MaximumOpenAssignments = 20);
public sealed record SaveUserTypeRequest(string Code, string Name, bool IsActive = true);
public sealed record SaveRoleRequest(string Code, string Name, IReadOnlyCollection<Guid> PermissionIds, bool IsActive = true);
public sealed record AssignRolesRequest(IReadOnlyCollection<Guid> RoleIds);

public static class AdminAudit
{
    public static void Add(PlatformAdministrationDbContext db, string action, string entityType, Guid targetId, string description) =>
        db.AuditEvents.Add(new AdministrationAuditEvent { ActorUserId = PlatformAdministrationSeed.SuperAdminUserId, TargetId = targetId, Action = action, EntityType = entityType, Description = description });
}
public static class Grid { public static int Page(int value)=>Math.Max(1,value); public static int PageSize(int value)=>Math.Clamp(value<=0?25:value,10,100); }
