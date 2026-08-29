using Keneesty.BuildingBlocks;

var builder = WebApplication.CreateBuilder(args).AddKeneestyServiceDefaults("tenant-provisioning");
var app = builder.Build().UseKeneestyServiceDefaults();
var api = app.MapGroup("/api/provisioning").RequireAuthorization();
api.MapGet("/capabilities", () => Results.Ok(new[] { "tenant-metadata", "hosting-models", "database-engines", "provisioning-status", "health-metadata", "secret-references" }));
app.Run();
public partial class Program;
