import { expect, test } from '@playwright/test';

// 018 app icon: every page links to it, and the sign-in gate does not stop it.
test('a visitor gets the app icon in every format (FR-001, FR-004, FR-005)', async ({ page, request }) => {
	await page.goto('/sign-in');
	await expect(page.locator('link[rel="icon"][type="image/svg+xml"]')).toHaveAttribute('href', /favicon\.svg$/);
	await expect(page.locator('link[rel="apple-touch-icon"]')).toHaveAttribute('href', /apple-touch-icon\.png$/);

	for (const [path, type] of [
		['/favicon.svg', /^image\/svg\+xml/],
		['/favicon.ico', /^image\/(x-icon|vnd\.microsoft\.icon)/],
		['/apple-touch-icon.png', /^image\/png/]
	] as const) {
		const response = await request.get(path, { maxRedirects: 0 });
		expect(response.status(), path).toBe(200);
		expect(response.headers()['content-type'], path).toMatch(type);
	}
});
