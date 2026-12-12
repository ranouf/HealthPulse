# Contributing to HealthPulse

Use [GitHub issues](https://github.com/ranouf/HealthPulse/issues) to report bugs or propose improvements. Follow [SECURITY.md](SECURITY.md) for vulnerability reports.

## Development

The package targets .NET 8 and 10; install both SDKs to run the multi-target tests. From a checkout of the repository, run:

```bash
dotnet restore HealthPulse.slnx
dotnet format HealthPulse.slnx --verify-no-changes --no-restore
dotnet build HealthPulse.slnx --configuration Release --no-restore -warnaserror
dotnet test tests/HealthPulse.Tests/HealthPulse.Tests.csproj --configuration Release --no-build --no-restore
node --test tests/i18n.test.mjs
python -m unittest discover -s tests -p 'test_release*.py'
dotnet pack src/HealthPulse/HealthPulse.csproj --configuration Release --no-build --no-restore
```

Node.js 22 runs the UI text tests. Read the [usage guide](docs/USAGE.md) before changing the public API or UI behavior.

## Pull requests

- Create a branch from `main` and keep the PR focused on one change.
- Update relevant tests when behavior changes, and update the README or usage guide when the public API or UI changes.
- Run the format check, Release build, tests, and pack command before opening a PR. GitHub Actions repeats these checks.
- Explain the change and its verification. Include screenshots for visible UI changes.
- Keep configuration values, secrets, and real operational data out of examples and screenshots.

## Releases

Merging a PR into protected `main` starts the Publish NuGet workflow. It repeats the build and tests, creates a version tag on the merged commit, then publishes to NuGet.org and GitHub Packages and creates a GitHub Release. NuGet and GitHub Release notes are generated from the changelog for the first release and from merged commits for later releases. Do not create a release tag manually for a normal release. A failed publication can be retried through **Run workflow** with its existing `vX.Y.Z` tag.

Versions have three numeric parts. Change the project's `<Version>` major number manually for a major release. The workflow increments the minor number once per merged PR. The patch number is the total number of commits reachable from the release commit, so it increases with every commit, including a merge commit. A squash merge contributes one commit. The first automated release uses the project's initial minor number. The workflow supplies the computed version to the build and package; it does not commit a version change back to `main`.
