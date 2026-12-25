// Notifications on this device (019). The browser holds the subscription; the server ties it to the session.

const worker = '/push-worker.js';
const route = '/notifications/device';

/** This browser's subscription, if it has one. */
export async function subscription(): Promise<PushSubscription | null> {
	if (!('serviceWorker' in navigator) || !('PushManager' in window)) return null;
	try {
		return (await (await navigator.serviceWorker.getRegistration('/'))?.pushManager.getSubscription()) ?? null;
	} catch {
		return null;
	}
}

/** Whether notifications sent with this public key reach this browser: a new operator key makes old subscriptions useless. */
export async function works(publicKey: string): Promise<boolean> {
	const s = Notification.permission === 'granted' ? await subscription() : null;
	return s !== null && base64url(s.options.applicationServerKey) === publicKey;
}

/** As the server writes its key: base64url without padding. */
const base64url = (key: ArrayBuffer | null) =>
	btoa(String.fromCharCode(...new Uint8Array(key ?? new ArrayBuffer(0)))).replaceAll('+', '-').replaceAll('/', '_').replaceAll('=', '');

export type TurnedOn = 'on' | 'refused' | 'unanswered' | { message: string | null };

/** Call this straight from a tap: an iPhone shows its question only then, so nothing may be awaited before it. */
export async function turnOn(publicKey: string): Promise<TurnedOn> {
	const permission = await Notification.requestPermission();
	if (permission !== 'granted') return permission === 'denied' ? 'refused' : 'unanswered';
	try {
		await navigator.serviceWorker.register(worker);
		const { pushManager } = await navigator.serviceWorker.ready;
		// An old subscription can have another key, which the browser refuses to replace.
		if (!(await works(publicKey))) await (await pushManager.getSubscription())?.unsubscribe();
		const s = await pushManager.subscribe({ userVisibleOnly: true, applicationServerKey: publicKey });
		const answer = await send('on', s);
		if (answer?.ok) return 'on';
		await s.unsubscribe();
		return { message: answer?.message ?? null };
	} catch {
		return { message: null };
	}
}

/**
 * Tells the server which session uses this browser's subscription (research R4). True when it is a device of this
 * account; a device that was removed elsewhere stays removed.
 */
export async function link(): Promise<boolean> {
	const s = await subscription();
	return s !== null && (await send('link', s))?.linked === true;
}

/** Ends the subscription in the browser. Never blocks what comes after it for long. */
export async function cancel(): Promise<void> {
	const ended = subscription().then((s) => s?.unsubscribe());
	await Promise.race([ended.catch(() => {}), new Promise((done) => setTimeout(done, 2000))]);
}

/** For a sign-out form: ends the subscription first, then signs out (FR-017). The server removes the device either way. */
export function cancelFirst(event: SubmitEvent) {
	if (!('Notification' in window) || Notification.permission !== 'granted') return;
	event.preventDefault();
	const form = event.currentTarget as HTMLFormElement;
	void cancel().then(() => form.submit());
}

type Answer = { ok?: boolean; linked?: boolean; message?: string };

async function send(action: 'on' | 'link', s: PushSubscription): Promise<Answer | null> {
	const { endpoint, keys } = s.toJSON();
	try {
		const response = await fetch(route, {
			method: 'POST',
			headers: { 'content-type': 'application/json' },
			body: JSON.stringify({ action, endpoint, p256dh: keys?.p256dh, auth: keys?.auth })
		});
		return await response.json();
	} catch {
		return null; // Offline, or signed out meanwhile: then the answer is the sign-in page.
	}
}
