// Chrome and Samsung Internet offer to install the app with an event, once per page load (019 research R10). Keeping it
// stops the browser's own banner and lets the guide offer a button (FR-030).

type InstallEvent = Event & { prompt(): Promise<{ outcome: 'accepted' | 'dismissed' }> };

let offer = $state.raw<InstallEvent | null>(null);

export const install = {
	get available() {
		return offer !== null;
	},
	/** Shows the browser's question. True when the student agreed. */
	async ask(): Promise<boolean> {
		const event = offer;
		offer = null; // The browser accepts it only once.
		return (await event?.prompt())?.outcome === 'accepted';
	}
};

/** Listens from the first page on, because the event comes soon after it. */
export function listenForInstall(): () => void {
	const keep = (event: Event) => {
		event.preventDefault();
		offer = event as InstallEvent;
	};
	addEventListener('beforeinstallprompt', keep);
	return () => removeEventListener('beforeinstallprompt', keep);
}
