# HealthPulse.AspNetCore

HealthPulse adds a health dashboard to an ASP.NET Core application. It displays checks registered with `AddHealthChecks()` and, optionally, an inventory of external providers. The dashboard shows check status, response time, recent measurements, and whether required configuration keys are present. It also shows health check descriptions, exception details, and data returned by the checks. Check diagnostics may contain sensitive information; configure access in the host application when needed. Configuration values are not included in the provider inventory.

![HealthPulse dashboard showing real SQL Server, Cosmos DB, Azure Blob Storage, and HTTP checks](https://raw.githubusercontent.com/ranouf/HealthPulse/main/docs/images/healthpulse-real-checks.jpg)

This screenshot comes from the [runnable sample](https://github.com/ranouf/HealthPulse/blob/main/samples/HealthPulse.Demo/Program.cs). It uses real health check packages for SQL Server, Cosmos DB, Blob Storage, and HTTP services. Missing mail and payment settings report **Degraded**. All statuses come from executed checks.

![Main SQL status change details with exception and Copy button](https://raw.githubusercontent.com/ranouf/HealthPulse/main/docs/images/healthpulse-status-change-sql-final.jpg)

The status-change screenshot shows a real **Main SQL** transition from Healthy to Failed. The right-side overlay shows the previous state, time, and response duration, followed by the exception. **Copy** copies the exception type, message, stack trace, and inner exceptions. To inspect a check that is already failing without a recorded transition, select the check and use **View diagnostics**. The [usage guide](https://github.com/ranouf/HealthPulse/blob/main/docs/USAGE.md#browser-behavior) also shows the graph tooltip.

The dashboard includes English text and shows a language dropdown when you add another language. You can add languages or override English strings with JSON files. Check names and categories use their registered text unless you provide translations for them.

The response-time graph appears after at least two measurements. Its points show each sample's status, and hovering or focusing a point displays its time and duration. A loading panel is shown while the first health check request runs.

## Install

HealthPulse includes assemblies for **.NET 8** and **.NET 10**. NuGet selects the .NET 8 assembly for .NET 8 and 9 applications, and the .NET 10 assembly for .NET 10 and 11 applications. Install it from NuGet.org:

```bash
dotnet add package HealthPulse.AspNetCore
dotnet add package AspNetCore.HealthChecks.SqlServer
```

## Add the dashboard

```csharp
using HealthPulse;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthPulseUI(ui =>
{
    ui.AddCategory("Database", checks => checks.AddSqlServer(
        connectionString: builder.Configuration.GetConnectionString("Database")!,
        name: "Main SQL"));
});

var app = builder.Build();
app.MapHealthPulseUI();
app.Run();
```

Supply `ConnectionStrings:Database` through your application's secure configuration. The SQL Server package runs the actual check. HealthPulse displays it under **Database** using the registration name **Main SQL**. The category replaces any tags supplied to `AddSqlServer`, including tags used by other health check endpoints.

Open `/health-ui/` in a browser; `/health-ui/status` returns JSON. HealthPulse does not require authentication or authorization by default. To restrict access, configure authentication in your application and apply its policy to the returned route group:

```csharp
app.MapHealthPulseUI().RequireAuthorization();
```

This protects the page, JSON, and assets together. Your application can use Basic authentication or any other ASP.NET Core authentication scheme. An application-wide fallback authorization policy still applies to these routes. Check diagnostics may contain sensitive details, so choose access rules appropriate for your deployment.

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

The Cosmos SDK also requires an explicit `Newtonsoft.Json` reference. The [full sample](https://github.com/ranouf/HealthPulse/blob/main/samples/HealthPulse.Demo/Program.cs) shows the required client registrations. **Main SQL** overrides the SQL package name; **azure_cosmosdb** uses the Cosmos package default. `AddCategory` replaces tags on its checks. **Shared API** keeps its two standard tags and appears in Database and Storage, but counts once. A divider separates **uri-group** and **Application**, which have no category heading, from the grouped checks. See the [usage guide](https://github.com/ranouf/HealthPulse/blob/main/docs/USAGE.md) for the setup and the [health check package guide](https://github.com/ranouf/HealthPulse/blob/main/docs/HEALTH_CHECK_PACKAGES.md) for more integrations.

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

For example, `healthpulse.fr.json` can contain `{"title":"État des contrôles","categories.Database":"Bases de données","checks.Main SQL":"SQL principal"}`. Each file is a flat JSON object of string keys and values. Later files for the same language overwrite earlier keys. Missing `fr-CA` keys fall back to `fr`, then English; English files override the built-in text. Files are read relative to the application's content root. See [translations and UI files](https://github.com/ranouf/HealthPulse/blob/main/docs/USAGE.md#translations-and-ui-files) for the full behavior and the [built-in HTML template](https://github.com/ranouf/HealthPulse/blob/main/src/HealthPulse/Assets/healthpulse.html) to copy before changing the page layout.

## Learn more

- [Usage guide](https://github.com/ranouf/HealthPulse/blob/main/docs/USAGE.md): setup, categories, optional provider states, authorization, JSON, and local demo.
- [Health check packages](https://github.com/ranouf/HealthPulse/blob/main/docs/HEALTH_CHECK_PACKAGES.md): widely used integrations and registration examples.
- [Changelog](https://github.com/ranouf/HealthPulse/blob/main/CHANGELOG.md) and [contributing guide](https://github.com/ranouf/HealthPulse/blob/main/CONTRIBUTING.md).

HealthPulse is licensed under [MIT](https://github.com/ranouf/HealthPulse/blob/main/LICENSE).
