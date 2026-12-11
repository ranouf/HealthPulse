using System.Security.Claims;
using System.Text.Encodings.Web;
using Azure.Storage.Blobs;
using HealthPulse;
using Microsoft.Azure.Cosmos;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);
// Expected local dependency failures are visible in the UI without flooding the demo console.
builder.Logging.AddFilter("Microsoft.Extensions.Diagnostics.HealthChecks.DefaultHealthCheckService", LogLevel.Critical);
builder.Services.AddAuthentication("demo")
    .AddScheme<AuthenticationSchemeOptions, DemoAuthenticationHandler>("demo", _ => { });
builder.Services.AddAuthorization();

// These local fallback endpoints make the demo runnable without external services.
// Supply real settings through configuration to see successful dependency checks.
var sql = builder.Configuration.GetConnectionString("MainDatabase") ??
    "Server=127.0.0.1,1;Database=master;User Id=demo;Password=demo;Connect Timeout=2;TrustServerCertificate=True";
builder.Services.AddSingleton(_ => new CosmosClient(
    builder.Configuration["Cosmos:Endpoint"] ?? "https://127.0.0.1:1",
    builder.Configuration["Cosmos:Key"] ?? Convert.ToBase64String(new byte[64]),
    new CosmosClientOptions { RequestTimeout = TimeSpan.FromSeconds(2) }));
builder.Services.AddSingleton(_ => new BlobServiceClient(
    builder.Configuration.GetConnectionString("BlobStorage") ?? "UseDevelopmentStorage=true"));

var demoUrl = (builder.Configuration["Demo:BaseUrl"] ?? "http://localhost:5099").TrimEnd('/');
var pingUrl = new Uri($"{demoUrl}/demo-ping");
var sharedApiUrl = new Uri($"{demoUrl}/demo-shared-api");
builder.Services.AddHealthChecks()
    .AddUrlGroup(sharedApiUrl, name: "Shared API", tags: ["Database", "Storage"])
    .AddUrlGroup(pingUrl); // Package default name: uri-group. No tags: no category.

builder.Services.AddHealthPulseUI(ui =>
{
    ui.AddCategory("Database", checks => checks
        .AddSqlServer(sql, name: "Main SQL", timeout: TimeSpan.FromSeconds(4))
        .AddAzureCosmosDB(timeout: TimeSpan.FromSeconds(4))); // Default name: azure_cosmosdb.
    ui.AddCategory("Configuration", checks => checks
        .AddCheck("Mail settings", () => CheckSetting(builder.Configuration, "Mail:Host"))
        .AddCheck("Payment settings", () => CheckSetting(builder.Configuration, "Payment:Endpoint")));
    ui.AddCategory("Storage", checks => checks
        .AddAzureBlobStorage(name: "Attachments", timeout: TimeSpan.FromSeconds(4)));
    ui.AddCheck("Application", () => HealthCheckResult.Healthy());
}, options =>
{
    options.DetectBrowserLanguage = true;
    options.AddTranslationsFromFile("fr", "healthpulse.fr.json");
    options.AddTranslationsFromFile("fr-CA", "healthpulse.fr-ca.json");
});

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/demo-ping", () => Results.Ok("ok")).AllowAnonymous();
// The real HTTP health check observes healthy, failed, healthy responses on successive runs.
var sharedApiRequests = 0;
app.MapGet("/demo-shared-api", () => Interlocked.Increment(ref sharedApiRequests) % 3 == 2
    ? Results.StatusCode(503) : Results.Ok("ok")).AllowAnonymous();
app.MapHealthPulseUI();
app.Run();

static HealthCheckResult CheckSetting(IConfiguration configuration, string key) =>
    string.IsNullOrWhiteSpace(configuration[key])
        ? HealthCheckResult.Degraded()
        : HealthCheckResult.Healthy();

// This scheme grants access solely in the local demo. Do not copy it into an application.
sealed class DemoAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "demo")], Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(
            new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
    }
}
