import { defineConfig, devices } from '@playwright/test';

// Browser tests (011 research R8): the built frontend against a stub API with fixed answers.
const stubPort = 5199;
const appPort = 4173;

export default defineConfig({
	testDir: 'e2e',
	fullyParallel: true,
	forbidOnly: !!process.env.CI,
	reporter: process.env.CI ? 'github' : 'list',
	use: {
		...devices['Desktop Chrome'],
		baseURL: `http://localhost:${appPort}`,
		// The proxy in front of the shipped server sets this; the server answers 500 without it.
		extraHTTPHeaders: { 'X-Forwarded-For': '203.0.113.7' }
	},
	projects: [{ name: 'chromium' }],
	webServer: [
		{
			command: 'node e2e/api-stub.ts',
			port: stubPort,
			env: { STUB_PORT: String(stubPort) },
			reuseExistingServer: !process.env.CI,
			stdout: 'pipe'
		},
		{
			// The server that ships, with the settings of deploy/compose.yaml (013 research R6).
			command: 'npm run build && node build',
			port: appPort,
			env: {
				ORIGIN: `http://localhost:${appPort}`,
				API_URL: `http://localhost:${stubPort}`,
				ADDRESS_HEADER: 'X-Forwarded-For',
				XFF_DEPTH: '1',
				PORT: String(appPort)
			},
			reuseExistingServer: !process.env.CI,
			timeout: 180_000
		}
	]
});
