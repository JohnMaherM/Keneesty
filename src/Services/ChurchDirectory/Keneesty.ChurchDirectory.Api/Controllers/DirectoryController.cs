using Keneesty.ChurchDirectory.Api.Data;
using Keneesty.ChurchDirectory.Api.Domain;
using Keneesty.BuildingBlocks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Keneesty.ChurchDirectory.Api.Controllers;

[ApiController, Authorize, Route("api/directory")]
public sealed class DirectoryController(ChurchDirectoryDbContext db) : ControllerBase
{
    [HttpGet("dioceses")]
    public async Task<IActionResult> Dioceses([FromQuery] DioceseGridQuery filter, CancellationToken ct)
    {
        var query=db.Dioceses.AsNoTracking().AsQueryable();
        query=query.WhereText(x=>x.Name,filter.Name,filter.NameOperator??TextFilterOperator.Contains).WhereText(x=>x.CountryCode,filter.CountryCode,filter.CountryCodeOperator??TextFilterOperator.Contains).WhereText(x=>x.BishopName,filter.BishopName,filter.BishopNameOperator??TextFilterOperator.Contains);
        if(filter.MinimumChurchCount.HasValue)query=query.Where(x=>x.Churches.Count>=filter.MinimumChurchCount);if(filter.MaximumChurchCount.HasValue)query=query.Where(x=>x.Churches.Count<=filter.MaximumChurchCount);
        if(filter.IsActive.HasValue) query=query.Where(x=>x.IsActive==filter.IsActive);
        var total=await query.CountAsync(ct); var page=filter.ValidPage; var size=filter.ValidPageSize;
        query=(filter.SortBy?.ToLowerInvariant(),filter.Descending) switch{("countrycode",false)=>query.OrderBy(x=>x.CountryCode),("countrycode",true)=>query.OrderByDescending(x=>x.CountryCode),("bishopname",false)=>query.OrderBy(x=>x.BishopName),("bishopname",true)=>query.OrderByDescending(x=>x.BishopName),("churchcount",false)=>query.OrderBy(x=>x.Churches.Count),("churchcount",true)=>query.OrderByDescending(x=>x.Churches.Count),("isactive",false)=>query.OrderBy(x=>x.IsActive),("isactive",true)=>query.OrderByDescending(x=>x.IsActive),("name",true)=>query.OrderByDescending(x=>x.Name),_=>query.OrderBy(x=>x.Name)};
        var items=await query.Skip((page-1)*size).Take(size).Select(x=>new{x.Id,x.Name,x.BishopName,x.CountryCode,x.IsActive,ChurchCount=x.Churches.Count}).ToListAsync(ct);
        return Ok(Paged(items,total,page,size));
    }

    [HttpGet("dioceses/lookup")]
    public async Task<IActionResult> DioceseLookup(CancellationToken ct) => Ok(await db.Dioceses.AsNoTracking().Where(x=>x.IsActive).OrderBy(x=>x.Name).Select(x=>new{x.Id,x.Name,x.BishopName,x.CountryCode,x.IsActive,ChurchCount=x.Churches.Count}).ToListAsync(ct));

    [HttpGet("dioceses/{id:guid}")]
    public async Task<IActionResult> Diocese(Guid id,CancellationToken ct) { var item=await db.Dioceses.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id,ct);return item is null?NotFound():Ok(item); }

    [HttpPost("dioceses"),Authorize(Policy="SuperAdmin")]
    public async Task<IActionResult> CreateDiocese(SaveDioceseRequest request,CancellationToken ct)
    {
        var normalized=CleanRequired(request.Name).ToUpperInvariant();var country=CleanRequired(request.CountryCode).ToUpperInvariant();
        if(normalized.Length==0||country.Length!=2) return BadRequest();
        if(await db.Dioceses.AnyAsync(x=>x.NormalizedName==normalized&&x.CountryCode==country,ct)) return Conflict(new{error="A diocese with the same name and country already exists."});
        var item=new Diocese{Id=Guid.NewGuid(),DirectoryCode=$"DIO-M-{Guid.NewGuid():N}"[..20],Name=request.Name.Trim(),NormalizedName=normalized,BishopName=Clean(request.BishopName),CountryCode=country};
        db.Dioceses.Add(item);AddAudit("diocese.created","Diocese",item.Id,$"Diocese created: {item.Name}");await db.SaveChangesAsync(ct);return CreatedAtAction(nameof(Diocese),new{id=item.Id},new{item.Id});
    }

    [HttpPut("dioceses/{id:guid}"),Authorize(Policy="SuperAdmin")]
    public async Task<IActionResult> UpdateDiocese(Guid id,SaveDioceseRequest request,CancellationToken ct)
    {
        var item=await db.Dioceses.FindAsync([id],ct);if(item is null)return NotFound();var normalized=CleanRequired(request.Name).ToUpperInvariant();var country=CleanRequired(request.CountryCode).ToUpperInvariant();
        if(await db.Dioceses.AnyAsync(x=>x.Id!=id&&x.NormalizedName==normalized&&x.CountryCode==country,ct))return Conflict(new{error="A diocese with the same name and country already exists."});
        item.Name=request.Name.Trim();item.NormalizedName=normalized;item.BishopName=Clean(request.BishopName);item.CountryCode=country;item.IsActive=request.IsActive;AddAudit("diocese.updated","Diocese",id,$"Diocese updated: {item.Name}");await db.SaveChangesAsync(ct);return NoContent();
    }

    [HttpGet("churches")]
    public async Task<IActionResult> Churches([FromQuery] ChurchGridQuery filter,CancellationToken ct)
    {
        var query=db.Churches.AsNoTracking().AsQueryable();
        if(filter.DioceseId.HasValue)query=query.Where(x=>x.DioceseId==filter.DioceseId);
        query=query.WhereText(x=>x.Name,filter.Name,filter.NameOperator??TextFilterOperator.Contains).WhereText(x=>x.City,filter.City,filter.CityOperator??TextFilterOperator.Contains).WhereText(x=>x.RegistrationNumber,filter.RegistrationNumber,filter.RegistrationNumberOperator??TextFilterOperator.Contains);
        if(filter.IsActive.HasValue)query=query.Where(x=>x.IsActive==filter.IsActive);if(!string.IsNullOrWhiteSpace(filter.VerificationStatus))query=query.Where(x=>x.VerificationStatus==filter.VerificationStatus);
        var total=await query.CountAsync(ct);var page=filter.ValidPage;var size=filter.ValidPageSize;
        query=(filter.SortBy?.ToLowerInvariant(),filter.Descending) switch{("dioceseid",false)=>query.OrderBy(x=>x.Diocese!.Name),("dioceseid",true)=>query.OrderByDescending(x=>x.Diocese!.Name),("city",false)=>query.OrderBy(x=>x.City),("city",true)=>query.OrderByDescending(x=>x.City),("registrationnumber",false)=>query.OrderBy(x=>x.RegistrationNumber),("registrationnumber",true)=>query.OrderByDescending(x=>x.RegistrationNumber),("isactive",false)=>query.OrderBy(x=>x.IsActive),("isactive",true)=>query.OrderByDescending(x=>x.IsActive),("name",true)=>query.OrderByDescending(x=>x.Name),_=>query.OrderBy(x=>x.Name)};
        var items=await query.Skip((page-1)*size).Take(size).Select(x=>new{x.Id,x.DioceseId,x.Name,DioceseName=x.Diocese!=null?x.Diocese.Name:null,x.RegistrationNumber,x.CountryCode,x.City,x.Address,x.ContactEmail,x.ContactPhone,x.IsActive,x.ChurchType,x.VerificationStatus}).ToListAsync(ct);
        return Ok(Paged(items,total,page,size));
    }

    [HttpGet("churches/{id:guid}")]
    public async Task<IActionResult> Church(Guid id,CancellationToken ct){var item=await db.Churches.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id,ct);return item is null?NotFound():Ok(item);}

    [HttpPost("churches"),Authorize(Policy="SuperAdmin")]
    public async Task<IActionResult> CreateChurch(SaveChurchRequest request,CancellationToken ct)
    {
        if(!await db.Dioceses.AnyAsync(x=>x.Id==request.DioceseId&&x.IsActive,ct))return BadRequest(new{error="An active diocese is required."});var normalized=CleanRequired(request.Name).ToUpperInvariant();var city=CleanRequired(request.City).ToUpperInvariant();
        if(await db.Churches.AnyAsync(x=>x.DioceseId==request.DioceseId&&x.NormalizedName==normalized&&x.NormalizedCity==city,ct))return Conflict(new{error="A church with the same name, city, and diocese already exists."});
        var item=Apply(new Church{Id=Guid.NewGuid(),DirectoryCode=$"CH-M-{Guid.NewGuid():N}"[..20],Name=request.Name.Trim(),NormalizedName=normalized,CountryCode=CleanRequired(request.CountryCode).ToUpperInvariant(),City=request.City.Trim(),NormalizedCity=city,ChurchType="Church",VerificationStatus="ManuallyVerified"},request);db.Churches.Add(item);AddAudit("church.created","Church",item.Id,$"Church created: {item.Name}");await db.SaveChangesAsync(ct);return CreatedAtAction(nameof(Church),new{id=item.Id},new{item.Id});
    }

    [HttpPut("churches/{id:guid}"),Authorize(Policy="SuperAdmin")]
    public async Task<IActionResult> UpdateChurch(Guid id,SaveChurchRequest request,CancellationToken ct)
    {
        var item=await db.Churches.FindAsync([id],ct);if(item is null)return NotFound();var normalized=CleanRequired(request.Name).ToUpperInvariant();var city=CleanRequired(request.City).ToUpperInvariant();if(await db.Churches.AnyAsync(x=>x.Id!=id&&x.DioceseId==request.DioceseId&&x.NormalizedName==normalized&&x.NormalizedCity==city,ct))return Conflict(new{error="A church with the same name, city, and diocese already exists."});item.Name=request.Name.Trim();item.NormalizedName=normalized;item.City=request.City.Trim();item.NormalizedCity=city;Apply(item,request);AddAudit("church.updated","Church",id,$"Church updated: {item.Name}");await db.SaveChangesAsync(ct);return NoContent();
    }

    [HttpGet("audit"),Authorize(Policy="SuperAdmin")]
    public async Task<IActionResult> Audit(CancellationToken ct)=>Ok(await db.AuditEvents.AsNoTracking().OrderByDescending(x=>x.OccurredAtUtc).Take(500).ToListAsync(ct));

    private static object Paged<T>(IReadOnlyList<T> items,int total,int page,int size)=>new{items,totalCount=total,page,pageSize=size,totalPages=(int)Math.Ceiling(total/(double)size)};
    private static string CleanRequired(string? value)=>string.Join(' ',(value??string.Empty).Trim().Split(' ',StringSplitOptions.RemoveEmptyEntries));
    private static string? Clean(string? value)=>string.IsNullOrWhiteSpace(value)?null:value.Trim();
    private static Church Apply(Church item,SaveChurchRequest r){item.DioceseId=r.DioceseId;item.RegistrationNumber=Clean(r.RegistrationNumber);item.CountryCode=CleanRequired(r.CountryCode).ToUpperInvariant();item.Address=Clean(r.Address);item.ContactEmail=Clean(r.ContactEmail);item.ContactPhone=Clean(r.ContactPhone);item.IsActive=r.IsActive;return item;}
    private void AddAudit(string action,string type,Guid id,string description)=>db.AuditEvents.Add(new DirectoryAuditEvent{Action=action,EntityType=type,EntityId=id,Description=description});
}

public class GridQuery { public int Page{get;set;}=1;public int PageSize{get;set;}=25;public string? SortBy{get;set;}public string? SortDirection{get;set;}public bool Descending=>string.Equals(SortDirection,"desc",StringComparison.OrdinalIgnoreCase);public int ValidPage=>Math.Max(1,Page);public int ValidPageSize=>Math.Clamp(PageSize<=0?25:PageSize,10,100); }
public sealed class DioceseGridQuery:GridQuery { public string? Name{get;set;}public TextFilterOperator? NameOperator{get;set;}public string? CountryCode{get;set;}public TextFilterOperator? CountryCodeOperator{get;set;}public string? BishopName{get;set;}public TextFilterOperator? BishopNameOperator{get;set;}public int? MinimumChurchCount{get;set;}public int? MaximumChurchCount{get;set;}public bool? IsActive{get;set;} }
public sealed class ChurchGridQuery:GridQuery { public Guid? DioceseId{get;set;}public string? Name{get;set;}public TextFilterOperator? NameOperator{get;set;}public string? City{get;set;}public TextFilterOperator? CityOperator{get;set;}public string? RegistrationNumber{get;set;}public TextFilterOperator? RegistrationNumberOperator{get;set;}public bool? IsActive{get;set;}public string? VerificationStatus{get;set;} }
public sealed record SaveDioceseRequest(string Name,string CountryCode,string? BishopName,bool IsActive=true);
public sealed record SaveChurchRequest(Guid DioceseId,string Name,string CountryCode,string City,string? RegistrationNumber,string? Address,string? ContactEmail,string? ContactPhone,bool IsActive=true);
