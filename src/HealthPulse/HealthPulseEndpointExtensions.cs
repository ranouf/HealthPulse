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
    private static readonly Lazy<string> DashboardScript = new(() => ReadAsset("healthpulse.js"));
    private static readonly Lazy<string> TranslationScript = new(() => ReadAsset("healthpulse-i18n.js"));
    private static readonly Lazy<string> DashboardStyle = new(() => ReadAsset("healthpulse.css"));
    private static readonly Lazy<string> DashboardHtml = new(() => ReadAsset("healthpulse.html"));

    /// <summary>Registers the services and options needed by the dashboard.</summary>
    /// <param name="services">Application service collection.</param>
    /// <param name="configure">Optional dashboard and health check configuration.</param>
    /// <param name="configureUi">Optional languages, translations, and UI asset files.</param>
    /// <returns>The application service collection.</returns>
    public static IServiceCollection AddHealthPulseUI(
        this IServiceCollection services,
        Action<HealthPulseOptions>? configure = null,
        Action<HealthPulseUiOptions>? configureUi = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        var options = new HealthPulseOptions();
        options.Bind(services.AddHealthChecks());
        configure?.Invoke(options);
        services.AddSingleton<IOptions<HealthPulseOptions>>(Options.Create(options));
        var uiOptions = new HealthPulseUiOptions();
        configureUi?.Invoke(uiOptions);
        services.AddSingleton<IOptions<HealthPulseUiOptions>>(Options.Create(uiOptions));
        services.AddSingleton<HealthPulseUiAssets>();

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

        group.MapGet("/", (IOptions<HealthPulseOptions> options, HealthPulseUiAssets assets) =>
            Results.Content(RenderHtml(options.Value.Title, assets.HtmlTemplate), "text/html; charset=utf-8"));
        group.MapGet("/app.js", () => Results.Content(DashboardScript.Value, "application/javascript; charset=utf-8"));
        group.MapGet("/i18n.js", (HealthPulseUiAssets assets) =>
            Results.Content($"window.HealthPulseTranslationConfig = {assets.TranslationConfigurationJson};\n{TranslationScript.Value}",
                "application/javascript; charset=utf-8"));
        group.MapGet("/app.css", (HealthPulseUiAssets assets) =>
            Results.Content(assets.CssReplacement ?? DashboardStyle.Value,
                "text/css; charset=utf-8"));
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
            entry.Value.Tags.Where(tag => !string.IsNullOrWhiteSpace(tag)).Select(tag => tag.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            entry.Value.Status switch
            {
                HealthStatus.Healthy => "healthy",
                HealthStatus.Degraded => "degraded",
                _ => "unhealthy"
            },
            Math.Round(entry.Value.Duration.TotalMilliseconds),
            entry.Value.Description,
            entry.Value.Exception is { } exception ? ToExceptionDetails(exception) : null,
            entry.Value.Data.ToDictionary(item => item.Key, item => item.Value?.ToString())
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
            report.Status.ToString(), entries, options.CategoryOrder.ToArray(), providers);
    }

    private static bool IsConfigured(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        !value.StartsWith("Your", StringComparison.OrdinalIgnoreCase) &&
        !value.StartsWith("CHANGE_ME", StringComparison.OrdinalIgnoreCase);

    private static string RenderHtml(string title, string? template)
    {
        var safeTitle = WebUtility.HtmlEncode(title);
        var defaultTitle = title == "Health check status" ? "true" : "false";
        return (template ?? DashboardHtml.Value)
            .Replace("{{DEFAULT_TITLE}}", defaultTitle, StringComparison.Ordinal)
            .Replace("{{TITLE}}", safeTitle, StringComparison.Ordinal);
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
        IReadOnlyList<string> Categories,
        IReadOnlyList<HealthPulseProviderStatus> Providers);

    private static HealthPulseException ToExceptionDetails(Exception exception) =>
        new(exception.GetType().FullName ?? exception.GetType().Name,
            exception.Message, exception.StackTrace,
            exception.InnerException is { } inner ? ToExceptionDetails(inner) : null);

    private sealed record HealthPulseCheck(string Name, IReadOnlyList<string> Categories, string State,
        double Duration, string? Description, HealthPulseException? Exception,
        IReadOnlyDictionary<string, string?> Data);

    private sealed record HealthPulseException(string Type, string Message, string? StackTrace,
        HealthPulseException? InnerException);

    private sealed record HealthPulseProviderStatus(
        string Name,
        string Category,
        string Configuration,
        string Connection,
        string Authentication,
        IReadOnlyList<HealthPulseSetting> Settings);

    private sealed record HealthPulseSetting(string Name, bool Present);
}
