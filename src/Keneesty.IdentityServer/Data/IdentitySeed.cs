using Duende.IdentityServer.EntityFramework.DbContexts;
using Duende.IdentityServer.EntityFramework.Mappers;
using Duende.IdentityServer.EntityFramework.Entities;
using Keneesty.IdentityServer.Models;
using Keneesty.IdentityServer.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Keneesty.IdentityServer.Data;

public static class IdentitySeed
{
    public static async Task InitialiseAsync(IServiceProvider services, IConfiguration configuration, IHostEnvironment environment)
    {
        using var scope = services.CreateScope();
        var identityDb = scope.ServiceProvider.GetRequiredService<PlatformIdentityDbContext>();
        var configurationDb = scope.ServiceProvider.GetRequiredService<ConfigurationDbContext>();
        var grantsDb = scope.ServiceProvider.GetRequiredService<PersistedGrantDbContext>();

        if (environment.IsDevelopment())
        {
            await identityDb.Database.MigrateAsync();
            await configurationDb.Database.MigrateAsync();
            await grantsDb.Database.MigrateAsync();
            await SeedProtocolConfigurationAsync(configurationDb, configuration);
            await SeedDevelopmentSuperAdminAsync(scope.ServiceProvider, configuration);
        }
    }

    private static async Task SeedProtocolConfigurationAsync(ConfigurationDbContext db, IConfiguration configuration)
    {
        if (!await db.IdentityResources.AnyAsync())
        {
            foreach (var resource in IdentityServerConfig.IdentityResources)
                db.IdentityResources.Add(resource.ToEntity());
        }

        if (!await db.ApiScopes.AnyAsync())
        {
            foreach (var scope in IdentityServerConfig.ApiScopes)
                db.ApiScopes.Add(scope.ToEntity());
        }

        var platformScope = await db.ApiScopes.Include(x => x.UserClaims).SingleOrDefaultAsync(x => x.Name == "platform.api");
        if (platformScope is not null && platformScope.UserClaims.All(x => x.Type != PlatformClaimTypes.IsSuperAdmin))
            platformScope.UserClaims.Add(new ApiScopeClaim { Type = PlatformClaimTypes.IsSuperAdmin });

        if (!await db.ApiResources.AnyAsync())
        {
            foreach (var resource in IdentityServerConfig.ApiResources)
                db.ApiResources.Add(resource.ToEntity());
        }

        var retiredClientIds = new[] { "keneesty-admin-portal", "keneesty-admin-portal-bff" };
        var retiredClients = await db.Clients.Where(client => retiredClientIds.Contains(client.ClientId)).ToListAsync();
        if (retiredClients.Count > 0)
            db.Clients.RemoveRange(retiredClients);

        foreach (var client in IdentityServerConfig.Clients(configuration))
        {
            var existingClient = await db.Clients.SingleOrDefaultAsync(x => x.ClientId == client.ClientId);
            if (existingClient is not null) db.Clients.Remove(existingClient);
            db.Clients.Add(client.ToEntity());
        }

        await db.SaveChangesAsync();
    }

    private static async Task SeedDevelopmentSuperAdminAsync(IServiceProvider services, IConfiguration configuration)
    {
        var email = configuration["BootstrapAdmin:Email"];
        var password = configuration["BootstrapAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;

        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        if (await users.FindByEmailAsync(email) is not null) return;

        var user = new ApplicationUser
        {
            Id = Guid.Parse("11111111-1111-1111-1111-111111111111"), UserName = email, Email = email, EmailConfirmed = true,
            DisplayName = configuration["BootstrapAdmin:DisplayName"] ?? "Platform Super Admin"
        };
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(x => x.Description)));
        await users.AddClaimAsync(user, new Claim(PlatformClaimTypes.IsSuperAdmin, "true"));
    }
}
