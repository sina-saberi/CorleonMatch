using CorleonMatch.Application;
using CorleonMatch.Infrastructure.Authentication;
using CorleonMatch.Web.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Host.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddWebServices();

var app = builder.Build();

await app.InitializeDatabaseAsync(args);
app.ConfigureMiddleware();
app.MapControllers();
if (app.Environment.IsDevelopment()) app.MapOpenApi();
app.MapSpaFallback();

app.Run();
