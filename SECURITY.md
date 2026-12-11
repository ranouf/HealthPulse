# Security policy

HealthPulse exposes operational information and does not require authentication by default. Applications whose diagnostics may contain sensitive information should protect the returned route group with their own authentication and authorization policy and limit network access to the intended audience.

To report a vulnerability, use **Report a vulnerability** from the repository's [Security tab](https://github.com/ranouf/HealthPulse/security) if private vulnerability reporting is available. Otherwise, open an issue without sensitive details and ask the maintainer for a private reporting channel. Do not post exploit details, credentials, or real operational data in a public issue.

Security fixes are reviewed and released as a new NuGet package version.
