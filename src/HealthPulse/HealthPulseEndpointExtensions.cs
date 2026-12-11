using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace HealthPulse;

/// <summary>Registers and maps the protected HealthPulse dashboard.</summary>
public static class HealthPulseEndpointExtensions
{
    private static readonly IReadOnlyDictionary<string, string> CheckLabelKeys =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["sqlserver"] = "checkSqlServer",
            ["npgsql"] = "checkPostgreSql",
            ["redis"] = "checkRedis",
            ["mysql"] = "checkMySql",
            ["mongodb"] = "checkMongoDb",
            ["uri-group"] = "checkHttpEndpoint",
            ["azure_cosmosdb"] = "checkCosmosDb",
            ["azure_blob_storage"] = "checkAzureBlobStorage"
        };

    private static readonly Lazy<string> DashboardScript = new(() => ReadAsset("healthpulse.js"));
    private static readonly Lazy<string> TranslationScript = new(() => ReadAsset("healthpulse-i18n.js"));
    private static readonly Lazy<string> DashboardStyle = new(() => ReadAsset("healthpulse.css"));

    /// <summary>Registers the services and options needed by the dashboard.</summary>
    /// <param name="services">Application service collection.</param>
    /// <param name="configure">Optional dashboard configuration.</param>
    /// <returns>The application service collection.</returns>
    public static IServiceCollection AddHealthPulseUI(
        this IServiceCollection services,
        Action<HealthPulseOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddHealthChecks();
        services.AddOptions<HealthPulseOptions>();
        if (configure is not null)
        {
            services.Configure(configure);
        }

        return services;
    }

    /// <summary>Maps the authorized HTML page, status JSON and embedded assets.</summary>
    /// <param name="endpoints">Application endpoint route builder.</param>
    /// <param name="pattern">URL prefix for the dashboard; defaults to /health-ui.</param>
    /// <returns>The authorized route group.</returns>
    public static RouteGroupBuilder MapHealthPulseUI(
        this IEndpointRouteBuilder endpoints,
        string pattern = "/health-ui")
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        ArgumentException.ThrowIfNullOrWhiteSpace(pattern);

        var group = endpoints.MapGroup(pattern.TrimEnd('/')).RequireAuthorization();
        group.AddEndpointFilter(async (context, next) =>
        {
            var response = context.HttpContext.Response;
            response.Headers.CacheControl = "no-store";
            response.Headers.XContentTypeOptions = "nosniff";
            response.Headers["Referrer-Policy"] = "no-referrer";
            response.Headers.ContentSecurityPolicy =
                "default-src 'none'; script-src 'self'; style-src 'self'; connect-src 'self'; base-uri 'none'; frame-ancestors 'none'";
            return await next(context);
        });

        group.MapGet("/", (IOptions<HealthPulseOptions> options) =>
            Results.Content(RenderHtml(options.Value.Title), "text/html; charset=utf-8"));
        group.MapGet("/app.js", () => Results.Content(DashboardScript.Value, "application/javascript; charset=utf-8"));
        group.MapGet("/i18n.js", () => Results.Content(TranslationScript.Value, "application/javascript; charset=utf-8"));
        group.MapGet("/app.css", () => Results.Content(DashboardStyle.Value, "text/css; charset=utf-8"));
        group.MapGet("/status", async (HealthCheckService checks, IOptions<HealthPulseOptions> options,
            IConfiguration configuration, CancellationToken cancellationToken) =>
            Results.Json(await GetSnapshot(checks, options.Value, configuration, cancellationToken)));
        return group;
    }

    private static async Task<HealthPulseSnapshot> GetSnapshot(
        HealthCheckService checks,
        HealthPulseOptions options,
        IConfiguration configuration,
        CancellationToken cancellationToken)
    {
        var report = await checks.CheckHealthAsync(cancellationToken);
        var entries = report.Entries.Select(entry => new HealthPulseCheck(
            entry.Key,
            CheckLabelKeys.GetValueOrDefault(entry.Key),
            entry.Value.Status switch
            {
                HealthStatus.Healthy => "healthy",
                HealthStatus.Degraded => "degraded",
                _ => "unhealthy"
            },
            Math.Round(entry.Value.Duration.TotalMilliseconds)
        )).ToArray();

        var providers = options.Providers.Select(provider =>
        {
            var settings = provider.ConfigurationKeys.Select(key => new HealthPulseSetting(
                key, IsConfigured(configuration[key]))).ToArray();
            var configured = settings.Length == 0
                ? "tenant_or_legacy_config"
                : settings.All(setting => setting.Present) ? "present" : "not_configured";
            var hasCheck = provider.HealthCheckName is not null
                && report.Entries.TryGetValue(provider.HealthCheckName, out _);
            var connection = configured == "present" && hasCheck
                ? report.Entries[provider.HealthCheckName!].Status switch
                {
                    HealthStatus.Healthy => "available",
                    HealthStatus.Unhealthy => "unavailable",
                    _ => "not_verified"
                }
                : "not_verified";
            var authentication = provider.VerifiesAuthentication && connection == "available"
                ? "available" : "not_verified";
            return new HealthPulseProviderStatus(
                provider.Name, provider.Category, configured, connection, authentication, settings);
        }).ToArray();

        return new HealthPulseSnapshot(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            report.Status.ToString(), entries, providers);
    }

    private static bool IsConfigured(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        !value.StartsWith("Your", StringComparison.OrdinalIgnoreCase) &&
        !value.StartsWith("CHANGE_ME", StringComparison.OrdinalIgnoreCase);

    private static string RenderHtml(string title)
    {
        var safeTitle = WebUtility.HtmlEncode(title);
        var titleAttribute = title == "Health check status" ? " data-i18n=\"title\"" : "";
        var defaultTitle = title == "Health check status" ? "true" : "false";
        return $$"""
            <!doctype html>
            <html lang="en">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width,initial-scale=1">
              <title>{{safeTitle}}</title>
              <link rel="stylesheet" href="app.css">
              <script defer src="i18n.js"></script>
              <script defer src="app.js"></script>
            </head>
            <body>
              <main data-status-url="status" data-default-title="{{defaultTitle}}">
                <header>
                  <div class="header-title">
                    <h1{{titleAttribute}}>{{safeTitle}}</h1>
                    <a href="status" data-i18n="jsonInventory">JSON inventory</a>
                  </div>
                  <div class="controls">
                    <label for="refresh-seconds" data-i18n="refreshEvery">Refresh every</label>
                    <input id="refresh-seconds" type="number" min="5" max="300" value="30">
                    <span data-i18n="seconds">seconds</span>
                    <button id="change-refresh" type="button" data-i18n="apply">Apply</button>
                  </div>
                </header>
                <p id="last-check" class="muted" data-i18n="checking">Checking health…</p>
                <section id="initial-loading" class="initial-loading" role="status" aria-live="polite">
                  <div class="loading-spinner" aria-hidden="true"></div>
                  <strong data-i18n="loadingTitle">Loading health checks</strong>
                  <span data-i18n="loadingSubtitle">Checking services…</span>
                </section>
                <div id="dashboard-content" hidden>
                  <div id="summary" class="summary"></div>
                  <div class="dashboard">
                    <aside class="monitor-sidebar" aria-label="Checks" data-i18n-aria="controls">
                      <div class="sidebar-top">
                        <h2 data-i18n="controls">Checks</h2>
                        <label for="monitor-search" class="muted" data-i18n="search">Search</label>
                        <input id="monitor-search" type="search" placeholder="Check name" data-i18n-placeholder="searchPlaceholder">
                      </div>
                      <div id="monitor-list" class="monitor-list"></div>
                    </aside>
                    <article id="monitor-detail" class="monitor-detail" aria-live="polite"></article>
                  </div>
                </div>
              </main>
            </body>
            </html>
            """;
    }

    private static string ReadAsset(string filename)
    {
        using var stream = typeof(HealthPulseEndpointExtensions).Assembly.GetManifestResourceStream(
            $"HealthPulse.Assets.{filename}")
            ?? throw new InvalidOperationException($"Missing embedded asset: {filename}");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private sealed record HealthPulseSnapshot(
        long CheckedAtEpochMs,
        string Status,
        IReadOnlyList<HealthPulseCheck> Checks,
        IReadOnlyList<HealthPulseProviderStatus> Providers);

    private sealed record HealthPulseCheck(string Name, string? LabelKey, string State, double Duration);

    private sealed record HealthPulseProviderStatus(
        string Name,
        string Category,
        string Configuration,
        string Connection,
        string Authentication,
        IReadOnlyList<HealthPulseSetting> Settings);

    private sealed record HealthPulseSetting(string Name, bool Present);
}
