using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace HealthPulse;

/// <summary>Configures dashboard languages and optional UI asset files.</summary>
public sealed class HealthPulseUiOptions
{
    private readonly List<(string Language, string Path)> _files = [];
    private readonly List<string> _additionalCssFiles = [];

    /// <summary>Uses the browser's preferred supported language when enabled; otherwise uses English.</summary>
    public bool DetectBrowserLanguage { get; set; }

    internal IReadOnlyList<(string Language, string Path)> Files => _files;
    internal IReadOnlyList<string> AdditionalCssFiles => _additionalCssFiles;

    /// <summary>Optional HTML template file replacing the built-in page.</summary>
    public string? HtmlFile { get; private set; }

    /// <summary>Optional CSS file replacing the built-in stylesheet.</summary>
    public string? CssFile { get; private set; }

    /// <summary>Adds or replaces strings for a language from a flat JSON object.</summary>
    /// <param name="language">Language tag, such as en, fr, or fr-CA.</param>
    /// <param name="path">JSON file path, relative to the application's content root or absolute.</param>
    /// <returns>The current options instance.</returns>
    public HealthPulseUiOptions AddTranslationsFromFile(string language, string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(language);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var normalized = CultureInfo.GetCultureInfo(language.Trim()).Name.ToLowerInvariant();
        _files.Add((normalized, path));
        return this;
    }

    /// <summary>Replaces the built-in HTML page with a file.</summary>
    public HealthPulseUiOptions UseHtmlFile(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        HtmlFile = path;
        return this;
    }

    /// <summary>Replaces the built-in CSS with a file.</summary>
    public HealthPulseUiOptions UseCssFile(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        CssFile = path;
        return this;
    }

    /// <summary>Appends a CSS file after the built-in or replacement stylesheet.</summary>
    public HealthPulseUiOptions AddCssFile(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _additionalCssFiles.Add(path);
        return this;
    }
}

internal sealed class HealthPulseUiAssets
{
    public string TranslationConfigurationJson { get; }
    public string? HtmlTemplate { get; }
    public string? CssReplacement { get; }
    public string AdditionalCss { get; }

    public HealthPulseUiAssets(
        IOptions<HealthPulseUiOptions> options,
        IHostEnvironment environment)
    {
        var translations = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var (language, path) in options.Value.Files)
        {
            var fullPath = ResolvePath(environment, path);
            using var document = JsonDocument.Parse(File.ReadAllText(fullPath));
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException($"Translation file must contain a JSON object: {fullPath}");
            }

            if (!translations.TryGetValue(language, out var strings))
            {
                strings = new Dictionary<string, string>(StringComparer.Ordinal);
                translations.Add(language, strings);
            }

            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (string.IsNullOrWhiteSpace(property.Name) ||
                    property.Value.ValueKind != JsonValueKind.String)
                {
                    throw new InvalidDataException(
                        $"Translation keys and values must be non-empty keys and string values: {fullPath}");
                }
                strings[property.Name] = property.Value.GetString()!;
            }
        }

        TranslationConfigurationJson = JsonSerializer.Serialize(new
        {
            detectBrowserLanguage = options.Value.DetectBrowserLanguage,
            translations
        });

        HtmlTemplate = options.Value.HtmlFile is { } htmlPath
            ? File.ReadAllText(ResolvePath(environment, htmlPath)) : null;
        CssReplacement = options.Value.CssFile is { } cssPath
            ? File.ReadAllText(ResolvePath(environment, cssPath)) : null;
        AdditionalCss = string.Join("\n", options.Value.AdditionalCssFiles
            .Select(path => File.ReadAllText(ResolvePath(environment, path))));
    }

    private static string ResolvePath(IHostEnvironment environment, string path) =>
        Path.GetFullPath(Path.IsPathRooted(path)
            ? path : Path.Combine(environment.ContentRootPath, path));
}
