# Contributing to HealthPulse

Use [GitHub issues](https://github.com/ranouf/HealthPulse/issues) to report bugs or propose improvements. Follow [SECURITY.md](SECURITY.md) for vulnerability reports.

## Development

HealthPulse targets .NET 10. From a checkout of the repository, run:

```bash
dotnet restore HealthPulse.slnx
dotnet format HealthPulse.slnx --verify-no-changes --no-restore
dotnet build HealthPulse.slnx --configuration Release --no-restore -warnaserror
dotnet test tests/HealthPulse.Tests/HealthPulse.Tests.csproj --configuration Release --no-build --no-restore
node --test tests/i18n.test.mjs
dotnet pack src/HealthPulse/HealthPulse.csproj --configuration Release --no-build --no-restore
```

Node.js 22 runs the translation tests. Read the [usage guide](docs/USAGE.md) before changing the public API or UI behavior.

## Pull requests

- Create a branch from `main` and keep the PR focused on one change.
- Update relevant tests when behavior changes, and update the README or usage guide when the public API or UI changes.
- Run the format check, Release build, tests, and pack command before opening a PR. GitHub Actions repeats these checks.
- Explain the change and its verification. Include screenshots for visible UI changes.
- Keep configuration values, secrets, and real operational data out of examples and screenshots.

Releases are created from version tags after changes are merged into `main`.
