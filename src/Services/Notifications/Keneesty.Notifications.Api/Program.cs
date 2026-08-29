using Keneesty.BuildingBlocks;

var builder = WebApplication.CreateBuilder(args).AddKeneestyServiceDefaults("notifications");
var app = builder.Build().UseKeneestyServiceDefaults();
var api = app.MapGroup("/api/notifications").RequireAuthorization();
api.MapGet("/capabilities", () => Results.Ok(new[] { "templates", "email", "sms", "in-app", "delivery-status" }));
app.Run();
public partial class Program;
