# HealthPulse.AspNetCore

Tableau de bord de santé protégé pour ASP.NET Core, adapté de l’[interface DEV d’Emprez](https://emprez-api-dev.azurewebsites.net/api-healthchecks/). Le package présente les contrôles déjà enregistrés avec `AddHealthChecks()` et un inventaire déclaratif des services externes. Il n’affiche jamais les valeurs de configuration ou les exceptions des contrôles.

![Capture de la page de démonstration HealthPulse](docs/images/healthpulse-live.png)

Captures supplémentaires : [anglais](docs/images/healthpulse-en.png) · [japonais](docs/images/healthpulse-ja.png).

## Installation

```bash
dotnet add package HealthPulse.AspNetCore
```

## Utilisation

```csharp
using HealthPulse;
using Microsoft.Extensions.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAuthentication("Cookies").AddCookie("Cookies");
builder.Services.AddAuthorization();
builder.Services.AddHealthChecks()
    .AddCheck("database", () => HealthCheckResult.Healthy());

builder.Services.AddHealthPulseUI(options => options
    .AddProvider("Base de données", "infrastructure", "database",
        verifiesAuthentication: false, configurationKeys: ["ConnectionStrings:Database"]));

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthPulseUI("/health-ui");
app.Run();
```

La page est à `/health-ui/` et le JSON à `/health-ui/status`. Les deux routes exigent un utilisateur autorisé par la politique ASP.NET Core par défaut. Configurer cette politique et restreindre l’accès réseau suivant l’application. Un contrôle de santé utilisable par un équilibreur de charge peut être exposé séparément avec `MapHealthChecks`.

Le tableau de bord choisit automatiquement le français, l’anglais ou le japonais selon la langue préférée du navigateur (`navigator.languages`; `ja` est le code standard du japonais). Si aucune de ces langues n’est annoncée, il utilise l’anglais. Les noms des contrôles et des fournisseurs, définis par l’application hôte, restent tels qu’enregistrés. Le lien JSON se trouve sous le titre; la phrase explicative en bas de page a été retirée. Les contrôles sont actualisés toutes les 30 secondes par défaut; l’utilisateur peut choisir de 5 à 300 secondes. Les dernières mesures et les changements d’état sont enregistrés seulement dans le navigateur.

Le nom `healthCheckName` doit correspondre au nom enregistré avec `AddCheck`. Si aucun contrôle n’est associé, la connexion reste `Not verified`. La propriété `verifiesAuthentication` doit être définie à `true` uniquement si le contrôle prouve effectivement l’authentification auprès du fournisseur.

## Développement et publication

```bash
dotnet restore HealthPulse.slnx
dotnet format HealthPulse.slnx --verify-no-changes --no-restore
dotnet build HealthPulse.slnx --configuration Release --no-restore -warnaserror
dotnet test tests/HealthPulse.Tests/HealthPulse.Tests.csproj --configuration Release --no-build --no-restore
node --test tests/i18n.test.mjs
dotnet pack src/HealthPulse/HealthPulse.csproj --configuration Release --no-build --no-restore --output artifacts
```

Le workflow de validation exécute ces étapes sur chaque PR. Pour publier, configurer sur NuGet.org une politique Trusted Publishing pour le propriétaire `ranouf`, le dépôt `HealthPulse`, le workflow `publish-nuget.yml` et le package `HealthPulse.AspNetCore`, puis pousser un tag correspondant à la version de `src/HealthPulse/HealthPulse.csproj`, par exemple `v0.1.0`. GitHub Actions obtient une clé NuGet.org temporaire avec OIDC; aucun secret NuGet permanent n’est nécessaire. Le workflow publie le package et les symboles sur NuGet.org et GitHub Packages (`ranouf`). Voir [le plan détaillé](docs/PLAN.md).
