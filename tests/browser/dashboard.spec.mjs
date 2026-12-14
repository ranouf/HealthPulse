import { test, expect } from '@playwright/test';

test('dashboard and status endpoint load', async ({ page, request }) => {
  await page.goto('/health-ui/');
  await expect(page.locator('body')).toContainText('Health');

  const response = await request.get('/health-ui/status');
  expect(response.ok()).toBeTruthy();
  expect(response.headers()['content-type']).toContain('application/json');
});

