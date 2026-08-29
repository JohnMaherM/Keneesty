namespace Keneesty.IdentityServer.Security;

public static class PlatformClaimTypes
{
    public const string IsSuperAdmin = "keneesty:is_super_admin";
}

public static class PlatformPolicies
{
    public const string SuperAdminOnly = "platform.super-admin-only";
}
