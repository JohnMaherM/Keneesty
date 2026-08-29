using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;

namespace Keneesty.IdentityServer.Services;

public sealed class PlatformAdministrationClient(IHttpClientFactory clients, IConfiguration configuration, IMemoryCache cache)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly SemaphoreSlim tokenLock = new(1, 1);

    public Task<PagedResult<UserTypeDto>?> GetUserTypesPageAsync(string? code,string? name,bool? isActive,string? sortBy,string? sortDirection,int page,int pageSize) => GetAsync<PagedResult<UserTypeDto>>($"api/platform/user-types?code={E(code)}&name={E(name)}&isActive={isActive}&sortBy={E(sortBy)}&sortDirection={E(sortDirection)}&page={page}&pageSize={pageSize}");
    public Task<PagedResult<UserTypeDto>?> GetUserTypesPageAsync(string? code,string? name,bool? isActive,int page,int pageSize)=>GetUserTypesPageAsync(code,name,isActive,null,null,page,pageSize);
    public Task<IReadOnlyList<UserTypeDto>?> GetUserTypesAsync() => GetAsync<IReadOnlyList<UserTypeDto>>("api/platform/user-types/lookup");
    public Task<PagedResult<RoleDto>?> GetRolesPageAsync(string? code,string? name,bool? isActive,string? sortBy,string? sortDirection,int page,int pageSize) => GetAsync<PagedResult<RoleDto>>($"api/platform/roles?code={E(code)}&name={E(name)}&isActive={isActive}&sortBy={E(sortBy)}&sortDirection={E(sortDirection)}&page={page}&pageSize={pageSize}");
    public Task<PagedResult<RoleDto>?> GetRolesPageAsync(string? code,string? name,bool? isActive,int page,int pageSize)=>GetRolesPageAsync(code,name,isActive,null,null,page,pageSize);
    public Task<IReadOnlyList<RoleDto>?> GetRolesAsync() => GetAsync<IReadOnlyList<RoleDto>>("api/platform/roles/lookup");
    public Task<RoleDetailsDto?> GetRoleAsync(Guid id) => GetAsync<RoleDetailsDto>($"api/platform/roles/{id}");
    public Task<IReadOnlyList<PermissionDto>?> GetPermissionsAsync() => GetAsync<IReadOnlyList<PermissionDto>>("api/platform/permissions");
    public Task<PagedResult<PlatformUserDto>?> GetUsersAsync(string? displayName=null,string? email=null,string? userType=null,string? role=null,string? status=null,int page=1,int pageSize=25) => GetAsync<PagedResult<PlatformUserDto>>($"api/platform/users?displayName={E(displayName)}&email={E(email)}&userType={E(userType)}&role={E(role)}&status={E(status)}&page={page}&pageSize={pageSize}");
    public Task<PlatformUserDto?> GetUserAsync(Guid id) => GetAsync<PlatformUserDto>($"api/platform/users/{id}");
    public Task<PagedResult<AuditEventDto>?> GetAuditAsync(string? action=null,string? entityType=null,string? description=null,DateTimeOffset? from=null,DateTimeOffset? to=null,int page=1,int pageSize=25) => GetAsync<PagedResult<AuditEventDto>>($"api/platform/audit?action={E(action)}&entityType={E(entityType)}&description={E(description)}&occurredFrom={E(from?.ToString("O"))}&occurredTo={E(to?.ToString("O"))}&page={page}&pageSize={pageSize}");
    public Task<PagedResult<SystemConfigurationDto>?> GetSettingsAsync(string? key,string? name,string? category,string? valueType,bool? isActive,string? sortBy,string? sortDirection,int page,int pageSize)=>GetAsync<PagedResult<SystemConfigurationDto>>($"api/platform/settings?key={E(key)}&name={E(name)}&category={E(category)}&valueType={E(valueType)}&isActive={isActive}&sortBy={E(sortBy)}&sortDirection={E(sortDirection)}&page={page}&pageSize={pageSize}");
    public Task<IReadOnlyList<string>?> GetSettingCategoriesAsync()=>GetAsync<IReadOnlyList<string>>("api/platform/settings/categories");
    public Task<SystemConfigurationDto?> GetSettingAsync(Guid id)=>GetAsync<SystemConfigurationDto>($"api/platform/settings/{id}");
    public Task SaveSettingAsync(Guid? id,object request)=>SendAsync(id is null?HttpMethod.Post:HttpMethod.Put,id is null?"api/platform/settings":$"api/platform/settings/{id}",request);
    public Task SaveUserTypeAsync(Guid? id, object request) => SendAsync(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? "api/platform/user-types" : $"api/platform/user-types/{id}", request);
    public Task SaveRoleAsync(Guid? id, object request) => SendAsync(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? "api/platform/roles" : $"api/platform/roles/{id}", request);
    public Task AssignRolesAsync(Guid userId, IReadOnlyCollection<Guid> roleIds) => SendAsync(HttpMethod.Put, $"api/platform/users/{userId}/assignments", new { roleIds });
    public Task CreateUserAsync(Guid identityUserId, Guid userTypeId, string email, string displayName) =>
        SendAsync(HttpMethod.Post, "api/platform/users", new { identityUserId, userTypeId, email, displayName, RoleIds = Array.Empty<Guid>(), IsAvailableForAssignment = false, MaximumOpenAssignments = 20 });

    private async Task<T?> GetAsync<T>(string path)
    {
        using var response = await SendCoreAsync(new HttpRequestMessage(HttpMethod.Get, path));
        return await response.Content.ReadFromJsonAsync<T>(JsonOptions);
    }
    private static string E(string? value) => Uri.EscapeDataString(value ?? string.Empty);

    private async Task SendAsync(HttpMethod method, string path, object body)
    {
        using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body, options: JsonOptions) };
        using var response = await SendCoreAsync(request);
    }

    private async Task<HttpResponseMessage> SendCoreAsync(HttpRequestMessage request)
    {
        var client = clients.CreateClient();
        client.BaseAddress = new Uri(configuration["PlatformAdministration:ApiBaseUrl"] ?? throw new InvalidOperationException("PlatformAdministration:ApiBaseUrl is required."));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await GetTokenAsync());
        var response = await client.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"Platform Administration API returned {(int)response.StatusCode} ({response.ReasonPhrase}) for {request.Method} {request.RequestUri}.", null, response.StatusCode);
        return response;
    }

    public Task<string> GetServiceTokenAsync() => GetTokenAsync();

    private async Task<string> GetTokenAsync()
    {
        if (cache.TryGetValue<string>("platform-admin-token", out var cached) && cached is not null) return cached;
        await tokenLock.WaitAsync();
        try
        {
            if (cache.TryGetValue<string>("platform-admin-token", out cached) && cached is not null) return cached;
            var secret = configuration["PlatformAdministration:ClientSecret"];
            if (string.IsNullOrWhiteSpace(secret)) throw new InvalidOperationException("PlatformAdministration:ClientSecret must be supplied through user-secrets or environment variables.");
            var authority = configuration["PlatformAdministration:Authority"]?.TrimEnd('/') ?? throw new InvalidOperationException("PlatformAdministration:Authority is required.");
            var client = clients.CreateClient();
            using var response = await client.PostAsync($"{authority}/connect/token", new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "client_credentials", ["client_id"] = "keneesty-admin-portal-service", ["client_secret"] = secret, ["scope"] = "platform.api" }));
            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException($"IdentityServer token endpoint returned {(int)response.StatusCode} ({response.ReasonPhrase}). Verify the service client secret and restart IdentityServer.", null, response.StatusCode);
            var token = await response.Content.ReadFromJsonAsync<TokenResponse>(JsonOptions) ?? throw new InvalidOperationException("Token response was empty.");
            cache.Set("platform-admin-token", token.AccessToken, TimeSpan.FromSeconds(Math.Max(30, token.ExpiresIn - 30)));
            return token.AccessToken;
        }
        finally { tokenLock.Release(); }
    }
}

public sealed record TokenResponse([property: JsonPropertyName("access_token")] string AccessToken, [property: JsonPropertyName("expires_in")] int ExpiresIn);
public sealed record UserTypeDto(Guid Id, string Code, string Name, bool IsProtected, bool IsActive);
public sealed record RoleDto(Guid Id, string Code, string Name, bool IsProtected, bool IsActive);
public sealed record RoleDetailsDto(Guid Id, string Code, string Name, bool IsProtected, bool IsActive, IReadOnlyList<Guid> PermissionIds);
public sealed record PermissionDto(Guid Id, string Code, string Action, string PageCode, string PageName, int DisplayOrder);
public sealed record PlatformUserDto(Guid Id, Guid IdentityUserId, string Email, string DisplayName, string Status, string UserType, IReadOnlyList<string> Roles, bool IsAvailableForAssignment, int MaximumOpenAssignments);
public sealed record AuditEventDto(long Id, Guid? ActorUserId, Guid? TargetId, string Action, string EntityType, string Description, DateTimeOffset OccurredAtUtc);
public sealed record SystemConfigurationDto(Guid Id,string Key,string DisplayName,string Category,string Value,string ValueType,string? Description,bool IsActive,bool IsProtected,DateTimeOffset UpdatedAtUtc);
public sealed record PagedResult<T>(IReadOnlyList<T> Items,int TotalCount,int Page,int PageSize,int TotalPages);
