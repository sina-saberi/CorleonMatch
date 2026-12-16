using CorleonMatch.Application;
using CorleonMatch.Infrastructure.Authentication;
using CorleonMatch.Web.Extensions;
using CorleonMatch.Web.Realtime;

var exportPath = args.Length == 2 && args[0] == "--export-openapi" ? args[1] : null;
var builder = WebApplication.CreateBuilder(exportPath is null ? args : []);
if (exportPath is not null)
    builder.Configuration["ConnectionStrings:Default"] = "Host=localhost;Database=contract;Username=contract";

builder.Host.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddWebServices();
builder.Services.AddRealtime();

var app = builder.Build();


app.ConfigureMiddleware();
app.MapControllers();
app.MapRealtime();
app.MapApiDocumentation();
app.MapSpaFallback();

if (exportPath is not null)
{
    await app.ExportApiContractAsync(exportPath);
    return;
}

await app.InitializeDatabaseAsync(args);
app.Run();
