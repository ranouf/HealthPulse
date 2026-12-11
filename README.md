# HealthPulse.AspNetCore

HealthPulse adds a protected health dashboard to an ASP.NET Core application. It displays checks registered with `AddHealthChecks()` and, optionally, an inventory of external providers. The dashboard shows check status, response time, recent measurements, and whether required configuration keys are present. It also shows health check descriptions, exception details, and data returned by the checks. Restrict dashboard access to trusted users: check diagnostics may contain sensitive information. Configuration values are not included in the provider inventory.

![HealthPulse dashboard showing real SQL Server, Cosmos DB, Azure Blob Storage, and HTTP checks](https://raw.githubusercontent.com/ranouf/HealthPulse/main/docs/images/healthpulse-real-checks.jpg)

This screenshot comes from the [runnable sample](samples/HealthPulse.Demo/Program.cs). It uses real health check packages. SQL Server, Cosmos DB, and Blob Storage report **Unhealthy** because their local demo endpoints are unavailable; the local HTTP check has recovered from a simulated failure. Missing mail and payment settings report **Degraded**. All statuses come from executed checks.

![HealthPulse status change details after selecting a failed HTTP check](https://raw.githubusercontent.com/ranouf/HealthPulse/main/docs/images/healthpulse-status-change-details.jpg)

The two screenshots show the same browser-local sequence. Select a status change to open a right-side overlay with its previous state, time, and response duration. The [usage guide](docs/USAGE.md#browser-behavior) also shows the graph tooltip.

The dashboard includes English text and a language dropdown. You can add languages or override English strings with JSON files. Check names and categories use their registered text unless you provide translations for them.

The response-time graph appears after at least two measurements. Its points show each sample's status, and hovering or focusing a point displays its time and duration. A loading panel is shown while the first health check request runs.

## Install

HealthPulse targets **.NET 10**. Once the package is published on NuGet.org:

```bash
dotnet add package HealthPulse.AspNetCore
dotnet add package AspNetCore.HealthChecks.SqlServer
```

Until the first release is published, add a project reference to `src/HealthPulse/HealthPulse.csproj` from a checkout of this repository.

## Add the dashboard

```csharp
using HealthPulse;

var builder = WebApplication.CreateBuilder(args);

// Keep or configure the authentication scheme used by your application.
builder.Services.AddAuthentication("Cookies").AddCookie("Cookies");
builder.Services.AddAuthorization();

builder.Services.AddHealthPulseUI(ui =>
{
    ui.AddCategory("Database", checks => checks.AddSqlServer(
        connectionString: builder.Configuration.GetConnectionString("Database")!,
        name: "Main SQL"));
});

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthPulseUI();
app.Run();
```

Supply `ConnectionStrings:Database` through your application's secure configuration. The SQL Server package runs the actual check. HealthPulse displays it under **Database** using the registration name **Main SQL**. The category replaces any tags supplied to `AddSqlServer`, including tags used by other health check endpoints.

Your application must provide a sign-in flow for its authentication scheme. Users authorized by its default ASP.NET Core authorization policy can open `/health-ui/`; `/health-ui/status` returns JSON. The page and its assets also require authorization.

## See the category rules with real checks

The screenshot above uses these packages in the sample application:

```bash
dotnet add package AspNetCore.HealthChecks.SqlServer
dotnet add package AspNetCore.HealthChecks.CosmosDb
dotnet add package AspNetCore.HealthChecks.Azure.Storage.Blobs
dotnet add package AspNetCore.HealthChecks.Uris
dotnet add package Newtonsoft.Json
```

```csharp
using Microsoft.Extensions.Diagnostics.HealthChecks;

// Registered outside HealthPulse: standard tags become UI categories.
builder.Services.AddHealthChecks()
    .AddUrlGroup(sharedApiUrl, name: "Shared API", tags: ["Database", "Storage"])
    .AddUrlGroup(pingUrl); // Default name: uri-group. No tags: no category.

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
});
```

The Cosmos SDK also requires an explicit `Newtonsoft.Json` reference. The [full sample](samples/HealthPulse.Demo/Program.cs) defines `sharedApiUrl`, `pingUrl`, `sql`, `CheckSetting`, and the Cosmos and Blob clients. Its local Shared API endpoint returns Healthy, Unhealthy, then Healthy on successive checks so the status history can be explored. **Main SQL** overrides the SQL package name; **azure_cosmosdb** uses the Cosmos package default. `AddCategory` replaces tags on its checks. **Shared API** keeps its two standard tags and appears in Database and Storage, but counts once. A divider separates **uri-group** and **Application**, which have no category heading, from the grouped checks. See the [usage guide](docs/USAGE.md) for the setup and the [health check package guide](docs/HEALTH_CHECK_PACKAGES.md) for more integrations.

## Translate or customize the dashboard

The second `AddHealthPulseUI` callback configures browser language detection, translation files, and optional UI files:

```csharp
builder.Services.AddHealthPulseUI(ui =>
{
    ui.AddCategory("Database", checks => checks
        .AddSqlServer(sql, name: "Main SQL"));
}, options =>
{
    options.DetectBrowserLanguage = true;
    options.AddTranslationsFromFile("en", "healthpulse.en.json");
    options.AddTranslationsFromFile("fr", "healthpulse.fr.json");
    options.AddTranslationsFromFile("fr-CA", "healthpulse.fr-ca.json");

    options.UseCssFile("healthpulse.css"); // Replaces the built-in stylesheet.
    options.UseHtmlFile("healthpulse.html"); // Replaces the built-in page.
});
```

For example, `healthpulse.fr.json` can contain `{"title":"État des contrôles","categories.Database":"Bases de données","checks.Main SQL":"SQL principal"}`. Each file is a flat JSON object of string keys and values. Later files for the same language overwrite earlier keys. Missing `fr-CA` keys fall back to `fr`, then English; English files override the built-in text. Files are read relative to the application's content root. See [translations and UI files](docs/USAGE.md#translations-and-ui-files) for the full behavior and the [built-in HTML template](src/HealthPulse/Assets/healthpulse.html) to copy before changing the page layout.

## Learn more

- [Usage guide](https://github.com/ranouf/HealthPulse/blob/main/docs/USAGE.md): setup, categories, optional provider states, authorization, JSON, and local demo.
- [Health check packages](https://github.com/ranouf/HealthPulse/blob/main/docs/HEALTH_CHECK_PACKAGES.md): widely used integrations and registration examples.
- [Changelog](https://github.com/ranouf/HealthPulse/blob/main/CHANGELOG.md) and [contributing guide](https://github.com/ranouf/HealthPulse/blob/main/CONTRIBUTING.md).

HealthPulse is licensed under [MIT](https://github.com/ranouf/HealthPulse/blob/main/LICENSE).
