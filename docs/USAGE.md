# Use HealthPulse in an ASP.NET Core app

HealthPulse displays health checks already registered in your application and can show an optional inventory of external providers. It is a dashboard for developers and operators who are authorized to inspect application health.

![Dashboard in English](images/healthpulse-en.png)

## Requirements

- An ASP.NET Core application targeting .NET 10.
- An application authentication scheme and a default authorization policy that grants the intended users access.
- One or more useful health checks registered with `AddHealthChecks()`. You can write your own or install a [provider-specific health check package](HEALTH_CHECK_PACKAGES.md).

Once HealthPulse is released on NuGet.org, install it in your application:

```bash
dotnet add package HealthPulse.AspNetCore
dotnet add package AspNetCore.HealthChecks.SqlServer
```

To try a checkout before publication, add a project reference instead. Adjust the paths to your solution:

```bash
dotnet add path/to/MyApplication.csproj reference src/HealthPulse/HealthPulse.csproj
```

## Configure your application

This example uses the SQL Server health check package. Register the check with its default name so HealthPulse can show a localized label. Then map the UI routes after authentication and authorization middleware:

```csharp
using HealthPulse;

var builder = WebApplication.CreateBuilder(args);

// Use the authentication scheme and sign-in flow already chosen by your app.
builder.Services.AddAuthentication("Cookies").AddCookie("Cookies");
builder.Services.AddAuthorization();

builder.Services.AddHealthChecks()
    .AddSqlServer(
        connectionString: builder.Configuration.GetConnectionString("Database")!);

builder.Services.AddHealthPulseUI();

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthPulseUI();
app.Run();
```

The SQL Server package performs the real connectivity check. The application must provide `ConnectionStrings:Database` through its usual configuration system. Never put a real connection string in source control. See the [package guide](HEALTH_CHECK_PACKAGES.md) for PostgreSQL, Redis, HTTP, and other integrations. You can also register your own `IHealthCheck` implementation.

Open `/health-ui/` after signing in. The **JSON inventory** link below the title opens `/health-ui/status`.

## How checks and providers work

Every check registered through `AddHealthChecks()` appears automatically in the check list, whether registered before or after `AddHealthPulseUI()`. On each refresh, HealthPulse calls `HealthCheckService` to run **all** registered checks, then displays each check's `Healthy`, `Degraded`, or `Unhealthy` result and duration. Known default registration names have localized labels in English, French, and Japanese. Custom names remain unchanged. HealthPulse does not add a probe for your database, queue, or other dependency by itself.

`AddProvider(...)` is optional. It adds a named dependency to the external provider list and can associate it with one of those checks:

| Argument | Meaning |
| --- | --- |
| `name` | Provider name displayed in the dashboard. The host application supplies this text; it is not translated. |
| `category` | Category supplied by the host application, such as `infrastructure` or `messaging`. |
| `healthCheckName` | Exact name registered for the check. Omit it when no connection check exists. |
| `verifiesAuthentication` | Set to `true` only when a healthy check actually proves provider authentication. |
| `configurationKeys` | Names of required `IConfiguration` keys. HealthPulse reports presence only, never their values. |

For example, you can show SQL Server configuration presence alongside the automatically discovered check:

```csharp
builder.Services.AddHealthPulseUI(options => options
    .AddProvider("SQL Server", "infrastructure", "sqlserver",
        configurationKeys: ["ConnectionStrings:Database"]));
```

Or show SMTP configuration without claiming that a connection has been tested:

```csharp
builder.Services.AddHealthPulseUI(options => options
    .AddProvider(
        name: "SMTP",
        category: "messaging",
        configurationKeys: ["Mail:Host", "Mail:User"]));
```

A provider is marked **connected** only when it has at least one present configuration key and its associated check is `Healthy`. `Unhealthy` indicates an unavailable connection; `Degraded` remains unverified. When no configuration keys are supplied, configuration needs review and the provider is not marked connected. The names of configuration keys are visible to authorized dashboard users, so use names that can be disclosed to that audience.

## Routes, authorization, and JSON

`MapHealthPulseUI()` maps these routes under `/health-ui` by default:

| Route | Purpose |
| --- | --- |
| `/health-ui/` | HTML dashboard. |
| `/health-ui/status` | JSON snapshot used by the dashboard and available from its JSON link. |
| `/health-ui/app.js`, `/health-ui/i18n.js`, `/health-ui/app.css` | Embedded UI assets. |

The entire route group calls `RequireAuthorization()` and uses the application's **default** authorization policy. Configure `AddAuthentication`, `AddAuthorization`, `UseAuthentication`, and `UseAuthorization` in the host application. Restrict network access as appropriate for operational data.

The JSON object contains `checkedAtEpochMs`, an overall `status`, a `checks` array, and a `providers` array. A check includes its original `name`, an optional `labelKey` for browser localization, `state`, and `duration` in milliseconds. Provider entries include their name, category, configuration, connection and authentication states, and configuration-key names with presence flags. HealthPulse omits configuration values, check descriptions, and exceptions. Responses set `Cache-Control: no-store`.

The dashboard is distinct from a load balancer probe. If you need a probe endpoint, map it separately with `MapHealthChecks(...)` and configure its access independently.

## Title and URL prefix

You can customize the page title and URL prefix:

```csharp
builder.Services.AddHealthPulseUI(options => options.Title = "Service health");

// After authentication and authorization middleware:
app.MapHealthPulseUI("/monitoring");
```

The page is then `/monitoring/`, with JSON at `/monitoring/status`. The default title is localized; a custom title is displayed exactly as provided by the host application.

## Browser behavior

- The UI selects the first supported language in `navigator.languages`: English (`en`), French (`fr`), or Japanese (`ja`). It falls back to English. Known default check names are localized; custom check names and provider names supplied by your application are unchanged.
- It refreshes every **30 seconds** by default. The user can choose **5–300 seconds**.
- Search filters checks and providers by name.
- The browser stores the **30 latest samples** per item and status changes for **seven days** in local storage. History is local to that browser and is not synchronized across devices.

Screenshots: [English](images/healthpulse-en.png) · [French](images/healthpulse-live.png) · [Japanese](images/healthpulse-ja.png) · [failed check](images/healthpulse-degraded.png).

## Run the sample

From this repository:

```bash
dotnet run --project samples/HealthPulse.Demo/HealthPulse.Demo.csproj --urls http://localhost:5099
```

Open `http://localhost:5099/health-ui/`. Set `HEALTHPULSE_DEMO_FAIL=1` before starting the sample to display a failed check. The sample grants local access to everyone so that it can be explored without a sign-in flow; use your application's real authentication in production.
