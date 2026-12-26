import { json, type RequestEvent } from '@sveltejs/kit';
import { reasonMessage } from '#lib/codes.ts';
import { api } from '#lib/server/api.ts';

// Called with fetch, because only a script can subscribe the browser (019 contracts/device.md). The API checks the values.

/** The public key to subscribe with, or null when devices aren't available: for the hint in the app (FR-032). */
export const GET = async (event) => json({ publicKey: await publicKey(event) });

export const POST = async (event) => {
	const { t } = event.locals;
	const body = await event.request.json().catch(() => null);
	const { action, endpoint, p256dh, auth } = body ?? {};
	const path = action === 'link' ? '/api/me/devices/link' : '/api/me/devices';
	const r = await api<{ linked?: boolean }>(event, 'POST', path, { endpoint, p256dh, auth }, { on401: 'return' });
	if (r.ok) return json({ ok: true, linked: r.data.linked === true });
	const message = r.reason === 'channel_limit' ? t.devices.limit : reasonMessage(r.reason, t);
	return json({ ok: false, message }, { status: r.status });
};

async function publicKey(event: RequestEvent): Promise<string | null> {
	const r = await api<{ items: { type: string; publicKey?: string }[] }>(event, 'GET', '/api/me/channel-types', undefined, { on401: 'return' });
	return (r.ok && r.data.items.find((x) => x.type === 'web-push')?.publicKey) || null;
}
