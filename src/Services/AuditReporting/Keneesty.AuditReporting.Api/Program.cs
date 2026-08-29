using Keneesty.BuildingBlocks;

var builder = WebApplication.CreateBuilder(args).AddKeneestyServiceDefaults("audit-reporting");
var app = builder.Build().UseKeneestyServiceDefaults();
var api = app.MapGroup("/api/audit").RequireAuthorization();
api.MapGet("/capabilities", () => Results.Ok(new[] { "immutable-audit-events", "aggregated-dashboard", "sla-reports", "workload-reports", "privacy-thresholds" }));
app.Run();
public partial class Program;
