# HealthPulse.AspNetCore

HealthPulse adds a protected health dashboard to an ASP.NET Core application. It displays checks registered with `AddHealthChecks()` and, optionally, an inventory of external providers. The dashboard shows check status, response time, recent measurements, and whether required configuration keys are present. It never returns configuration values or health check exception details.

![HealthPulse dashboard](https://raw.githubusercontent.com/ranouf/HealthPulse/main/docs/images/healthpulse-en.png)

The interface is available in English, French, and Japanese. It selects a supported language from the browser's language preferences.

## Install

HealthPulse targets **.NET 10**. Once the package is published on NuGet.org:

```bash
dotnet add package HealthPulse.AspNetCore
```

Until the first release is published, add a project reference to `src/HealthPulse/HealthPulse.csproj` from a checkout of this repository.

## Add the dashboard

```csharp
using HealthPulse;
using Microsoft.Extensions.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

// Keep or configure the authentication scheme used by your application.
builder.Services.AddAuthentication("Cookies").AddCookie("Cookies");
builder.Services.AddAuthorization();

// Replace this illustrative check with one that actually tests your dependency.
builder.Services.AddHealthChecks()
    .AddCheck("database", () => HealthCheckResult.Healthy());

builder.Services.AddHealthPulseUI(options => options
    .AddProvider(
        name: "Database",
        category: "infrastructure",
        healthCheckName: "database",
        configurationKeys: ["ConnectionStrings:Database"]));

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthPulseUI();
app.Run();
```

Your application must provide a sign-in flow for its authentication scheme. Users authorized by its default ASP.NET Core authorization policy can open `/health-ui/`; `/health-ui/status` returns JSON. The page and its assets also require authorization. `healthCheckName` must exactly match a registered check name. HealthPulse does not install or configure a health check implementation for your dependencies.

For real SQL Server, PostgreSQL, Redis, HTTP, and messaging checks, see the [health check package list](https://github.com/ranouf/HealthPulse/blob/main/docs/HEALTH_CHECK_PACKAGES.md).

## Learn more

- [Usage guide](https://github.com/ranouf/HealthPulse/blob/main/docs/USAGE.md): setup, provider states, authorization, JSON, localization, and local demo.
- [Health check packages](https://github.com/ranouf/HealthPulse/blob/main/docs/HEALTH_CHECK_PACKAGES.md): widely used integrations and an example.
- [Changelog](https://github.com/ranouf/HealthPulse/blob/main/CHANGELOG.md) and [contributing guide](https://github.com/ranouf/HealthPulse/blob/main/CONTRIBUTING.md).

HealthPulse is licensed under [MIT](https://github.com/ranouf/HealthPulse/blob/main/LICENSE).
