import { defineConfig } from '@playwright/test';

export default defineConfig({
  testDir: './tests/browser',
  use: { baseURL: 'http://127.0.0.1:5099' },
  webServer: {
    command: 'dotnet run --no-build --configuration Release --project samples/HealthPulse.Demo/HealthPulse.Demo.csproj --urls http://127.0.0.1:5099',
    url: 'http://127.0.0.1:5099/health-ui/',
    reuseExistingServer: !process.env.CI,
    timeout: 120_000,
  },
});

