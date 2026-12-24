import { beforeEach, describe, expect, it, vi } from 'vitest';
import { fakeEvent } from '#lib/server/fake.ts';
import * as apiModule from '#lib/server/api.ts';
import { actions } from './+page.server';

vi.mock('#lib/server/api.ts', async (orig) => ({ ...(await orig<typeof apiModule>()), api: vi.fn() }));
const api = vi.mocked(apiModule.api);

beforeEach(() => {
	vi.clearAllMocks();
	api.mockResolvedValue({ ok: true, status: 204, data: undefined });
});

const form = { homePage: 'changes', language: 'en', timeZone: '' };
const save = async (extra: Record<string, string>, cookies: Record<string, string> = {}) => {
	const f = fakeEvent({ url: '/settings/preferences?/save', form: { ...form, ...extra }, cookies });
	await actions.save(f.event as never);
	return f;
};

// The theme on Save, the no-script path (011 FR-020, FR-021, SC-008).
describe('preferences save: theme', () => {
	it('stores dark and renders the page in it', async () => {
		const { set, event } = await save({ theme: 'dark' });
		expect(set.itk_theme.value).toBe('dark');
		expect(event.locals.theme).toBe('dark');
	});

	it('deletes the cookie for "same as this device"', async () => {
		const { deleted, event } = await save({ theme: 'device' }, { itk_theme: 'dark' });
		expect(deleted.itk_theme).toEqual({ path: '/' });
		expect(event.locals.theme).toBeNull();
	});

	it('changes nothing without a theme field', async () => {
		const { set, deleted, event } = await save({});
		expect(set.itk_theme).toBeUndefined();
		expect(deleted.itk_theme).toBeUndefined();
		expect(event.locals.theme).toBeNull();
	});

	it('never sends the theme to the API', async () => {
		await save({ theme: 'dark' });
		expect(api).toHaveBeenCalledTimes(2);
		for (const call of api.mock.calls) expect(JSON.stringify(call[3])).not.toContain('dark');
	});

	it('keeps the theme when the API save fails', async () => {
		api.mockResolvedValue({ ok: false, status: 503, reason: 'unavailable', extra: {} });
		const { set } = await save({ theme: 'light' });
		expect(set.itk_theme.value).toBe('light');
	});
});

// The account's email theme (012 research R7): sent to the API, never mixed up with this device's web theme.
describe('preferences save: email theme', () => {
	it('sends emailTheme with language and time zone', async () => {
		await save({ emailTheme: 'dark' });
		expect(api).toHaveBeenCalledWith(expect.anything(), 'PUT', '/api/me/notification-settings', {
			language: 'en',
			timeZone: null,
			emailTheme: 'dark'
		});
	});

	it('leaves the itk_theme cookie alone when only the email theme changes', async () => {
		const { set, deleted, event } = await save({ emailTheme: 'light' }, { itk_theme: 'dark' });
		expect(set.itk_theme).toBeUndefined();
		expect(deleted.itk_theme).toBeUndefined();
		expect(event.locals.theme).toBeNull();
	});

	it('keeps the two themes apart when both are sent', async () => {
		const { set } = await save({ theme: 'light', emailTheme: 'dark' });
		expect(set.itk_theme.value).toBe('light');
		const body = api.mock.calls.find((c) => c[2] === '/api/me/notification-settings')![3];
		expect(body).toEqual({ language: 'en', timeZone: null, emailTheme: 'dark' });
	});

	it('shows invalid_email_theme as the form error and keeps the choice', async () => {
		api.mockImplementation(async (_e, _m, path) =>
			path === '/api/me/notification-settings'
				? { ok: false, status: 400, reason: 'invalid_email_theme', extra: {} }
				: { ok: true, status: 204, data: undefined }
		);
		const event = fakeEvent({ url: '/settings/preferences?/save', form: { ...form, emailTheme: 'blue' } }).event;
		const result = (await actions.save(event as never)) as { status: number; data: { reason: string; values: Record<string, string> } };
		expect(result.status).toBe(400);
		expect(result.data.reason).toBe('invalid_email_theme');
		expect(result.data.values.emailTheme).toBe('blue');
	});
});
