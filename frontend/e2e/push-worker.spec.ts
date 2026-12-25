import { expect, test, type BrowserContext, type Page, type Worker } from '@playwright/test';

// 019 contracts/device.md § push-worker.js: the real worker, with messages delivered through the developer tools.
// The small headless Chromium refuses all notifications; the full one shows them.
test.use({ channel: 'chromium' });

type Shown = { title: string; body?: string; lang?: string; data: { path?: string } };
type Scope = {
	shown: Shown[];
	registration: ServiceWorkerRegistration;
	WindowClient: { prototype: { focus: () => Promise<void> } };
	ExtendableEvent: new (type: string) => Event;
	dispatchEvent(e: Event): void;
};

async function start(context: BrowserContext, page: Page, origin: string) {
	await context.grantPermissions(['notifications'], { origin });
	await page.goto('/about');
	await page.evaluate(async () => {
		await navigator.serviceWorker.register('/push-worker.js');
		// `ready` comes while the worker still starts; a message sent then is lost.
		const { active } = await navigator.serviceWorker.ready;
		while (active!.state !== 'activated') await new Promise((later) => setTimeout(later, 20));
	});
	const worker = context.serviceWorkers()[0] ?? (await context.waitForEvent('serviceworker'));
	// What the browser accepted to show. Asking for the open notifications instead fails now and then: headless
	// Chromium closes some at once (7 of 120 runs).
	await worker.evaluate(() => {
		const scope = globalThis as unknown as Scope;
		scope.shown = [];
		const show = scope.registration.showNotification.bind(scope.registration);
		scope.registration.showNotification = async (title, options) => {
			await show(title, options);
			const { body, lang, data } = options!;
			scope.shown.push({ title, body, lang, data });
		};
	});
	const cdp = await context.newCDPSession(page);
	const registration = new Promise<string>((found) =>
		cdp.on('ServiceWorker.workerRegistrationUpdated', (e) => e.registrations[0] && found(e.registrations[0].registrationId))
	);
	await cdp.send('ServiceWorker.enable');
	const registrationId = await registration;
	return { worker, deliver: (data: string) => cdp.send('ServiceWorker.deliverPushMessage', { origin, registrationId, data }) };
}
const shown = (worker: Worker) => worker.evaluate(() => (globalThis as unknown as Scope).shown);

test('shows every message, also one it cannot read (FR-010)', async ({ page, context, baseURL }) => {
	const { worker, deliver } = await start(context, page, baseURL!);
	const message = { title: 'Rooms changed: Robotics', body: 'D1.05 → D2.12\nTue 5 Jan 09:00–10:30', lang: 'en' };
	await deliver(JSON.stringify({ ...message, path: '/changes/3' }));
	await expect.poll(() => shown(worker)).toEqual([{ ...message, data: { path: '/changes/3' } }]);
	await deliver('not a message');
	await expect.poll(async () => (await shown(worker)).map((n) => n.title)).toEqual(['Rooms changed: Robotics', 'InTheKnow']);
});

for (const [path, opens] of [
	['/changes/3', '/changes/3'],
	['//example.com/', '/'],
	['/\\example.com/', '/'],
	['https://example.com/', '/'],
	[undefined, '/']
]) {
	test(`a tap on ${path} opens ${opens} (FR-009)`, async ({ page, context, baseURL }) => {
		await context.addCookies([{ name: 'itk_session', value: 'en', url: baseURL! }]);
		const { worker } = await start(context, page, baseURL!);
		await worker.evaluate((path) => {
			const scope = globalThis as unknown as Scope;
			// Only a real tap may focus a window, so that is a stand-in.
			scope.WindowClient.prototype.focus = async () => {};
			scope.dispatchEvent(Object.assign(new scope.ExtendableEvent('notificationclick'), { notification: { close() {}, data: { path } } }));
		}, path);
		await expect(page).toHaveURL(baseURL! + opens);
	});
}
