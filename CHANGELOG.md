# Changelog

Notable changes to HealthPulse.AspNetCore are recorded here. The major number is changed manually, the minor number advances after each merged PR, and the patch number follows the commit count. These numbers do not encode Semantic Versioning compatibility guarantees.

## Unreleased

### Changed

- Dashboard, JSON, and asset routes are public by default. Host applications can protect the returned route group with their own authentication and authorization policy.
- The package now targets .NET 8 and .NET 10, making it compatible with .NET 8 through 11 applications.

### Added

- Protected ASP.NET Core health check dashboard and JSON status endpoint.
- Tag-based check categories, including checks in multiple categories and uncategorized checks.
- Fluent `AddCategory` registration with standard health check packages and optional external provider inventory.
- English dashboard interface with a language dropdown, browser language detection, and JSON translation files that can add or override strings.
- Optional HTML and CSS file replacement.
- Clickable status transitions with a right-side modal overlay and response-time graph points that match the sampled states.
- Developer catalog of the 56 Xabaril health check packages.
- Local sample application, tests, and NuGet release workflows.
