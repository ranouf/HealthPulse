# HealthPulse : interface de santé et publication NuGet

## Objectif

Créer un package ASP.NET Core qui expose une page de santé analogue à la page serveur d’Emprez : une liste de contrôles applicatifs, un inventaire des services externes, leur état de configuration et de connexion, et un résultat JSON exploitable par l’automatisation. La page ne doit jamais montrer la valeur d’un paramètre ni un secret.

Le dépôt HealthPulse est initialement vide. La référence est la [page DEV déployée d’Emprez](https://emprez-api-dev.azurewebsites.net/api-healthchecks/) : un tableau de bord « Statut des contrôles » avec actualisation, compteurs, recherche, liste groupée, détails, temps de réponse et historique dans le navigateur. Le JavaScript, les styles et la structure de la page proviennent de `Emprez-Fullstack` sur `origin/main`, puis ont été adaptés à ASP.NET Core. Dans .NET, les contrôles viennent de `HealthCheckService`, sans recréer leur logique. Les services et les paramètres à inventorier sont déclarés par l’application consommatrice.

## Résultat attendu

### Français

![Interface en français](images/healthpulse-live.png)

### English

![Interface in English](images/healthpulse-en.png)

### 日本語

![日本語の画面](images/healthpulse-ja.png)

![Capture de la page de démonstration avec un contrôle en échec](images/healthpulse-degraded.png)

Ces images sont des captures réelles de l’application de démonstration locale, avec des données fictives. Le texte explicatif qui figurait au bas de la page a été retiré et le lien JSON a été placé sous le titre. Les noms des contrôles et fournisseurs viennent de l’application hôte et ne sont pas traduits automatiquement. Aucune image ne provient d’un environnement Emprez en production.

## API du package

- `AddHealthPulseUI(...)` enregistre la configuration de l’interface et les services nécessaires.
- `MapHealthPulseUI("/health-ui")` expose la page HTML et `/health-ui/status` en JSON.
- Les contrôles déjà enregistrés avec `AddHealthChecks()` sont exécutés par `HealthCheckService` à chaque actualisation et affichés avec leur état et leur durée. Le tableau conserve les 30 dernières mesures par contrôle dans le navigateur et les changements d’état pendant sept jours.
- L’application déclare les services externes par nom, catégorie et noms de clés de configuration, puis associe éventuellement un contrôle de santé existant à chaque service. Une configuration présente ne signifie jamais qu’une connexion a été vérifiée.
- L’interface propose une actualisation de 5 à 300 secondes et une recherche par nom. Les libellés sont disponibles en français, anglais et japonais (`ja`), avec choix initial par la liste des langues du navigateur et repli sur l’anglais.
- La page, le JSON et les ressources requièrent l’autorisation ASP.NET Core. L’application hôte doit configurer l’authentification, l’autorisation et l’accès réseau. Les endpoints de sonde publics, si nécessaires, restent distincts de l’interface détaillée.

## Validation de pull request

Le workflow `PR validation` reprend les étapes .NET de `SK-DotNet-Packages` et `SK-Fullstack-Starter` : checkout, installation du SDK, cache NuGet, restauration, contrôle de format, build Release avec avertissements traités comme erreurs, tests et création du package. Les seuils de couverture d’autres projets ne sont pas repris sans mesure de base propre à HealthPulse.

## Publication

Un second workflow construit le `.nupkg` et le `.snupkg` à partir d’un tag `vX.Y.Z`, vérifie que la version du projet correspond au tag et publie sur NuGet.org et GitHub Packages. Pour NuGet.org, la politique Trusted Publishing autorise uniquement `ranouf/HealthPulse`, le workflow `publish-nuget.yml` et `HealthPulse.AspNetCore`. Le workflow demande un jeton OIDC (`id-token: write`), puis `NuGet/login@v1` obtient une clé temporaire; aucun secret `NUGET_API_KEY` permanent n’est conservé dans GitHub. GitHub Packages utilise `GITHUB_TOKEN` avec la permission `packages: write`. Un déclenchement manuel peut reprendre un tag existant. Aucun push de publication ne s’exécute depuis une pull request.

## Critères de vérification

1. Une application d’exemple affiche le tableau de bord, le JSON et les états `Healthy`, `Degraded` et `Unhealthy` sans dépendre d’Emprez, dans les trois langues demandées.
2. Les deux routes refusent un utilisateur non autorisé; les valeurs de configuration et les données d’exception ne figurent ni dans le HTML ni dans le JSON.
3. Le projet compile en Release, les tests passent et `dotnet pack` produit un package installable.
4. La validation PR fonctionne sans secret de publication. La publication ne démarre que pour un tag de version; la politique Trusted Publishing NuGet.org doit correspondre au dépôt et au workflow.
