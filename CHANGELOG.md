# Changelog

Notable changes to HealthPulse.AspNetCore are recorded here. Versions follow [Semantic Versioning](https://semver.org/).

## [0.1.0] - Unreleased

### Added

- Protected ASP.NET Core health check dashboard and JSON status endpoint.
- Tag-based check categories, including checks in multiple categories and uncategorized checks.
- Fluent `AddCategory` registration with standard health check packages and optional external provider inventory.
- English dashboard interface with a language dropdown, browser language detection, and JSON translation files that can add or override strings.
- Optional HTML and CSS file replacement.
- Clickable status transitions with a right-side modal overlay and response-time graph points that match the sampled states.
- Developer catalog of the 56 Xabaril health check packages.
- Local sample application, tests, and NuGet release workflows.
