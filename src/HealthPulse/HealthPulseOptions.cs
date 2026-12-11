namespace HealthPulse;

/// <summary>Options for the protected health dashboard.</summary>
public sealed class HealthPulseOptions
{
    /// <summary>Page title. The default title is localized by the browser.</summary>
    public string Title { get; set; } = "Health check status";

    /// <summary>External providers shown in the dashboard inventory.</summary>
    public IList<HealthPulseProvider> Providers { get; } = new List<HealthPulseProvider>();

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
