using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using HealthPulse;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace HealthPulse.Tests;

public sealed class HealthPulseEndpointTests
{
    [Fact]
    public async Task RoutesRequireAuthorizationAndHideSecrets()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Storage:Secret"] = "do-not-expose-this-secret"
        });
        builder.Services.AddAuthentication("test")
            .AddScheme<AuthenticationSchemeOptions, HeaderAuthenticationHandler>("test", _ => { });
        builder.Services.AddAuthorization();
        builder.Services.AddHealthPulseUI(options => options
            .AddProvider("<Storage>", "infrastructure", "blob", true, "Storage:Secret")
            .AddProvider("Mail", "messaging", configurationKeys: ["Mail:Key"]));
        builder.Services.AddHealthChecks()
            .AddCheck("blob", () => HealthCheckResult.Healthy("do-not-expose-this-secret"))
            .AddCheck("failing", () => HealthCheckResult.Unhealthy(
                "do-not-expose-this-secret", new Exception("do-not-expose-this-secret")));

        await using var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapHealthPulseUI();
        await app.StartAsync();
        var client = app.GetTestClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/health-ui/status")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/health-ui/")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/health-ui/app.js")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/health-ui/i18n.js")).StatusCode);

        client.DefaultRequestHeaders.Add("X-Test-User", "allowed");
        var jsonResponse = await client.GetAsync("/health-ui/status");
        var json = await jsonResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, jsonResponse.StatusCode);
        Assert.Contains("Unhealthy", json);
        Assert.Contains("\"checks\"", json);
        Assert.DoesNotContain("\"servlets\"", json);
        Assert.DoesNotContain("\"jobs\"", json);
        Assert.Contains("not_configured", json);
        Assert.Contains("\"state\":\"unhealthy\"", json);
        Assert.DoesNotContain("do-not-expose-this-secret", json);
        Assert.Equal("no-store", jsonResponse.Headers.CacheControl?.ToString());

        var html = await client.GetStringAsync("/health-ui/");
        Assert.Contains("Health check status", WebUtility.HtmlDecode(html));
        Assert.Contains("monitor-search", html);
        Assert.Contains("i18n.js", html);
        Assert.Contains("JSON inventory", html);
        Assert.Matches("(?s)<div class=\"header-title\">\\s*<h1[^>]*>.*?</h1>\\s*<a href=\"status\"", html);
        Assert.DoesNotContain("do-not-expose-this-secret", html);
        Assert.DoesNotContain("<Storage>", html);
        Assert.DoesNotContain("The status changes observed", html);
        Assert.Contains("monitor-sidebar", await client.GetStringAsync("/health-ui/app.css"));
        Assert.Contains("ヘルスチェックの状態", await client.GetStringAsync("/health-ui/i18n.js"));
    }

    private sealed class HeaderAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.ContainsKey("X-Test-User"))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "tester")], Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(
                new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
        }
    }
}
