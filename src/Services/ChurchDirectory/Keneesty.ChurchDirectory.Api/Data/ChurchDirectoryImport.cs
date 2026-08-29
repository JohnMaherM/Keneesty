using System.Text.Json;
using Keneesty.ChurchDirectory.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Keneesty.ChurchDirectory.Api.Data;

public static class ChurchDirectoryImport
{
    public static async Task ApplyAsync(IServiceProvider services, IHostEnvironment environment)
    {
        await using var scope = services.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<ChurchDirectoryDbContext>();
        var path = Path.Combine(environment.ContentRootPath, "Data", "Seed", "egypt-directory.json"); if (!File.Exists(path)) return;
        await using var transaction = await db.Database.BeginTransactionAsync();
        await using var stream = File.OpenRead(path); var data = await JsonSerializer.DeserializeAsync<ImportFile>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web)) ?? throw new InvalidOperationException("Church directory import file is invalid.");
        var dioceses = await db.Dioceses.ToDictionaryAsync(x => x.DirectoryCode); var ids = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in data.Dioceses)
        {
            if (!dioceses.TryGetValue(row.DirectoryCode, out var item)) { item = new Diocese { Id=Guid.NewGuid(), DirectoryCode=row.DirectoryCode, Name=row.Name, NormalizedName=Normalize(row.Name), CountryCode="EG" }; db.Dioceses.Add(item); }
            item.Name=row.Name; item.NormalizedName=Normalize(row.Name); item.BishopName=row.BishopName; item.IsActive=row.IsActive; ids[row.DirectoryCode]=item.Id;
        }
        await db.SaveChangesAsync();
        var churches = await db.Churches.ToDictionaryAsync(x => x.DirectoryCode);
        foreach (var row in data.Churches)
        {
            if (!churches.TryGetValue(row.DirectoryCode, out var item)) { item = new Church { Id=Guid.NewGuid(), DirectoryCode=row.DirectoryCode, Name=row.Name, NormalizedName=Normalize(row.Name), CountryCode="EG", ChurchType=row.ChurchType, VerificationStatus=row.VerificationStatus }; db.Churches.Add(item); }
            item.DioceseId=row.DioceseCode is not null && ids.TryGetValue(row.DioceseCode, out var id) ? id : null; item.Name=row.Name; item.NormalizedName=Normalize(row.Name); item.ChurchType=row.ChurchType; item.Address=row.Address; item.IsActive=row.IsActive; item.VerificationStatus=row.VerificationStatus;
        }
        await db.SaveChangesAsync(); await transaction.CommitAsync();
    }
    private static string Normalize(string value) => string.Join(' ', value.Trim().ToUpperInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    private sealed record ImportFile(IReadOnlyList<DioceseRow> Dioceses, IReadOnlyList<ChurchRow> Churches);
    private sealed record DioceseRow(string DirectoryCode,string Name,string? BishopName,bool IsActive);
    private sealed record ChurchRow(string DirectoryCode,string? DioceseCode,string Name,string ChurchType,string? Address,bool IsActive,string VerificationStatus);
}
