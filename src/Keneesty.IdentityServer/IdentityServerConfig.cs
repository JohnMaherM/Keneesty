using Duende.IdentityServer;
using Duende.IdentityServer.Models;
using Keneesty.IdentityServer.Security;

namespace Keneesty.IdentityServer;

public static class IdentityServerConfig
{
    public static IEnumerable<IdentityResource> IdentityResources =>
    [
        new IdentityResources.OpenId(),
        new IdentityResources.Profile(),
        new IdentityResources.Email()
    ];

    public static IEnumerable<ApiScope> ApiScopes =>
    [
        new("platform.api", "Keneesty Platform Administration API", [PlatformClaimTypes.IsSuperAdmin])
    ];

    public static IEnumerable<ApiResource> ApiResources =>
    [
        new("platform-api", "Keneesty Platform Administration API") { Scopes = { "platform.api" }, UserClaims = { PlatformClaimTypes.IsSuperAdmin } }
    ];

    public static IReadOnlyCollection<Client> Clients(IConfiguration configuration)
    {
        var secret = configuration["PlatformAdministration:ClientSecret"];
        if (string.IsNullOrWhiteSpace(secret)) return [];
        return
        [
            new Client
            {
                ClientId = "keneesty-admin-portal-service",
                ClientName = "Keneesty MVC Administration Portal",
                AllowedGrantTypes = GrantTypes.ClientCredentials,
                ClientSecrets = { new Secret(secret.Sha256()) },
                AllowedScopes = { "platform.api" },
                AlwaysSendClientClaims = true,
                ClientClaimsPrefix = string.Empty,
                Claims = { new ClientClaim(PlatformClaimTypes.IsSuperAdmin, "true") },
                AccessTokenLifetime = 300
            }
        ];
    }
}
