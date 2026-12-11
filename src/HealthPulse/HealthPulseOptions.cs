using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace HealthPulse;

/// <summary>Options for the protected health dashboard.</summary>
public sealed class HealthPulseOptions
{
    private IHealthChecksBuilder? _checks;

    internal void Bind(IHealthChecksBuilder checks) => _checks = checks;

    /// <summary>Page title. The default is displayed in English.</summary>
    public string Title { get; set; } = "Health check status";

    /// <summary>External providers shown in the dashboard inventory.</summary>
    public IList<HealthPulseProvider> Providers { get; } = new List<HealthPulseProvider>();

    internal IList<string> CategoryOrder { get; } = new List<string>();

    /// <summary>Registers checks under a category, replacing their existing tags.</summary>
    /// <param name="name">Category heading displayed in the dashboard.</param>
    /// <param name="configure">Registers checks with standard IHealthChecksBuilder extensions.</param>
    /// <returns>The current options instance.</returns>
    public HealthPulseOptions AddCategory(string name, Action<IHealthChecksBuilder> configure)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(configure);
        name = name.Trim();
        if (!CategoryOrder.Contains(name, StringComparer.OrdinalIgnoreCase))
        {
            CategoryOrder.Add(name);
        }
        configure(new CategoryHealthChecksBuilder(GetChecks(), name));
        return this;
    }

    /// <summary>Registers an uncategorized check, or uses its tags as dashboard categories.</summary>
    /// <param name="name">Unique health check registration name.</param>
    /// <param name="check">Function that runs the health check.</param>
    /// <param name="tags">Optional categories; a check appears in every named category.</param>
    /// <returns>The current options instance.</returns>
    public HealthPulseOptions AddCheck(string name, Func<HealthCheckResult> check, IEnumerable<string>? tags = null)
    {
        GetChecks().AddCheck(name, check, tags: tags ?? []);
        return this;
    }

    private IHealthChecksBuilder GetChecks() => _checks ??
        throw new InvalidOperationException("Health checks can only be registered inside AddHealthPulseUI.");

    private sealed class CategoryHealthChecksBuilder(IHealthChecksBuilder inner, string category)
        : IHealthChecksBuilder
    {
        public IServiceCollection Services => inner.Services;

        public IHealthChecksBuilder Add(HealthCheckRegistration registration)
        {
            registration.Tags.Clear();
            registration.Tags.Add(category);
            inner.Add(registration);
            return this;
        }
    }

    /// <summary>Adds an external provider to the dashboard inventory.</summary>
    /// <param name="name">Provider name displayed to users.</param>
    /// <param name="category">Provider category supplied by the host application.</param>
    /// <param name="healthCheckName">Exact name of an existing registered health check, if any.</param>
    /// <param name="verifiesAuthentication">Whether a healthy check proves provider authentication.</param>
    /// <param name="configurationKeys">Configuration keys whose presence is required.</param>
    /// <returns>The current options instance for fluent configuration.</returns>
    public HealthPulseOptions AddProvider(
        string name,
        string category,
        string? healthCheckName = null,
        bool verifiesAuthentication = false,
        params string[] configurationKeys)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(category);
        Providers.Add(new HealthPulseProvider(
            name,
            category,
            healthCheckName,
            verifiesAuthentication,
            configurationKeys));
        return this;
    }
}

/// <summary>Definition of an external provider shown in the inventory.</summary>
/// <param name="Name">Provider name displayed to users.</param>
/// <param name="Category">Provider category supplied by the host application.</param>
/// <param name="HealthCheckName">Exact name of an existing registered health check, if any.</param>
/// <param name="VerifiesAuthentication">Whether a healthy check proves provider authentication.</param>
/// <param name="ConfigurationKeys">Configuration keys whose presence is required.</param>
public sealed record HealthPulseProvider(
    string Name,
    string Category,
    string? HealthCheckName,
    bool VerifiesAuthentication,
    IReadOnlyList<string> ConfigurationKeys);
