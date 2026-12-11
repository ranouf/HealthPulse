# HealthPulse.AspNetCore

HealthPulse adds a protected health dashboard to an ASP.NET Core application. It displays checks registered with `AddHealthChecks()` and, optionally, an inventory of external providers. The dashboard shows check status, response time, recent measurements, and whether required configuration keys are present. It never returns configuration values or health check exception details.

![HealthPulse dashboard with categories](https://raw.githubusercontent.com/ranouf/HealthPulse/main/docs/images/healthpulse-categories.jpg)

The dashboard interface is in English. Health check registration names and category tags are displayed as supplied by the application.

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

## Add other health checks

Install only the packages for dependencies your application uses. For example:

```bash
dotnet add package AspNetCore.HealthChecks.NpgSql
dotnet add package AspNetCore.HealthChecks.Redis
dotnet add package AspNetCore.HealthChecks.Uris
```

```csharp
using Microsoft.Extensions.Diagnostics.HealthChecks;

builder.Services.AddHealthPulseUI(ui =>
{
    ui.AddCategory("Database", checks => checks
        .AddNpgSql(builder.Configuration.GetConnectionString("Postgres")!)
        .AddRedis(builder.Configuration.GetConnectionString("Redis")!));
    ui.AddCategory("Upstream APIs", checks => checks
        .AddUrlGroup(new Uri(builder.Configuration["Dependencies:UpstreamApiUrl"]!)));
    ui.AddCheck("Shared dependency", () => HealthCheckResult.Healthy(),
        tags: ["Database", "Upstream APIs"]);
    ui.AddCheck("Application", () => HealthCheckResult.Healthy());
});
```

Add these registrations to the same application setup as the complete SQL Server example above. Provide the PostgreSQL and Redis connection strings and the upstream API URL through configuration. **Shared dependency** appears in two categories; **Application** appears at the bottom without a category heading. Standard `AddHealthChecks()` registrations with tags are grouped the same way. The [health check package guide](https://github.com/ranouf/HealthPulse/blob/main/docs/HEALTH_CHECK_PACKAGES.md) lists the Xabaril check catalog and its default registration names.

## Learn more

- [Usage guide](https://github.com/ranouf/HealthPulse/blob/main/docs/USAGE.md): setup, categories, optional provider states, authorization, JSON, and local demo.
- [Health check packages](https://github.com/ranouf/HealthPulse/blob/main/docs/HEALTH_CHECK_PACKAGES.md): widely used integrations and registration examples.
- [Changelog](https://github.com/ranouf/HealthPulse/blob/main/CHANGELOG.md) and [contributing guide](https://github.com/ranouf/HealthPulse/blob/main/CONTRIBUTING.md).

HealthPulse is licensed under [MIT](https://github.com/ranouf/HealthPulse/blob/main/LICENSE).
