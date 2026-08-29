using Keneesty.BuildingBlocks;
using Keneesty.PlatformAdministration.Api.Data;
using Keneesty.PlatformAdministration.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Keneesty.PlatformAdministration.Api.Controllers;

[ApiController,Authorize(Policy="SuperAdmin"),Route("api/platform/settings")]
public sealed class SystemConfigurationsController(PlatformAdministrationDbContext db):ControllerBase
{
    private static readonly string[] Forbidden=["password","secret","credential","connectionstring","token","apikey","privatekey"];

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] SettingsQuery filter,CancellationToken ct)
    {
        var query=db.SystemConfigurations.AsNoTracking().AsQueryable().WhereText(x=>x.Key,filter.Key).WhereText(x=>x.DisplayName,filter.Name);
        if(!string.IsNullOrWhiteSpace(filter.Category))query=query.Where(x=>x.Category==filter.Category);
        if(filter.ValueType.HasValue)query=query.Where(x=>x.ValueType==filter.ValueType);
        if(filter.IsActive.HasValue)query=query.Where(x=>x.IsActive==filter.IsActive);
        var total=await query.CountAsync(ct);var page=GridFiltering.ValidPage(filter.Page);var size=GridFiltering.ValidPageSize(filter.PageSize);
        query=(filter.SortBy?.ToLowerInvariant(),filter.SortDirection=="desc") switch{("key",false)=>query.OrderBy(x=>x.Key),("key",true)=>query.OrderByDescending(x=>x.Key),("category",false)=>query.OrderBy(x=>x.Category),("category",true)=>query.OrderByDescending(x=>x.Category),("valuetype",false)=>query.OrderBy(x=>x.ValueType),("valuetype",true)=>query.OrderByDescending(x=>x.ValueType),("isactive",false)=>query.OrderBy(x=>x.IsActive),("isactive",true)=>query.OrderByDescending(x=>x.IsActive),("displayname",true)=>query.OrderByDescending(x=>x.DisplayName),_=>query.OrderBy(x=>x.Category).ThenBy(x=>x.DisplayName)};
        var items=await query.Skip((page-1)*size).Take(size).ToListAsync(ct);return Ok(GridFiltering.Page(items,total,page,size));
    }

    [HttpGet("categories")]
    public async Task<IActionResult> Categories(CancellationToken ct)=>Ok(await db.SystemConfigurations.AsNoTracking().Select(x=>x.Category).Distinct().OrderBy(x=>x).ToListAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id,CancellationToken ct){var item=await db.SystemConfigurations.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id,ct);return item is null?NotFound():Ok(item);}

    [HttpPost]
    public async Task<IActionResult> Create(SaveConfigurationRequest request,CancellationToken ct)
    {
        var error=Validate(request);if(error is not null)return BadRequest(new{error});var key=request.Key.Trim().ToUpperInvariant();if(await db.SystemConfigurations.AnyAsync(x=>x.Key==key,ct))return Conflict(new{error="Configuration key already exists."});
        var item=new SystemConfiguration{Id=Guid.NewGuid(),Key=key,DisplayName=request.DisplayName.Trim(),Category=request.Category.Trim(),Value=request.Value.Trim(),ValueType=request.ValueType,Description=Clean(request.Description),IsActive=request.IsActive};db.SystemConfigurations.Add(item);AdminAudit.Add(db,"configuration.created","SystemConfiguration",item.Id,$"System configuration created: {item.Key}");await db.SaveChangesAsync(ct);return CreatedAtAction(nameof(Get),new{id=item.Id},item);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id,SaveConfigurationRequest request,CancellationToken ct)
    {
        var item=await db.SystemConfigurations.SingleOrDefaultAsync(x=>x.Id==id,ct);if(item is null)return NotFound();var error=Validate(request);if(error is not null)return BadRequest(new{error});if(item.IsProtected&&request.Key.Trim().ToUpperInvariant()!=item.Key)return BadRequest(new{error="Protected configuration keys cannot be renamed."});
        item.DisplayName=request.DisplayName.Trim();item.Category=request.Category.Trim();item.Value=request.Value.Trim();item.ValueType=request.ValueType;item.Description=Clean(request.Description);item.IsActive=request.IsActive;item.UpdatedAtUtc=DateTimeOffset.UtcNow;AdminAudit.Add(db,"configuration.updated","SystemConfiguration",id,$"System configuration updated: {item.Key}");await db.SaveChangesAsync(ct);return NoContent();
    }

    private static string? Validate(SaveConfigurationRequest request){if(string.IsNullOrWhiteSpace(request.Key)||string.IsNullOrWhiteSpace(request.DisplayName)||string.IsNullOrWhiteSpace(request.Category))return "Key, display name, and category are required.";var key=request.Key.Replace("_","").Replace(".","").ToLowerInvariant();if(Forbidden.Any(key.Contains))return "Secrets, credentials, passwords, tokens, and connection strings are not allowed in system configuration.";if(request.Value.Length>2000)return "Value is too long.";if(request.ValueType is ConfigurationValueType.Number or ConfigurationValueType.DurationMinutes&&!decimal.TryParse(request.Value,out _))return "A numeric value is required.";if(request.ValueType==ConfigurationValueType.Boolean&&!bool.TryParse(request.Value,out _))return "A boolean value is required.";return null;}
    private static string? Clean(string? value)=>string.IsNullOrWhiteSpace(value)?null:value.Trim();
}

public sealed class SettingsQuery{public string? Key{get;set;}public string? Name{get;set;}public string? Category{get;set;}public ConfigurationValueType? ValueType{get;set;}public bool? IsActive{get;set;}public string? SortBy{get;set;}public string? SortDirection{get;set;}public int Page{get;set;}=1;public int PageSize{get;set;}=25;}
public sealed record SaveConfigurationRequest(string Key,string DisplayName,string Category,string Value,ConfigurationValueType ValueType,string? Description,bool IsActive=true);
