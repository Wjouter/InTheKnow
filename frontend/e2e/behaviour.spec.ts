import { expect, test, type BrowserContext, type Page } from '@playwright/test';
import { dicts } from '../src/lib/i18n';
import * as f from './fixtures';

// 013: behaviour that lives in the browser and in the framework: the history card, asking for the password again,
// notices after a redirect, warnings before leaving, error pages, and forms without script.
const en = dicts.en;

const signIn = (context: BrowserContext, baseURL: string | undefined, token = 'en') =>
	context.addCookies([{ name: 'itk_session', value: token, url: baseURL! }]);
/** Opens a page and waits until its script runs, so a click is handled by the app and not by the browser. */
const open = (page: Page, path: string) => page.goto(path, { waitUntil: 'networkidle' });
const card = (page: Page) => page.getByRole('dialog');
const showAll = (page: Page) => page.getByRole('checkbox', { name: en.history.showAll });
const toast = (page: Page, text: string) => page.getByRole('status').getByText(text, { exact: true });
const about = (page: Page) => page.getByRole('link', { name: en.about.link });

test.describe('history card (US1-1, US1-2)', () => {
	test.beforeEach(({ context, baseURL }) => signIn(context, baseURL));

	const ways: Record<string, (page: Page) => Promise<unknown>> = {
		Back: (page) => page.goBack(),
		Escape: (page) => page.keyboard.press('Escape'),
		'the button': (page) => card(page).getByRole('button', { name: en.close }).click(),
		'a click outside': (page) => page.mouse.click(5, 5)
	};
	for (const [way, close] of Object.entries(ways)) {
		test(`opens over the feed and closes with ${way}`, async ({ page }) => {
			await open(page, '/changes?showHidden=1');
			const change = page.locator('a.change').first();
			const href = (await change.getAttribute('href'))!;
			await change.click();
			await expect(card(page)).toBeVisible();
			await expect(page).toHaveURL(href);
			await close(page);
			await expect(card(page)).toHaveCount(0);
			await expect(page).toHaveURL('/changes?showHidden=1');
			await expect(change).toBeFocused();
		});
	}

	test('its switch shows all changes, keeps the choice in the address, and Back closes the card at once', async ({ page }) => {
		await open(page, '/changes');
		await page.locator('a.change[href^="/changes/3"]').click();
		await expect(card(page)).toBeVisible();
		const entries = card(page).locator('.entry');
		const before = await entries.count();
		await showAll(page).click();
		await expect(page).toHaveURL('/changes/3?all=1');
		expect(await entries.count()).toBeGreaterThan(before);
		await page.goBack();
		await expect(card(page)).toHaveCount(0);
		await expect(page).toHaveURL('/changes');
	});

	test('the switch on the history page adds no history step', async ({ page }) => {
		await open(page, '/about');
		await open(page, '/changes/3');
		const entries = page.locator('.entry');
		const before = await entries.count();
		await showAll(page).click();
		await expect(page).toHaveURL('/changes/3?all=1');
		expect(await entries.count()).toBeGreaterThan(before);
		await page.goBack();
		await expect(page).toHaveURL('/about');
	});

	test('Forward opens it again and a reload shows the history page', async ({ page }) => {
		await open(page, '/changes');
		await page.locator('a.change').first().click();
		await expect(card(page)).toBeVisible();
		await page.goBack();
		await expect(card(page)).toHaveCount(0);
		await page.goForward();
		await expect(card(page)).toBeVisible();
		await page.reload();
		await expect(page.locator('.entry').first()).toBeVisible();
		await expect(card(page)).toHaveCount(0);
	});

	test('a late close event of the card that Back removed does not close the next one', async ({ page }) => {
		await open(page, '/changes');
		await page.locator('a.change').first().click();
		const first = await card(page).elementHandle();
		await page.goBack();
		await expect(card(page)).toHaveCount(0);
		await page.goForward();
		await expect(card(page)).toBeVisible();
		// The browser sends this event some time after the card is gone; here it is sent at the worst moment.
		await first!.evaluate((dialog) => dialog.dispatchEvent(new Event('close')));
		await page.waitForTimeout(300);
		await expect(card(page)).toBeVisible();
	});

	test('stays open when another tab changes the theme', async ({ page, context }) => {
		await open(page, '/changes');
		await page.locator('a.change').first().click();
		await expect(card(page)).toBeVisible();
		const other = await context.newPage();
		await open(other, '/settings/preferences');
		const refreshed = page.waitForResponse((r) => r.url().includes('__data.json'));
		await other.getByRole('radio', { name: en.theme.dark, exact: true }).check();
		await (await refreshed).finished();
		await expect(page.locator('html')).toHaveAttribute('data-theme', 'dark');
		await expect(card(page)).toBeVisible();
		await page.keyboard.press('Escape');
		await expect(card(page)).toHaveCount(0);
		await expect(page).toHaveURL('/changes');
	});
});

test('a change whose history is gone leads to the error page (US1-3)', async ({ page, context, baseURL }) => {
	await signIn(context, baseURL, 'gone-1');
	await open(page, '/changes');
	await page.locator('a.change').first().click();
	await expect(page.getByRole('heading', { level: 1, name: en.errors.notFoundTitle })).toBeVisible();
	await expect(card(page)).toHaveCount(0);
	await page.goBack();
	await expect(page.locator('a.change').first()).toBeVisible();
});

test('step-up asks for the password again and then finishes the change (US1-4)', async ({ page, context, baseURL }) => {
	await signIn(context, baseURL, `stepup-${crypto.randomUUID()}`);
	await open(page, '/settings/security');
	await page.locator('#password').fill('a new long password');
	await page.getByRole('button', { name: en.security.changePassword }).click();

	const answer = async (password: string) => {
		await page.locator('#step-up-password').fill(password);
		await page.locator('#step-up-code').fill('123456');
		await card(page).getByRole('button', { name: en.stepUp.submit }).click();
	};
	await answer('wrong');
	await expect(card(page).getByRole('alert')).toHaveText(en.reasons.password_incorrect);
	await answer(f.password);
	await expect(card(page)).toHaveCount(0);
	await expect(toast(page, en.security.done.password)).toBeVisible();
});

test('a notice after a redirect shows once (US1-5)', async ({ page, context, baseURL }) => {
	await signIn(context, baseURL);
	await open(page, '/calendars/1');
	await page.getByRole('button', { name: en.calendars.remove }).click();
	await card(page).getByRole('button', { name: en.calendars.removeConfirm }).click();
	await expect(page).toHaveURL('/calendars');
	await expect(toast(page, en.calendars.removed)).toBeVisible();

	await page.reload({ waitUntil: 'networkidle' });
	await expect(toast(page, en.calendars.removed)).toHaveCount(0);
	await about(page).click();
	await expect(page).toHaveURL('/about');
	await page.goBack({ waitUntil: 'networkidle' });
	await expect(page).toHaveURL('/calendars');
	await expect(toast(page, en.calendars.removed)).toHaveCount(0);
});

test.describe('a warning before leaving something shown once (US1-6)', () => {
	test.beforeEach(({ context, baseURL }) => signIn(context, baseURL));

	/** Presses a link twice: first stays on the page, then leaves it. */
	async function leaves(page: Page, warning: string) {
		const from = page.url();
		const seen: string[] = [];
		page.on('dialog', (d) => {
			seen.push(d.message());
			return seen.length === 1 ? d.dismiss() : d.accept();
		});
		await about(page).click();
		await expect.poll(() => seen).toEqual([warning]);
		await expect(page).toHaveURL(from);
		await about(page).click();
		await expect(page).toHaveURL('/about');
		expect(seen).toEqual([warning, warning]);
	}

	test('recovery codes', async ({ page }) => {
		await open(page, '/settings/security');
		await page.locator('#recovery-code').fill('123456');
		await page.getByRole('button', { name: en.security.newCodes }).click();
		await expect(page.getByText(f.recoveryCodes.recoveryCodes[0])).toBeVisible();
		await leaves(page, en.recovery.leave);
	});

	test('a shareable invite link', async ({ page }) => {
		await open(page, '/admin/sign-up');
		const form = page.locator('form[action="?/createInvite"]');
		await form.locator('input[name="kind"][value="shareable"]').check();
		await form.getByRole('button').click();
		await expect(page.getByText(f.shareableInvite.link)).toBeVisible();
		await leaves(page, en.admin.signUp.leave);
	});
});

test.describe('error pages (US1-7)', () => {
	const title = (page: Page, name: string) => expect(page.getByRole('heading', { level: 1, name })).toBeVisible();

	for (const [token, name] of [
		['locked-1', en.errors.lockedTitle],
		['down-1', en.errors.unavailableTitle]
	]) {
		test(`${name}: directly and through a link`, async ({ page, context, baseURL }) => {
			await signIn(context, baseURL, token);
			await page.goto('/admin/accounts');
			await title(page, name);
			await open(page, '/changes');
			await page.getByRole('link', { name: en.nav.admin }).filter({ visible: true }).click();
			await title(page, name);
		});
	}

	test('not allowed', async ({ page, context, baseURL }) => {
		await signIn(context, baseURL, 'student-1');
		await page.goto('/admin/accounts');
		await title(page, en.errors.notAllowedTitle);
	});

	test('not in this account, with the address of the account', async ({ page, context, baseURL }) => {
		await signIn(context, baseURL);
		const response = await page.goto('/calendars/abc');
		expect(response?.status()).toBe(404);
		await title(page, en.errors.notInAccountTitle);
		await expect(page.getByText(f.me('en').email)).toBeVisible();
	});

	for (const path of ['/changes/abc', '/no-such-page']) {
		test(`not found: ${path}`, async ({ page, context, baseURL }) => {
			await signIn(context, baseURL);
			const response = await page.goto(path);
			expect(response?.status()).toBe(404);
			await title(page, en.errors.notFoundTitle);
		});
	}
});

test("the label's hint names the calendar's own name, not the label (016 US1-1)", async ({ page, context, baseURL }) => {
	await signIn(context, baseURL);
	await page.goto('/calendars/1/notifications');
	await expect(page.getByLabel(en.calendarNotifications.label, { exact: true })).toHaveValue('Minor robotics');
	await expect(page.getByText(en.calendarNotifications.labelHint('Class 1A'))).toBeVisible();
});

test.describe('without script (US1-9)', () => {
	test.use({ javaScriptEnabled: false });

	test('sign in lands on the page asked for', async ({ page }) => {
		await page.goto('/calendars');
		await expect(page).toHaveURL('/sign-in?next=%2Fcalendars');
		await page.locator('input[name="email"]').fill('student@example.com');
		await page.locator('input[name="password"]').fill(f.password);
		await page.locator('main form').first().getByRole('button', { name: en.nav.signIn }).click();
		await expect(page).toHaveURL('/calendars');
		await expect(page.getByRole('heading', { level: 1, name: en.calendars.title })).toBeVisible();
	});

	test('the language switch comes back to the same page', async ({ page }) => {
		await page.goto('/about');
		await page.locator('form[action="/language"] button').click();
		await expect(page).toHaveURL('/about');
		await expect(page.locator('html')).toHaveAttribute('lang', 'nl');
	});
});

test('a form from another site is refused (US2-2)', async ({ request, baseURL }) => {
	const post = (headers: Record<string, string>) =>
		request.post('/theme', { headers, form: { theme: 'dark', next: '/about' }, maxRedirects: 0 });
	expect((await post({ 'Sec-Fetch-Site': 'cross-site', Origin: 'https://example.com' })).status()).toBe(403);
	expect((await post({ Origin: 'https://example.com' })).status()).toBe(403);
	// The app's own forms send `Origin: null`, because of its referrer policy.
	expect((await post({ 'Sec-Fetch-Site': 'same-origin', Origin: 'null' })).status()).toBe(303);
	expect((await post({ Origin: baseURL! })).status()).toBe(303);
});

test.describe('forms sent by script (015 US1)', () => {
	/** Counts the form posts to `action` on this page. */
	const posts = (page: Page, action: string) => {
		const seen: string[] = [];
		page.on('request', (r) => {
			if (r.method() === 'POST' && r.url().endsWith(`?/${action}`)) seen.push(r.postData() ?? '');
		});
		return seen;
	};

	test('saving sends one request, without a page load, and keeps focus on the button (015 US1-1)', async ({ page, context, baseURL }) => {
		await signIn(context, baseURL);
		await open(page, '/settings/preferences');
		const sent = posts(page, 'save');
		await page.evaluate(() => ((window as { samePage?: boolean }).samePage = true));
		let answer = () => {};
		const held = new Promise<void>((resolve) => (answer = resolve));
		await page.route('**/settings/preferences?/save', async (route) => {
			await held;
			await route.continue();
		});
		const save = page.getByRole('button', { name: en.save, exact: true });
		await save.focus();
		await page.keyboard.press('Enter');
		await expect(save).toBeDisabled();
		answer();
		await expect(toast(page, en.saved)).toBeVisible();
		await expect(save).toBeEnabled();
		await expect(save).toBeFocused();
		expect(sent).toHaveLength(1);
		expect(await page.evaluate(() => (window as { samePage?: boolean }).samePage)).toBe(true);
	});

	test('a preset that calendars follow is saved after a confirmation (015 US1-3)', async ({ page, context, baseURL }) => {
		await signIn(context, baseURL);
		await open(page, '/presets/3');
		const sent = posts(page, 'save');
		const name = page.getByLabel(en.presets.name, { exact: true });
		await name.fill('Renamed');

		await name.press('Enter');
		await expect(card(page)).toContainText(en.presets.saveBody(2));
		await card(page).getByRole('button', { name: en.cancel }).click();
		await expect(card(page)).toHaveCount(0);
		await expect(name).toHaveValue('Renamed');
		expect(sent).toHaveLength(0);

		// After a save the next one asks again.
		for (const n of [1, 2]) {
			await name.fill(`Renamed ${n}`);
			await page.getByRole('button', { name: en.presets.save }).click();
			await card(page).getByRole('button', { name: en.presets.save }).click();
			await expect(card(page)).toHaveCount(0);
			await expect.poll(() => sent.length).toBe(n);
			await expect(page.getByRole('button', { name: en.presets.save })).toBeEnabled();
		}
		expect(sent[1]).toContain('Renamed+2');
	});

	test('a confirmation dialog sends nothing on Cancel and one request on confirm (015 US1-2)', async ({ page, context, baseURL }) => {
		await signIn(context, baseURL);
		await open(page, '/presets/1');
		const sent = posts(page, 'delete');
		const ask = page.getByRole('button', { name: en.presets.delete });
		await ask.click();
		await card(page).getByRole('button', { name: en.cancel }).click();
		await expect(card(page)).toHaveCount(0);
		expect(sent).toHaveLength(0);

		await ask.click();
		await card(page).getByRole('button', { name: en.presets.deleteConfirm }).click();
		await expect(page).toHaveURL('/presets');
		await expect(toast(page, en.presets.deleted)).toBeVisible();
		expect(sent).toHaveLength(1);
	});
});

test.describe('rule editor (015 US1-5)', () => {
	const e = en.rules.editor;
	const rule = (page: Page, n: number) => page.getByRole('region', { name: e.rule(n), exact: true });
	const saved = async (page: Page) => JSON.parse(await page.locator('input[name="rules"]').inputValue());
	const [hideHoliday, lowHistory] = f.filter.rules;

	test('numbers, labels and the saved rules follow a move, an added and a removed rule', async ({ page, context, baseURL }) => {
		await signIn(context, baseURL);
		await open(page, '/calendars/1/filter');
		await rule(page, 1).getByRole('button', { name: `${e.moveDown}: ${e.rule(1)}` }).click();
		expect(await saved(page)).toEqual([lowHistory, hideHoliday]);
		await expect(rule(page, 2).getByRole('button', { name: `${e.moveUp}: ${e.rule(2)}` })).toBeFocused();

		// The label and the list of values belong to the moved rule.
		await rule(page, 2).getByLabel(e.activityType, { exact: true }).last().fill('lesson');
		await page.keyboard.press('Enter');
		const both = { outcome: 'hide', when: { activityType: ['holiday', 'lesson'] } };
		expect(await saved(page)).toEqual([lowHistory, both]);

		await page.getByRole('button', { name: e.addRule }).click();
		await expect(rule(page, 3)).toBeVisible();
		await rule(page, 1).getByRole('button', { name: `${e.removeRule}: ${e.rule(1)}` }).click();
		await expect(rule(page, 3)).toHaveCount(0);
		await expect(rule(page, 1).getByRole('button', { name: e.removeValue('lesson') })).toBeVisible();
		expect(await saved(page)).toEqual([both, { outcome: 'hide', when: {} }]);
	});

	test('a refused rule is marked, and only that one', async ({ page, context, baseURL }) => {
		await signIn(context, baseURL, 'badrule-1');
		await open(page, '/calendars/1/filter');
		await page.getByRole('button', { name: en.filter.saveRules }).click();
		await expect(rule(page, 2).getByRole('alert')).toHaveText(en.reasons.invalid_rules);
		await expect(rule(page, 1).getByRole('alert')).toHaveCount(0);
		const edge = (n: number) => rule(page, n).evaluate((el) => getComputedStyle(el).boxShadow);
		expect(await edge(2)).toContain('2px');
		expect(await edge(1)).not.toContain('2px');
	});
});

test.describe('fields after a save (017)', () => {
	const form = (page: Page, action: string) => page.locator(`main form[action="?/${action}"]`);
	/** What a form shows: the value of each field, and whether a box or radio is on. */
	const fields = (page: Page, action: string) =>
		form(page, action).evaluate((el) =>
			[...(el as HTMLFormElement).elements]
				.filter((f) => f instanceof HTMLInputElement || f instanceof HTMLSelectElement || f instanceof HTMLTextAreaElement)
				.map((f) => (f instanceof HTMLInputElement && ['checkbox', 'radio'].includes(f.type) ? `${f.name} ${f.value} ${f.checked}` : `${f.name} ${f.value}`))
		);
	const submit = async (page: Page, action: string) => {
		const answered = page.waitForResponse((r) => r.request().method() === 'POST' && r.url().endsWith(`?/${action}`));
		const button = form(page, action).locator('button:not([type="button"])');
		await button.click();
		const sent = (await answered).request().postData();
		await expect(button).toBeEnabled();
		return sent;
	};

	const edits: [path: string, action: string, change: (page: Page) => Promise<unknown>][] = [
		['/calendars/1/notifications', 'save', (page) => page.locator('#label').fill('My class')],
		['/settings/preferences', 'save', (page) => page.locator('#timeZone').selectOption('Europe/Amsterdam')],
		['/presets/1', 'save', (page) => page.getByLabel(en.presets.name, { exact: true }).fill('Renamed')],
		['/admin/presets/2', 'save', (page) => page.getByLabel(en.presets.name, { exact: true }).fill('Renamed')],
		['/calendars/1/filter', 'saveRules', (page) => page.getByLabel(en.rules.editor.nameContains).fill('Geography')],
		['/calendars/1/filter', 'applyPreset', (page) => page.locator('#presetId').selectOption('2')],
		['/admin/sign-up', 'saveSettings', (page) => page.locator('#domains').fill('example.org')]
	];
	for (const [path, action, change] of edits) {
		test(`${path} ${action}: stay as saved, and a second save sends the same (US1)`, async ({ page, context, baseURL }) => {
			await signIn(context, baseURL);
			await open(page, path);
			await change(page);
			const before = await fields(page, action);
			const first = await submit(page, action);
			expect(await fields(page, action)).toEqual(before);
			expect(await submit(page, action)).toBe(first);
		});
	}

	test('a form that adds something and a password are emptied (FR-004)', async ({ page, context, baseURL }) => {
		await signIn(context, baseURL);
		await open(page, '/notifications');
		const target = form(page, 'add').locator('[name="target"]');
		await target.fill('new@example.com');
		await submit(page, 'add');
		await expect(target).toHaveValue('');

		await open(page, '/settings/security');
		await page.locator('#password').fill('a new long password');
		await submit(page, 'setPassword');
		await expect(page.locator('#password')).toHaveValue('');
	});

	for (const kind of ['named', 'shareable']) {
		test(`the invite form starts again after a ${kind} invite (US2)`, async ({ page, context, baseURL }) => {
			await signIn(context, baseURL);
			await open(page, '/admin/sign-up');
			const fresh = await fields(page, 'createInvite');
			const invite = form(page, 'createInvite');
			await invite.locator(`input[name="kind"][value="${kind}"]`).check();
			if (kind === 'named') {
				await page.locator('#invite-email').fill('new@example.com');
				await invite.locator('[name="grantsAdmin"]').check();
			}
			await page.locator('#valid-days').fill('3');
			await page.locator('#invite-language').selectOption('nl');
			await submit(page, 'createInvite');
			expect(await fields(page, 'createInvite')).toEqual(fresh);
		});
	}

	test('Enter in the invite form leaves keyboard focus in the form (US2)', async ({ page, context, baseURL }) => {
		await signIn(context, baseURL);
		await open(page, '/admin/sign-up');
		const email = page.locator('#invite-email');
		await email.fill('new@example.com');
		await email.press('Enter');
		await expect(email).toHaveValue('');
		await expect(email).toBeFocused();
	});
});
