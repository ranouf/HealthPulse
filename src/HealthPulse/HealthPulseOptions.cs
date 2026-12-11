namespace HealthPulse;

public sealed class HealthPulseOptions
{
    public string Title { get; set; } = "Statut des contrôles";

    public IList<HealthPulseProvider> Providers { get; } = new List<HealthPulseProvider>();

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

public sealed record HealthPulseProvider(
    string Name,
    string Category,
    string? HealthCheckName,
    bool VerifiesAuthentication,
    IReadOnlyList<string> ConfigurationKeys);
