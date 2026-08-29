using Keneesty.IdentityServer.Security;

namespace Keneesty.IdentityServer.Tests;

public sealed class IdentityServerConfigTests
{
    [Fact]
    public void MvcAdminPortal_ServiceClient_IsDisabledWhenSecretIsMissing()
    {
        var configuration = new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build();
        Assert.Empty(IdentityServerConfig.Clients(configuration));
        Assert.Contains(
            IdentityServerConfig.ApiScopes,
            scope => scope.Name == "platform.api" && scope.UserClaims.Contains(PlatformClaimTypes.IsSuperAdmin));
    }

    [Fact]
    public void Tokens_DoNotRequestTenantOperationalDataClaims()
    {
        var requestedClaims = IdentityServerConfig.IdentityResources.SelectMany(x => x.UserClaims);
        Assert.DoesNotContain(requestedClaims, claim => claim.Contains("church", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(requestedClaims, claim => claim.Contains("tenant", StringComparison.OrdinalIgnoreCase));
    }
}
