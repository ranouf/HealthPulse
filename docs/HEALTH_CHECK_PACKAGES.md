# Health check packages that work with HealthPulse

HealthPulse displays checks registered with ASP.NET Core's `AddHealthChecks()`. It does not depend on a specific health check provider. Install the packages that test the services your application actually uses, register their checks with stable names, and optionally associate those names with HealthPulse providers.

The following widely used integrations are selected from the high-download `AspNetCore.HealthChecks.*` packages on NuGet.org. This is a starting list, not a fixed ranking; download counts and package versions change. Check each package's NuGet page for its latest version and target-framework compatibility before installing it.

| Dependency to test | NuGet package | Typical use |
| --- | --- | --- |
| SQL Server | [AspNetCore.HealthChecks.SqlServer](https://www.nuget.org/packages/AspNetCore.HealthChecks.SqlServer/) | Run a database connection/query check. |
| HTTP endpoints | [AspNetCore.HealthChecks.Uris](https://www.nuget.org/packages/AspNetCore.HealthChecks.Uris/) | Check an upstream HTTP or HTTPS endpoint. |
| Redis | [AspNetCore.HealthChecks.Redis](https://www.nuget.org/packages/AspNetCore.HealthChecks.Redis/) | Verify a Redis dependency. |
| PostgreSQL | [AspNetCore.HealthChecks.NpgSql](https://www.nuget.org/packages/AspNetCore.HealthChecks.NpgSql/) | Verify a PostgreSQL database. |
| MongoDB | [AspNetCore.HealthChecks.MongoDb](https://www.nuget.org/packages/AspNetCore.HealthChecks.MongoDb/) | Verify a MongoDB deployment. |
| MySQL | [AspNetCore.HealthChecks.MySql](https://www.nuget.org/packages/AspNetCore.HealthChecks.MySql/) | Verify a MySQL database. |
| RabbitMQ | [AspNetCore.HealthChecks.Rabbitmq](https://www.nuget.org/packages/AspNetCore.HealthChecks.Rabbitmq/) | Verify a message broker. |
| Azure Service Bus | [AspNetCore.HealthChecks.AzureServiceBus](https://www.nuget.org/packages/AspNetCore.HealthChecks.AzureServiceBus/) | Verify queues or topics used by the application. |
| Host resources | [AspNetCore.HealthChecks.System](https://www.nuget.org/packages/AspNetCore.HealthChecks.System/) | Check host resources such as disk space or memory. |

The [AspNetCore.Diagnostics.HealthChecks source and documentation](https://github.com/Xabaril/AspNetCore.Diagnostics.HealthChecks) explain each integration's registration options. The [ASP.NET Core health checks documentation](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/health-checks) covers custom checks and probe endpoints. HealthPulse supplies the dashboard, so you only need provider packages for the dependencies you want to test.

## Example: SQL Server

Install the SQL Server health check package alongside HealthPulse:

```bash
dotnet add package AspNetCore.HealthChecks.SqlServer
```

Then register its check and give it the same name in the HealthPulse provider definition:

```csharp
using HealthPulse;

var builder = WebApplication.CreateBuilder(args);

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
```

Add the authentication and `app.MapHealthPulseUI()` setup from the [usage guide](USAGE.md). Supply the connection string through a secure configuration provider. The check itself determines whether the connection succeeds; the mere presence of `ConnectionStrings:Database` does not prove connectivity.

You can use another package or your own `IHealthCheck` implementation in exactly the same way. The check name you register is the name HealthPulse uses to link it to a provider.

## Examples: PostgreSQL, Redis, and HTTP

Install the packages for the dependencies your application uses:

```bash
dotnet add package AspNetCore.HealthChecks.NpgSql
dotnet add package AspNetCore.HealthChecks.Redis
dotnet add package AspNetCore.HealthChecks.Uris
```

Register each check with a stable name, then use that same name in its optional HealthPulse provider. These lines belong in your `Program.cs` before `builder.Build()`:

```csharp
builder.Services.AddHealthChecks()
    .AddNpgSql(
        connectionString: builder.Configuration.GetConnectionString("Postgres")!,
        name: "postgres")
    .AddRedis(
        redisConnectionString: builder.Configuration.GetConnectionString("Redis")!,
        name: "redis")
    .AddUrlGroup(
        uri: new Uri(builder.Configuration["Dependencies:UpstreamApiUrl"]!),
        name: "upstream-api");

builder.Services.AddHealthPulseUI(options => options
    .AddProvider("PostgreSQL", "infrastructure", "postgres",
        configurationKeys: ["ConnectionStrings:Postgres"])
    .AddProvider("Redis", "infrastructure", "redis",
        configurationKeys: ["ConnectionStrings:Redis"])
    .AddProvider("Upstream API", "integration", "upstream-api",
        configurationKeys: ["Dependencies:UpstreamApiUrl"]));
```

Supply the connection strings and URL through your application's configuration provider. `AddHealthChecks()` runs the package checks; `AddHealthPulseUI()` displays their results. If you do not need the external provider inventory, omit the `AddProvider` calls: registered checks still appear in the **Checks** section.

For MongoDB, MySQL, RabbitMQ, Azure Service Bus, and host resources, use the corresponding package links in the table above for their current registration options. Each can be displayed as a check without an `AddProvider` entry.
