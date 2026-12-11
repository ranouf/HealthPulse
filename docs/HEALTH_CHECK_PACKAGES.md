# Health check packages for ASP.NET Core

HealthPulse displays every check registered with `AddHealthChecks()`. Install the packages that match your application's dependencies, register their checks, and call `AddHealthPulseUI()`. Registration names appear in the UI, and tags determine category headings. HealthPulse does not need package-specific adapters or references to these packages.

This is the complete **check package** list published in the [Xabaril health checks catalog](https://github.com/Xabaril/AspNetCore.Diagnostics.HealthChecks#health-checks) as reviewed in December 2026. It is a snapshot of that catalog, not a claim to include every health check package by every NuGet publisher. For packages added later or published by other authors, [search NuGet.org](https://www.nuget.org/packages?q=healthcheck). Check each package's current version and framework compatibility before installation. UI, storage, publisher, and metrics packages are separate from packages that implement dependency checks.

## Complete Xabaril check catalog

Every package in this table has the `AspNetCore.HealthChecks.` prefix. The links open its NuGet.org page.

| Area | NuGet packages |
| --- | --- |
| Application | [ApplicationStatus](https://www.nuget.org/packages/AspNetCore.HealthChecks.ApplicationStatus/), [Dapr](https://www.nuget.org/packages/AspNetCore.HealthChecks.Dapr/), [Hangfire](https://www.nuget.org/packages/AspNetCore.HealthChecks.Hangfire/), [Kubernetes](https://www.nuget.org/packages/AspNetCore.HealthChecks.Kubernetes/), [OpenIdConnectServer](https://www.nuget.org/packages/AspNetCore.HealthChecks.OpenIdConnectServer/), [SignalR](https://www.nuget.org/packages/AspNetCore.HealthChecks.SignalR/), [System](https://www.nuget.org/packages/AspNetCore.HealthChecks.System/) |
| AWS | [Aws.S3](https://www.nuget.org/packages/AspNetCore.HealthChecks.Aws.S3/), [Aws.SecretsManager](https://www.nuget.org/packages/AspNetCore.HealthChecks.Aws.SecretsManager/), [Aws.Sns](https://www.nuget.org/packages/AspNetCore.HealthChecks.Aws.Sns/), [Aws.Sqs](https://www.nuget.org/packages/AspNetCore.HealthChecks.Aws.Sqs/), [Aws.SystemsManager](https://www.nuget.org/packages/AspNetCore.HealthChecks.Aws.SystemsManager/), [DynamoDB](https://www.nuget.org/packages/AspNetCore.HealthChecks.DynamoDB/) |
| Azure | [Azure.Data.Tables](https://www.nuget.org/packages/AspNetCore.HealthChecks.Azure.Data.Tables/), [Azure.IoTHub](https://www.nuget.org/packages/AspNetCore.HealthChecks.Azure.IoTHub/), [Azure.KeyVault.Secrets](https://www.nuget.org/packages/AspNetCore.HealthChecks.Azure.KeyVault.Secrets/), [Azure.Messaging.EventHubs](https://www.nuget.org/packages/AspNetCore.HealthChecks.Azure.Messaging.EventHubs/), [Azure.Storage.Blobs](https://www.nuget.org/packages/AspNetCore.HealthChecks.Azure.Storage.Blobs/), [Azure.Storage.Files.Shares](https://www.nuget.org/packages/AspNetCore.HealthChecks.Azure.Storage.Files.Shares/), [Azure.Storage.Queues](https://www.nuget.org/packages/AspNetCore.HealthChecks.Azure.Storage.Queues/), [AzureApplicationInsights](https://www.nuget.org/packages/AspNetCore.HealthChecks.AzureApplicationInsights/), [AzureDigitalTwin](https://www.nuget.org/packages/AspNetCore.HealthChecks.AzureDigitalTwin/), [AzureKeyVault](https://www.nuget.org/packages/AspNetCore.HealthChecks.AzureKeyVault/), [AzureSearch](https://www.nuget.org/packages/AspNetCore.HealthChecks.AzureSearch/), [AzureServiceBus](https://www.nuget.org/packages/AspNetCore.HealthChecks.AzureServiceBus/), [AzureStorage](https://www.nuget.org/packages/AspNetCore.HealthChecks.AzureStorage/), [CosmosDb](https://www.nuget.org/packages/AspNetCore.HealthChecks.CosmosDb/), [DocumentDb](https://www.nuget.org/packages/AspNetCore.HealthChecks.DocumentDb/) |
| Google Cloud | [Gcp.CloudFirestore](https://www.nuget.org/packages/AspNetCore.HealthChecks.Gcp.CloudFirestore/) |
| Databases and search | [ArangoDb](https://www.nuget.org/packages/AspNetCore.HealthChecks.ArangoDb/), [ClickHouse](https://www.nuget.org/packages/AspNetCore.HealthChecks.ClickHouse/), [Elasticsearch](https://www.nuget.org/packages/AspNetCore.HealthChecks.Elasticsearch/), [Gremlin](https://www.nuget.org/packages/AspNetCore.HealthChecks.Gremlin/), [InfluxDB](https://www.nuget.org/packages/AspNetCore.HealthChecks.InfluxDB/), [Milvus](https://www.nuget.org/packages/AspNetCore.HealthChecks.Milvus/), [MongoDb](https://www.nuget.org/packages/AspNetCore.HealthChecks.MongoDb/), [MySql](https://www.nuget.org/packages/AspNetCore.HealthChecks.MySql/), [Npgsql](https://www.nuget.org/packages/AspNetCore.HealthChecks.Npgsql/), [Oracle](https://www.nuget.org/packages/AspNetCore.HealthChecks.Oracle/), [Qdrant](https://www.nuget.org/packages/AspNetCore.HealthChecks.Qdrant/), [RavenDB](https://www.nuget.org/packages/AspNetCore.HealthChecks.RavenDB/), [Redis](https://www.nuget.org/packages/AspNetCore.HealthChecks.Redis/), [Solr](https://www.nuget.org/packages/AspNetCore.HealthChecks.Solr/), [SqLite](https://www.nuget.org/packages/AspNetCore.HealthChecks.SqLite/), [SqlServer](https://www.nuget.org/packages/AspNetCore.HealthChecks.SqlServer/), [SurrealDb](https://www.nuget.org/packages/AspNetCore.HealthChecks.SurrealDb/) |
| Messaging and events | [EventStore](https://www.nuget.org/packages/AspNetCore.HealthChecks.EventStore/), [EventStore.gRPC](https://www.nuget.org/packages/AspNetCore.HealthChecks.EventStore.gRPC/), [IbmMQ](https://www.nuget.org/packages/AspNetCore.HealthChecks.IbmMQ/), [Kafka](https://www.nuget.org/packages/AspNetCore.HealthChecks.Kafka/), [Nats](https://www.nuget.org/packages/AspNetCore.HealthChecks.Nats/), [RabbitMQ](https://www.nuget.org/packages/AspNetCore.HealthChecks.RabbitMQ/) |
| Network and external APIs | [Consul](https://www.nuget.org/packages/AspNetCore.HealthChecks.Consul/), [Network](https://www.nuget.org/packages/AspNetCore.HealthChecks.Network/), [SendGrid](https://www.nuget.org/packages/AspNetCore.HealthChecks.SendGrid/), [Uris](https://www.nuget.org/packages/AspNetCore.HealthChecks.Uris/) |

Other publishers also provide health checks. For example, Microsoft's [Entity Framework Core health check package](https://www.nuget.org/packages/Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore/) adds `AddDbContextCheck`, and [NetEvolve.HealthChecks](https://www.nuget.org/packages/NetEvolve.HealthChecks/) has its own integrations. Any implementation registered with ASP.NET Core's health check service is visible in HealthPulse. Use the [live NuGet.org search](https://www.nuget.org/packages?q=healthcheck) for the changing, ecosystem-wide list.

## Default registration names

HealthPulse reads registered check names from `HealthCheckService` on each refresh. These packages use the following default names when you do not pass `name:`. The same name is displayed in the English UI and remains the stable check identity in JSON.

| Package | Default check name |
| --- | --- |
| `AspNetCore.HealthChecks.SqlServer` | `sqlserver` |
| `AspNetCore.HealthChecks.Npgsql` | `npgsql` |
| `AspNetCore.HealthChecks.Redis` | `redis` |
| `AspNetCore.HealthChecks.MySql` | `mysql` |
| `AspNetCore.HealthChecks.MongoDb` | `mongodb` |
| `AspNetCore.HealthChecks.Uris` | `uri-group` |
| `AspNetCore.HealthChecks.CosmosDb` | `azure_cosmosdb` |
| `AspNetCore.HealthChecks.Azure.Storage.Blobs` | `azure_blob_storage` |

Other checks also appear automatically, using their registered names. If you set a custom name, HealthPulse displays that name exactly as registered. A registration name does not identify a package with certainty; different packages and custom checks can choose any unique name.

## Register common checks

Install the packages you use:

```bash
dotnet add package AspNetCore.HealthChecks.SqlServer
dotnet add package AspNetCore.HealthChecks.Npgsql
dotnet add package AspNetCore.HealthChecks.Redis
dotnet add package AspNetCore.HealthChecks.Uris
```

Register their checks in `Program.cs` and add the dashboard:

```csharp
using HealthPulse;

builder.Services.AddHealthPulseUI(ui =>
{
    ui.AddCategory("Database", checks => checks
        .AddSqlServer(builder.Configuration.GetConnectionString("Database")!, name: "Main SQL")
        .AddNpgSql(builder.Configuration.GetConnectionString("Postgres")!));
    ui.AddCategory("Cache", checks => checks
        .AddRedis(builder.Configuration.GetConnectionString("Redis")!));
    ui.AddCategory("Upstream APIs", checks => checks
        .AddUrlGroup(new Uri(builder.Configuration["Dependencies:UpstreamApiUrl"]!)));
});
```

The first check displays **Main SQL** because its `name:` overrides the package default. The others use their package defaults. `AddCategory` replaces the tags on registrations in each block. Supply connection strings and the URL through your application's configuration. The health check packages perform the probes; HealthPulse displays their results. For authentication, route mapping, and optional configuration presence inventory, see the [usage guide](USAGE.md).
