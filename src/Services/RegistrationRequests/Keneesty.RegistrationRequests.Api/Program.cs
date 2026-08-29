using Keneesty.BuildingBlocks;

var builder = WebApplication.CreateBuilder(args).AddKeneestyServiceDefaults("registration-requests");
var app = builder.Build().UseKeneestyServiceDefaults();
var api = app.MapGroup("/api/requests").RequireAuthorization();
api.MapGet("/capabilities", () => Results.Ok(new[] { "activation-requests", "new-church-requests", "review", "approval", "assignment", "activation-confirmation", "closure", "sla" }));
app.Run();
public partial class Program;
