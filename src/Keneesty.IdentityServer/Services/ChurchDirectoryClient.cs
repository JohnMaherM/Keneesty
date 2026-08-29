using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Keneesty.IdentityServer.Services;

public sealed class ChurchDirectoryClient(IHttpClientFactory clients, IConfiguration configuration, PlatformAdministrationClient tokens)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    public Task<PagedResult<DioceseDto>?> GetDiocesesAsync(string? name=null,string? nameOperator=null,string? countryCode=null,string? countryCodeOperator=null,string? bishopName=null,string? bishopNameOperator=null,int? minimumChurchCount=null,int? maximumChurchCount=null,bool? isActive=null,string? sortBy=null,string? sortDirection=null,int page=1,int pageSize=25) => GetAsync<PagedResult<DioceseDto>>($"api/directory/dioceses?name={E(name)}&nameOperator={E(nameOperator)}&countryCode={E(countryCode)}&countryCodeOperator={E(countryCodeOperator)}&bishopName={E(bishopName)}&bishopNameOperator={E(bishopNameOperator)}&minimumChurchCount={minimumChurchCount}&maximumChurchCount={maximumChurchCount}&isActive={isActive}&sortBy={E(sortBy)}&sortDirection={E(sortDirection)}&page={page}&pageSize={pageSize}");
    public Task<IReadOnlyList<DioceseDto>?> GetDioceseLookupAsync() => GetAsync<IReadOnlyList<DioceseDto>>("api/directory/dioceses/lookup");
    public Task<DioceseDetailsDto?> GetDioceseAsync(Guid id) => GetAsync<DioceseDetailsDto>($"api/directory/dioceses/{id}");
    public Task<PagedResult<ChurchDto>?> GetChurchesAsync(string? name=null,string? nameOperator=null,Guid? dioceseId=null,string? city=null,string? cityOperator=null,string? registrationNumber=null,string? registrationNumberOperator=null,bool? isActive=null,string? verificationStatus=null,string? sortBy=null,string? sortDirection=null,int page=1,int pageSize=25) => GetAsync<PagedResult<ChurchDto>>($"api/directory/churches?name={E(name)}&nameOperator={E(nameOperator)}&dioceseId={dioceseId}&city={E(city)}&cityOperator={E(cityOperator)}&registrationNumber={E(registrationNumber)}&registrationNumberOperator={E(registrationNumberOperator)}&isActive={isActive}&verificationStatus={E(verificationStatus)}&sortBy={E(sortBy)}&sortDirection={E(sortDirection)}&page={page}&pageSize={pageSize}");
    public Task<ChurchDetailsDto?> GetChurchAsync(Guid id) => GetAsync<ChurchDetailsDto>($"api/directory/churches/{id}");
    public Task SaveDioceseAsync(Guid? id, object body) => SendAsync(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? "api/directory/dioceses" : $"api/directory/dioceses/{id}", body);
    public Task SaveChurchAsync(Guid? id, object body) => SendAsync(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? "api/directory/churches" : $"api/directory/churches/{id}", body);
    private async Task<T?> GetAsync<T>(string path) { using var response = await SendCoreAsync(new HttpRequestMessage(HttpMethod.Get, path)); return await response.Content.ReadFromJsonAsync<T>(JsonOptions); }
    private static string E(string? value)=>Uri.EscapeDataString(value??string.Empty);
    private async Task SendAsync(HttpMethod method, string path, object body) { using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body, options: JsonOptions) }; using var response = await SendCoreAsync(request); }
    private async Task<HttpResponseMessage> SendCoreAsync(HttpRequestMessage request)
    {
        var client = clients.CreateClient(); client.BaseAddress = new Uri(configuration["ChurchDirectory:ApiBaseUrl"] ?? throw new InvalidOperationException("ChurchDirectory:ApiBaseUrl is required.")); request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await tokens.GetServiceTokenAsync()); var response = await client.SendAsync(request);
        if (!response.IsSuccessStatusCode) { var problem = await response.Content.ReadAsStringAsync(); var detail = response.StatusCode == System.Net.HttpStatusCode.Conflict ? " A duplicate directory record already exists." : string.IsNullOrWhiteSpace(problem) ? string.Empty : $" Response: {problem[..Math.Min(problem.Length, 1000)]}"; var correlationId=response.Headers.TryGetValues("X-Correlation-ID",out var values)?values.FirstOrDefault():null;throw new HttpRequestException($"Church Directory API returned {(int)response.StatusCode} ({response.ReasonPhrase}).{detail} CorrelationId={correlationId}", null, response.StatusCode); } return response;
    }
}
public sealed record DioceseDto(Guid Id, string Name, string? BishopName, string CountryCode, bool IsActive, int ChurchCount);
public sealed record DioceseDetailsDto(Guid Id, string Name, string? BishopName, string CountryCode, bool IsActive);
public sealed record ChurchDto(Guid Id, Guid? DioceseId, string Name, string? DioceseName, string? RegistrationNumber, string CountryCode, string? City, string? Address, string? ContactEmail, string? ContactPhone, bool IsActive);
public sealed record ChurchDetailsDto(Guid Id, Guid? DioceseId, string Name, string? RegistrationNumber, string CountryCode, string? City, string? Address, string? ContactEmail, string? ContactPhone, bool IsActive);
