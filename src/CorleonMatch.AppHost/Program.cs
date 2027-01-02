using Aspire.Hosting;

var builder = DistributedApplication.CreateBuilder(args);

var postgresUser = builder.AddParameter("postgres-user", "corleonmatch");
var postgresPassword = builder.AddParameter("postgres-password", secret: true);
// Let Aspire allocate the proxy port; fixed ephemeral-range ports can be reserved by Windows.
var postgres = builder.AddPostgres("postgres", postgresUser, postgresPassword)
    .WithImageRegistry("docker.arvancloud.ir")
    .WithImage("library/postgres")
    .WithImageTag("17")
    .WithDataVolume("corleonmatch-dev-db");
var database = postgres.AddDatabase("Default", "corleonmatch");

var minioUser = builder.AddParameter("minio-user", "corleonmatch");
var minioPassword = builder.AddParameter("minio-password", secret: true);
var minio = builder.AddContainer("minio", "minio/minio", "latest")
    .WithImageRegistry("mirror-docker.runflare.com")
    .WithEnvironment("MINIO_ROOT_USER", minioUser)
    .WithEnvironment("MINIO_ROOT_PASSWORD", minioPassword)
    .WithArgs("server", "/data", "--console-address", ":9001")
    .WithVolume("corleonmatch-minio-data", "/data")
    .WithHttpEndpoint(targetPort: 9000, name: "api")
    .WithHttpEndpoint(targetPort: 9001, name: "console")
    .WithHttpHealthCheck("/minio/health/live", endpointName: "api");

var adminUser = builder.AddParameter("admin-user", "scorleon");
var adminPassword = builder.AddParameter("admin-password", secret: true);

var web = builder.AddProject<Projects.CorleonMatch_Web>("web", launchProfileName: "http")
    .WithReference(database)
    .WaitFor(database)
    .WithEnvironment("Minio__Endpoint", minio.GetEndpoint("api"))
    .WithEnvironment("Minio__AccessKey", minioUser)
    .WithEnvironment("Minio__SecretKey", minioPassword)
    .WaitFor(minio)
    .WithEnvironment("Administrator__UserName", adminUser)
    .WithEnvironment("Administrator__Password", adminPassword)
    .WithEnvironment("Administrator__DisplayName", "سینا صابری")
    .WithEnvironment("Administrator__Email", "sinacorleon@gmail.com");

if (!string.IsNullOrWhiteSpace(builder.Configuration["Parameters:telegram-bot-token"]))
{
    var telegramBotToken = builder.AddParameter("telegram-bot-token", secret: true);
    web.WithEnvironment("Telegram__BotToken", telegramBotToken);
}

// Telemetry settings belong to local AppHost configuration/user secrets, like the
// other development resources. Forward only the supported extractor options.
foreach (var setting in new[] { "EnableTrustedDevelopmentExtraction", "ExtractorRuntime", "ExtractorPath",
    "ExtractorSha256", "WslDistribution", "WslExecutable" })
{
    if (builder.Configuration[$"Telemetry:{setting}"] is { Length: > 0 } value)
        web.WithEnvironment($"Telemetry__{setting}", value);
}

builder.AddViteApp("frontend", "../CorleonMatch.Web/ClientApp")
    .WithEndpoint("http", endpoint =>
    {
        endpoint.Port = 5173;
        endpoint.TargetPort = 5173;
        endpoint.TargetHost = "0.0.0.0";
        endpoint.IsProxied = false;
    })
    .WithReference(web)
    .WithEnvironment("API_BASE_URL", web.GetEndpoint("http"))
    .WaitFor(web);

builder.Build().Run();
