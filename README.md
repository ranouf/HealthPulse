# HealthPulse.AspNetCore

HealthPulse adds a protected health dashboard to an ASP.NET Core application. It displays checks registered with `AddHealthChecks()` and, optionally, an inventory of external providers. The dashboard shows check status, response time, recent measurements, and whether required configuration keys are present. It never returns configuration values or health check exception details.

![HealthPulse dashboard](https://raw.githubusercontent.com/ranouf/HealthPulse/main/docs/images/healthpulse-en.png)

The interface is available in English, French, and Japanese. It selects a supported language from the browser's language preferences.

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

builder.Services.AddHealthChecks()
    .AddSqlServer(
        connectionString: builder.Configuration.GetConnectionString("Database")!,
        name: "database");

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

Supply `ConnectionStrings:Database` through your application's secure configuration. The SQL Server package runs the actual check; `AddProvider` adds its entry to the dashboard. The `healthCheckName` value must match the name passed to `AddSqlServer`.

Your application must provide a sign-in flow for its authentication scheme. Users authorized by its default ASP.NET Core authorization policy can open `/health-ui/`; `/health-ui/status` returns JSON. The page and its assets also require authorization.

## Add other health checks

Install only the packages for dependencies your application uses. For example:

```bash
dotnet add package AspNetCore.HealthChecks.NpgSql
dotnet add package AspNetCore.HealthChecks.Redis
dotnet add package AspNetCore.HealthChecks.Uris
```

```csharp
builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("Postgres")!, name: "postgres")
    .AddRedis(builder.Configuration.GetConnectionString("Redis")!, name: "redis")
    .AddUrlGroup(new Uri(builder.Configuration["Dependencies:UpstreamApiUrl"]!),
        name: "upstream-api");

builder.Services.AddHealthPulseUI(options => options
    .AddProvider("PostgreSQL", "infrastructure", "postgres",
        configurationKeys: ["ConnectionStrings:Postgres"])
    .AddProvider("Redis", "infrastructure", "redis",
        configurationKeys: ["ConnectionStrings:Redis"])
    .AddProvider("Upstream API", "integration", "upstream-api",
        configurationKeys: ["Dependencies:UpstreamApiUrl"]));
```

Add these registrations to the same application setup as the complete SQL Server example above. Provide the PostgreSQL and Redis connection strings and the upstream API URL through configuration. The [health check package guide](https://github.com/ranouf/HealthPulse/blob/main/docs/HEALTH_CHECK_PACKAGES.md) lists more integrations and explains the relationship between NuGet checks and HealthPulse providers.

## Learn more

- [Usage guide](https://github.com/ranouf/HealthPulse/blob/main/docs/USAGE.md): setup, provider states, authorization, JSON, localization, and local demo.
- [Health check packages](https://github.com/ranouf/HealthPulse/blob/main/docs/HEALTH_CHECK_PACKAGES.md): widely used integrations and registration examples.
- [Changelog](https://github.com/ranouf/HealthPulse/blob/main/CHANGELOG.md) and [contributing guide](https://github.com/ranouf/HealthPulse/blob/main/CONTRIBUTING.md).

HealthPulse is licensed under [MIT](https://github.com/ranouf/HealthPulse/blob/main/LICENSE).
