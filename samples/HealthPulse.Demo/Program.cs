using System.Security.Claims;
using System.Text.Encodings.Web;
using HealthPulse;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddAuthentication("demo")
    .AddScheme<AuthenticationSchemeOptions, DemoAuthenticationHandler>("demo", _ => { });
builder.Services.AddAuthorization();
builder.Services.AddHealthPulseUI(ui =>
{
    ui.AddCategory("Database", checks => checks
        .AddCheck("Main database", () => Environment.GetEnvironmentVariable("HEALTHPULSE_DEMO_FAIL") == "1"
            ? HealthCheckResult.Unhealthy()
            : HealthCheckResult.Healthy()));
    ui.AddCategory("Configuration", checks => checks
        .AddCheck("Mail settings", () => HealthCheckResult.Healthy())
        .AddCheck("Payment settings", () => HealthCheckResult.Healthy()));
    ui.AddCategory("Storage", checks => checks
        .AddCheck("Attachments", () => HealthCheckResult.Healthy()));
    ui.AddCheck("Shared dependency", () => HealthCheckResult.Healthy(), tags: ["Database", "Storage"]);
    ui.AddCheck("Application", () => HealthCheckResult.Healthy());
});

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthPulseUI();
app.Run();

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
