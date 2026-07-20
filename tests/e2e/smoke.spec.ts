import { test, expect } from '@playwright/test';

test.describe('YEG Neighbourhood Lens — Smoke Tests', () => {
  test('landing page loads and shows hero', async ({ page }) => {
    await page.goto('/');
    await expect(page.locator('h1')).toContainText('Know the neighbourhood');
    await expect(page.getByRole('link', { name: 'Explore the Map' }).first()).toBeVisible();
  });

  test('explore page loads with map and search', async ({ page }) => {
    await page.goto('/explore');
    await expect(page.locator('.explore-map')).toBeVisible();
    await expect(page.locator('input[aria-label="Search Edmonton neighbourhoods"]')).toBeAttached();
  });

  test('neighbourhood detail page loads', async ({ page }) => {
    await page.goto('/neighbourhood/garneau');
    await expect(page.locator('h1')).toContainText(/garneau/i);
  });

  test('comparison page loads', async ({ page }) => {
    await page.goto('/compare');
    await expect(page.locator('text=Compare neighbourhoods')).toBeVisible();
  });

  test('static pages load', async ({ page }) => {
    await page.goto('/methodology');
    await expect(page.locator('h1')).toContainText('How It Works');
    await page.goto('/about');
    await expect(page.locator('h1')).toContainText('About');
    await page.goto('/privacy');
    await expect(page.locator('h1')).toContainText('Privacy');
  });

  test('404 page works', async ({ page }) => {
    await page.goto('/nonexistent-page');
    await expect(page.locator('h1')).toContainText('404');
  });

  test('keyboard navigation works on landing page', async ({ page }) => {
    await page.goto('/');
    await page.keyboard.press('Tab');
    await expect(page.locator(':focus')).toBeVisible();
  });
});
