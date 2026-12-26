// Shows a notification for every message and opens its page on a tap (specs/019-web-push-notifications/contracts/device.md).
// Served as it is, without a build step. It handles no page requests.

self.addEventListener('install', () => self.skipWaiting());
// Only a page this worker controls can be sent to another address by a tap.
self.addEventListener('activate', (event) => event.waitUntil(self.clients.claim()));

self.addEventListener('push', (event) => {
	let message = {};
	try {
		message = event.data.json();
	} catch {
		// Unreadable: a notification still has to show, or the browser may withdraw the permission (FR-010).
	}
	event.waitUntil(
		self.registration.showNotification(message.title || 'InTheKnow', {
			body: message.body,
			lang: message.lang,
			icon: '/icon-192.png',
			badge: '/badge-96.png',
			data: { path: message.path }
		})
	);
});

self.addEventListener('notificationclick', (event) => {
	event.notification.close();
	const path = event.notification.data?.path;
	// Only a path of this site: one slash, not two and not a backslash.
	event.waitUntil(open(typeof path === 'string' && /^\/(?![/\\])/.test(path) ? path : '/'));
});

async function open(path) {
	const [window] = await self.clients.matchAll({ type: 'window', includeUncontrolled: true });
	if (window) {
		try {
			await window.focus();
			await window.navigate(path);
			return;
		} catch {
			// Not possible for this window: open a new one.
		}
	}
	await self.clients.openWindow(path);
}
