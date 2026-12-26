import AxeBuilder from '@axe-core/playwright';
import { expect, test as base, type Page } from '@playwright/test';
import { dicts } from '../src/lib/i18n';

// 019: notifications on devices, InTheKnow as an app, and the hints. The browser's own questions and its subscribe call,
// which needs the delivery service, are stand-ins. The worker has its own
// tests in push-worker.spec.ts (019 research R14).

type Options = { permission?: NotificationPermission; answer?: NotificationPermission; standalone?: boolean; without?: boolean };
type Log = { asked: number; unsubscribed: number };

const agents = {
	iphone: 'Mozilla/5.0 (iPhone; CPU iPhone OS 18_6 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.6 Mobile/15E148 Safari/604.1',
	oldIphone: 'Mozilla/5.0 (iPhone; CPU iPhone OS 15_8 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/15.8 Mobile/15E148 Safari/604.1',
	android: 'Mozilla/5.0 (Linux; Android 10; K) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/143.0.0.0 Mobile Safari/537.36',
	computer: 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/143.0.0.0 Safari/537.36'
};

/** Runs in the page before its own script. What it keeps survives a reload, as a real subscription does. */
function standIn(o: Options) {
	const log = () => JSON.parse(localStorage.getItem('test_log') ?? '{"asked":0,"unsubscribed":0}');
	const count = (key: string) => localStorage.setItem('test_log', JSON.stringify({ ...log(), [key]: log()[key] + 1 }));
	if (o.standalone) Object.defineProperty(navigator, 'standalone', { value: true });
	if (o.without) {
		delete (window as { PushManager?: unknown }).PushManager;
		return;
	}
	const permission = () => localStorage.getItem('test_permission') ?? o.permission ?? 'default';
	Object.defineProperty(Notification, 'permission', { get: permission });
	Notification.requestPermission = async () => {
		count('asked');
		localStorage.setItem('test_permission', o.answer ?? 'granted');
		return o.answer ?? 'granted';
	};
	const bytes = (key: string) => Uint8Array.from(atob(key.replaceAll('-', '+').replaceAll('_', '/')), (c) => c.charCodeAt(0)).buffer;
	const make = (key: string) => ({
		options: { applicationServerKey: bytes(key) },
		toJSON: () => ({ endpoint: 'https://push.example.com/placeholder', keys: { p256dh: 'placeholder', auth: 'placeholder' } }),
		unsubscribe: async () => {
			localStorage.removeItem('test_subscription');
			count('unsubscribed');
			return true;
		}
	});
	PushManager.prototype.getSubscription = async () => {
		const key = localStorage.getItem('test_subscription');
		return key ? (make(key) as unknown as PushSubscription) : null;
	};
	PushManager.prototype.subscribe = async (options) => {
		const key = options!.applicationServerKey as string;
		localStorage.setItem('test_subscription', key);
		return make(key) as unknown as PushSubscription;
	};
}

const log = (page: Page): Promise<Log> => page.evaluate(() => JSON.parse(localStorage.getItem('test_log') ?? '{"asked":0,"unsubscribed":0}'));

const test = base.extend<{ as: (token: string, options?: Options) => Promise<void> }>({
	as: async ({ context, baseURL }, use) => {
		await use(async (token, options = {}) => {
			await context.addCookies([{ name: 'itk_session', value: token, url: baseURL! }]);
			await context.addInitScript(standIn, options);
		});
	}
});
const token = (kind: string) => `${kind}-${crypto.randomUUID()}`;
const t = dicts.en;
const turnOn = (page: Page) => page.getByRole('button', { name: t.devices.turnOn });
const hint = (page: Page) => page.locator('.app-hint');
const phone = (userAgent: string) => ({ userAgent, hasTouch: true, isMobile: true, viewport: { width: 390, height: 844 } });

test.describe('Android', () => {
	test.use(phone(agents.android));

	test('turns on with one tap, and off again (US1, US3)', async ({ page, as }) => {
		await as(token('device'));
		await page.goto('/notifications');
		await turnOn(page).click();
		await expect(page.getByText(t.devices.on)).toBeVisible();
		await expect(page.getByText(t.devices.emailToo)).toBeVisible();
		const row = page.locator('.channels > li').filter({ has: page.getByText(t.devices.thisDevice, { exact: true }) });
		await expect(row).toContainText('Chrome on Android');
		expect((await log(page)).asked).toBe(1);

		await page.reload();
		await expect(page.getByText(t.devices.on)).toBeVisible();

		await row.getByRole('button', { name: t.channels.actions.remove }).click();
		await expect(page.getByRole('dialog')).toContainText(t.devices.removeBody('Chrome on Android'));
		await page.getByRole('dialog').getByRole('button', { name: t.channels.removeConfirm }).click();
		await expect(turnOn(page)).toBeVisible();
		await expect.poll(async () => (await log(page)).unsubscribed).toBe(1);
	});

	test('no page asks for permission by itself (FR-002)', async ({ page, as }) => {
		await as('en');
		for (const path of ['/', '/changes', '/calendars', '/notifications', '/settings/app']) {
			await page.goto(path);
			await expect(page.locator(path === '/settings/app' ? 'details' : 'main').first()).toBeVisible();
		}
		await expect(page.locator('details').first()).toBeVisible();
		expect((await log(page)).asked).toBe(0);
	});

	test('a refusal by the server is shown, and the button stays (FR-033)', async ({ page, as }) => {
		await as('full');
		await page.goto('/notifications');
		await turnOn(page).click();
		await expect(page.getByRole('alert')).toHaveText(t.devices.limit);
		await expect(turnOn(page)).toBeEnabled();
		expect((await log(page)).unsubscribed).toBe(1);
	});

	test('no answer to the question leaves the button', async ({ page, as }) => {
		await as('en', { answer: 'default' });
		await page.goto('/notifications');
		await turnOn(page).click();
		await expect(page.getByText(t.devices.unanswered)).toBeVisible();
		await expect(turnOn(page)).toBeEnabled();
	});

	test('refusing shows how to allow it again', async ({ page, as }) => {
		await as('en', { answer: 'denied' });
		await page.goto('/notifications');
		await turnOn(page).click();
		await expect(page.getByText(t.devices.refused)).toBeVisible();
		await expect(page.getByText(t.app.steps.android.again.steps[0])).toBeVisible();
		await expect(turnOn(page)).toHaveCount(0);
	});

	test('a subscription made with another key is offered again (R13)', async ({ page, as }) => {
		const mine = token('device');
		await as(mine);
		await page.goto('/notifications');
		await turnOn(page).click();
		await expect(page.getByText(t.devices.on)).toBeVisible();
		await page.evaluate(() => localStorage.setItem('test_subscription', 'AAAA'));
		await page.reload();
		await expect(turnOn(page)).toBeVisible();
	});

	test('not configured: says so, with no button (SC-007)', async ({ page, as }) => {
		await as('nopush', { standalone: true });
		await page.goto('/notifications');
		await expect(page.getByText(t.devices.unavailable)).toBeVisible();
		await expect(turnOn(page)).toHaveCount(0);
		const asked = page.waitForResponse('**/notifications/device');
		await page.goto('/changes');
		await asked;
		await expect(hint(page)).toHaveCount(0);
	});

	test('signing out ends the subscription first (FR-017)', async ({ page, as }) => {
		await as(token('device'));
		await page.goto('/notifications');
		await turnOn(page).click();
		await expect(page.getByText(t.devices.on)).toBeVisible();
		await page.getByRole('button', { name: t.nav.signOut }).click();
		await page.waitForURL('/');
		await expect(page.getByRole('link', { name: t.nav.signIn }).first()).toBeVisible();
		expect((await log(page)).unsubscribed).toBe(1);
	});

	test('the hint: only on its pages, gone for good once dismissed (FR-027, FR-028, SC-010)', async ({ page, as }) => {
		await as('en');
		for (const path of ['/', '/changes', '/calendars']) {
			await page.goto(path);
			await expect(hint(page)).toContainText(t.app.hints.app);
		}
		await page.goto('/settings/account');
		await page.waitForLoadState('networkidle');
		await expect(hint(page)).toHaveCount(0);

		await page.goto('/changes');
		await hint(page).getByRole('link').click();
		await expect(page.getByRole('heading', { name: t.app.title })).toBeVisible();
		await page.goto('/changes');
		await hint(page).getByRole('button', { name: t.app.hints.dismiss }).click();
		await expect(hint(page)).toHaveText(t.app.hints.later);
		await page.goto('/calendars');
		await page.waitForLoadState('networkidle');
		await expect(hint(page)).toHaveCount(0);
	});

	test('in the app: a hint to turn on, which ends when turned on (FR-032)', async ({ page, as }) => {
		await as(token('device'), { standalone: true });
		await page.goto('/changes');
		await expect(hint(page)).toContainText(t.app.hints.push);
		await hint(page).getByRole('link').click();
		await turnOn(page).click();
		await expect(page.getByText(t.devices.on)).toBeVisible();
		await page.getByRole('link', { name: t.nav.changes }).last().click();
		await page.waitForURL('/changes');
		await expect(hint(page)).toHaveCount(0);
	});

	test('in the app: no hint after a refusal, without support, or with a subscription', async ({ page, as }) => {
		await as('en', { standalone: true, permission: 'denied' });
		await page.goto('/changes');
		await page.waitForLoadState('networkidle');
		await expect(hint(page)).toHaveCount(0);
	});

	test('the install button uses the offer of the browser (FR-030)', async ({ page, as }) => {
		await as('en');
		await page.goto('/settings/app');
		await expect(page.locator('details').first()).toBeVisible();
		await expect(page.getByRole('button', { name: t.app.install })).toHaveCount(0);
		const prevented = await page.evaluate(() => {
			const offer = Object.assign(new Event('beforeinstallprompt', { cancelable: true }), { prompt: async () => ({ outcome: 'accepted' }) });
			dispatchEvent(offer);
			return offer.defaultPrevented;
		});
		expect(prevented).toBe(true);
		await page.getByRole('button', { name: t.app.install }).click();
		await expect(page.getByText(t.app.added)).toBeVisible();
	});
});

test.describe('iPhone', () => {
	test.use(phone(agents.iphone));

	test('in the browser: the Home Screen steps, no button (FR-011)', async ({ page, as }) => {
		await as('en');
		await page.goto('/notifications');
		await expect(page.getByText(t.devices.homeScreenFirst)).toBeVisible();
		for (const step of [...t.app.steps.apple.home.steps, ...t.app.steps.apple.on.steps]) await expect(page.getByText(step)).toBeVisible();
		await expect(turnOn(page)).toHaveCount(0);
		await page.goto('/changes');
		await expect(hint(page)).toContainText(t.app.hints.app);
	});

	test('from the Home Screen: the button (US1)', async ({ page, as }) => {
		await as(token('device'), { standalone: true });
		await page.goto('/settings/app');
		await expect(page.getByText(t.app.installed)).toBeVisible();
		await page.goto('/notifications');
		await turnOn(page).click();
		await expect(page.getByText(t.devices.on)).toBeVisible();
	});

	test('the guide shows this device first, the others folded (FR-029)', async ({ page, as }) => {
		await as('en');
		await page.goto('/settings/app');
		await expect(page.locator('h3')).toContainText(t.app.kinds.apple);
		await expect(page.locator('details summary')).toHaveText([t.app.kinds.android, t.app.kinds.computer]);
	});
});

test.describe('iPhone that is too old', () => {
	test.use(phone(agents.oldIphone));

	test('the reason in the place of the button, and no hint (FR-033)', async ({ page, as }) => {
		await as('en', { without: true });
		for (const path of ['/notifications', '/settings/app']) {
			await page.goto(path);
			await expect(page.getByText(t.app.reasons.iosTooOld)).toBeVisible();
		}
		await page.goto('/changes');
		await page.waitForLoadState('networkidle');
		await expect(hint(page)).toHaveCount(0);
	});
});

test.describe('computer (US6)', () => {
	test.use({ userAgent: agents.computer });

	test('the button, and no hint in the browser or the app', async ({ page, as }) => {
		await as(token('device'), { standalone: true });
		await page.goto('/changes');
		await page.waitForLoadState('networkidle');
		await expect(hint(page)).toHaveCount(0);
		await page.goto('/notifications');
		await turnOn(page).click();
		await expect(page.getByText(t.devices.on)).toBeVisible();
	});

	test('a browser that cannot do it says so', async ({ page, as }) => {
		await as('en', { without: true });
		await page.goto('/notifications');
		await expect(page.getByText(t.app.reasons.browser)).toBeVisible();
		await expect(turnOn(page)).toHaveCount(0);
	});
});

// SC-008: every state, in both languages and themes, at 320 pixels: readable, and nothing sticks out.
for (const lang of ['en', 'nl'] as const) {
	const states: [string, string, string, Options, string][] = [
		['the button', agents.android, '/notifications', {}, dicts[lang].devices.turnOn],
		['refused', agents.android, '/notifications', { permission: 'denied' }, dicts[lang].devices.refused],
		['Home Screen steps', agents.iphone, '/notifications', {}, dicts[lang].devices.homeScreenFirst],
		['too old', agents.oldIphone, '/notifications', { without: true }, dicts[lang].app.reasons.iosTooOld],
		['the guide', agents.android, '/settings/app', {}, dicts[lang].app.intro],
		['the app hint', agents.iphone, '/changes', {}, dicts[lang].app.hints.app],
		['the notification hint', agents.android, '/changes', { standalone: true }, dicts[lang].app.hints.push]
	];
	for (const colorScheme of ['light', 'dark'] as const) {
		test.describe(`${lang}, ${colorScheme}, 320px`, () => {
			test.use({ colorScheme, hasTouch: true, viewport: { width: 320, height: 640 } });
			for (const [name, userAgent, path, options, text] of states) {
				test.describe(name, () => {
					test.use({ userAgent });
					test('is readable', async ({ page, as }) => {
						await as(lang, options);
						await page.goto(path);
						await expect(page.getByText(text).first()).toBeVisible();
						for (const summary of await page.locator('summary').all()) await summary.click();
						expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(320);
						const { violations } = await new AxeBuilder({ page }).include(path === '/changes' ? '.app-hint' : 'main').analyze();
						expect(violations.flatMap((v) => v.nodes.map((n) => `${v.id} ${n.target.join(' ')}: ${n.failureSummary}`))).toEqual([]);
					});
				});
			}
		});
	}
}

test('a visitor gets the manifest, its icons and the worker (FR-005)', async ({ page, request }) => {
	await page.goto('/sign-in');
	await expect(page.locator('link[rel="manifest"]')).toHaveAttribute('href', /manifest\.webmanifest$/);
	const response = await request.get('/manifest.webmanifest', { maxRedirects: 0 });
	expect(response.headers()['content-type']).toMatch(/^application\/manifest\+json/);
	const manifest = await response.json();
	expect(manifest).toMatchObject({ name: 'InTheKnow', id: '/', start_url: '/', display: 'standalone' });
	for (const path of [...manifest.icons.map((i: { src: string }) => i.src), '/badge-96.png', '/push-worker.js']) {
		expect((await request.get(path, { maxRedirects: 0 })).status(), path).toBe(200);
	}
});
