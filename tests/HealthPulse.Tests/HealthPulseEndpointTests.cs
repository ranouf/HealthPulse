using System.Net;
using System.Security.Claims;
using System.Text.Json;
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
    public async Task HostCanRequireAuthorizationAndHideConfigurationValues()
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
                "do-not-expose-this-secret", new Exception("do-not-expose-this-secret"),
                new Dictionary<string, object> { ["diagnostic"] = "failure detail" }));

        await using var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapHealthPulseUI().RequireAuthorization();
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
        Assert.Contains("do-not-expose-this-secret", json);
        using (var snapshot = JsonDocument.Parse(json))
        {
            var failing = snapshot.RootElement.GetProperty("checks").EnumerateArray()
                .Single(check => check.GetProperty("name").GetString() == "failing");
            Assert.Equal("do-not-expose-this-secret", failing.GetProperty("description").GetString());
            Assert.Equal("System.Exception", failing.GetProperty("exception").GetProperty("type").GetString());
            Assert.Equal("do-not-expose-this-secret", failing.GetProperty("exception").GetProperty("message").GetString());
            Assert.Equal("failure detail", failing.GetProperty("data").GetProperty("diagnostic").GetString());
        }
        Assert.Equal("no-store", jsonResponse.Headers.CacheControl?.ToString());

        var html = await client.GetStringAsync("/health-ui/");
        Assert.Contains("Health check status", WebUtility.HtmlDecode(html));
        Assert.Contains("monitor-search", html);
        Assert.Contains("id=\"language-select\"", html);
        Assert.Contains("id=\"initial-loading\"", html);
        Assert.Contains("i18n.js", html);
        Assert.Contains("JSON inventory", html);
        Assert.Matches("(?s)<div class=\"header-title\">\\s*<h1[^>]*>.*?</h1>\\s*<a href=\"status\"", html);
        Assert.DoesNotContain("do-not-expose-this-secret", html);
        Assert.DoesNotContain("<Storage>", html);
        Assert.DoesNotContain("The status changes observed", html);
        Assert.Contains("monitor-sidebar", await client.GetStringAsync("/health-ui/app.css"));
        Assert.Contains("Health check status", await client.GetStringAsync("/health-ui/i18n.js"));
    }

    [Fact]
    public async Task RoutesArePublicWithoutHostAuthorization()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddHealthPulseUI();
        builder.Services.AddHealthChecks().AddCheck("application", () => HealthCheckResult.Healthy());

        await using var app = builder.Build();
        app.MapHealthPulseUI();
        await app.StartAsync();
        var client = app.GetTestClient();

        foreach (var path in new[] { "/health-ui/", "/health-ui/status", "/health-ui/app.js",
                     "/health-ui/i18n.js", "/health-ui/app.css" })
        {
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(path)).StatusCode);
        }
    }

    [Fact]
    public async Task CategoriesReplaceTagsAndUncategorizedChecksRemainVisible()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddAuthentication("test")
            .AddScheme<AuthenticationSchemeOptions, HeaderAuthenticationHandler>("test", _ => { });
        builder.Services.AddAuthorization();
        builder.Services.AddHealthChecks()
            .AddCheck("existing", () => HealthCheckResult.Healthy(), tags: ["Storage", "Database"]);
        builder.Services.AddHealthPulseUI(ui =>
        {
            ui.AddCategory("Database", checks => checks
                .AddCheck("main-sql", () => HealthCheckResult.Healthy(), tags: ["old-tag"])
                .AddCheck("cosmos", () => HealthCheckResult.Healthy()));
            ui.AddCategory("Configuration", checks => checks
                .AddCheck("mail-settings", () => HealthCheckResult.Healthy())
                .AddCheck("payment-settings", () => HealthCheckResult.Healthy()));
            ui.AddCheck("multi-category", () => HealthCheckResult.Healthy(),
                tags: ["Database", "Storage"]);
            ui.AddCheck("uncategorized", () => HealthCheckResult.Healthy());
        });

        await using var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapHealthPulseUI();
        await app.StartAsync();
        var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Test-User", "allowed");

        using var snapshot = JsonDocument.Parse(await client.GetStringAsync("/health-ui/status"));
        Assert.Equal(["Database", "Configuration"], snapshot.RootElement.GetProperty("categories")
            .EnumerateArray().Select(category => category.GetString()));
        var checks = snapshot.RootElement.GetProperty("checks").EnumerateArray().ToDictionary(
            check => check.GetProperty("name").GetString()!);
        Assert.Equal(["Database"], checks["main-sql"].GetProperty("categories")
            .EnumerateArray().Select(category => category.GetString()));
        Assert.Equal(["Configuration"], checks["mail-settings"].GetProperty("categories")
            .EnumerateArray().Select(category => category.GetString()));
        Assert.Equal(["Database", "Storage"], checks["multi-category"].GetProperty("categories")
            .EnumerateArray().Select(category => category.GetString()));
        Assert.Empty(checks["uncategorized"].GetProperty("categories").EnumerateArray());
        Assert.Equal(["Storage", "Database"], checks["existing"].GetProperty("categories")
            .EnumerateArray().Select(category => category.GetString()));
        Assert.Empty(snapshot.RootElement.GetProperty("providers").EnumerateArray());
    }

    [Fact]
    public async Task TranslationAndAssetFilesAreServedFromConfiguration()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"healthpulse-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            var english = Path.Combine(directory, "en.json");
            var french = Path.Combine(directory, "fr.json");
            var frenchOverride = Path.Combine(directory, "fr-override.json");
            var html = Path.Combine(directory, "page.html");
            var css = Path.Combine(directory, "style.css");
            await File.WriteAllTextAsync(english, """{"title":"Service status","checks.Main SQL":"Primary SQL"}""");
            await File.WriteAllTextAsync(french, """{"title":"État des services","controls":"Contrôles"}""");
            await File.WriteAllTextAsync(frenchOverride, """{"title":"État des vérifications"}""");
            await File.WriteAllTextAsync(html, "<html><title>{{TITLE}}</title><main data-default-title=\"{{DEFAULT_TITLE}}\"></main></html>");
            await File.WriteAllTextAsync(css, "body{color:red}");

            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseTestServer();
            builder.Services.AddAuthentication("test")
                .AddScheme<AuthenticationSchemeOptions, HeaderAuthenticationHandler>("test", _ => { });
            builder.Services.AddAuthorization();
            builder.Services.AddHealthPulseUI(configureUi: ui =>
            {
                ui.DetectBrowserLanguage = true;
                ui.AddTranslationsFromFile("en", english)
                    .AddTranslationsFromFile("fr", french)
                    .AddTranslationsFromFile("fr", frenchOverride)
                    .UseHtmlFile(html)
                    .UseCssFile(css);
            });

            await using var app = builder.Build();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapHealthPulseUI();
            await app.StartAsync();
            var client = app.GetTestClient();
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health-ui/i18n.js")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health-ui/app.css")).StatusCode);

            client.DefaultRequestHeaders.Add("X-Test-User", "allowed");
            var script = await client.GetStringAsync("/health-ui/i18n.js");
            const string prefix = "window.HealthPulseTranslationConfig = ";
            Assert.StartsWith(prefix, script);
            using var configuration = JsonDocument.Parse(script[prefix.Length..script.IndexOf(';')]);
            Assert.True(configuration.RootElement.GetProperty("detectBrowserLanguage").GetBoolean());
            var translations = configuration.RootElement.GetProperty("translations");
            Assert.Equal("Primary SQL", translations.GetProperty("en").GetProperty("checks.Main SQL").GetString());
            Assert.Equal("État des vérifications", translations.GetProperty("fr").GetProperty("title").GetString());
            Assert.Equal("Contrôles", translations.GetProperty("fr").GetProperty("controls").GetString());
            Assert.Contains("Health check status", script);
            Assert.Equal("body{color:red}",
                (await client.GetStringAsync("/health-ui/app.css")).Trim());
            Assert.Equal("<html><title>Health check status</title><main data-default-title=\"true\"></main></html>",
                await client.GetStringAsync("/health-ui/"));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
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
