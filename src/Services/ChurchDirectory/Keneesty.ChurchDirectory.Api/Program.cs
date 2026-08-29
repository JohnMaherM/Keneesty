using Keneesty.BuildingBlocks;
using Keneesty.ChurchDirectory.Api.Data;
using Microsoft.EntityFrameworkCore;

var builder=WebApplication.CreateBuilder(args).AddKeneestyServiceDefaults("church-directory");
var connectionString=builder.Configuration.GetConnectionString("ChurchDirectoryDatabase")??throw new InvalidOperationException("ConnectionStrings:ChurchDirectoryDatabase is required.");
builder.Services.AddDbContext<ChurchDirectoryDbContext>(options=>options.UseSqlServer(connectionString));
builder.Services.AddControllers();
builder.Services.AddAuthorization(options=>options.AddPolicy("SuperAdmin",policy=>policy.RequireClaim("keneesty:is_super_admin","true")));
var app=builder.Build().UseKeneestyServiceDefaults();
app.MapControllers();
await using(var scope=app.Services.CreateAsyncScope())await scope.ServiceProvider.GetRequiredService<ChurchDirectoryDbContext>().Database.MigrateAsync();
await ChurchDirectoryImport.ApplyAsync(app.Services,app.Environment);
await app.RunAsync();
public partial class Program;
