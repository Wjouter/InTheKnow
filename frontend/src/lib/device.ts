// What the device in use can do (019 research R11). Not sure counts as able: only a known "no" hides something.

export type Kind = 'apple' | 'android' | 'computer';
/** Why something is known not to work: iOS is too old, the page is inside another app, or the browser lacks it. */
export type Reason = 'iosTooOld' | 'insideApp' | 'browser';
export type Device = {
	kind: Kind;
	/** `installed`: this page is open from the Home Screen. */
	app: 'installed' | 'possible' | Reason;
	/** `homeScreen`: only after setting up the app. `ask`: the browser has the functions, so ask for permission. */
	push: 'ask' | 'homeScreen' | Reason;
};
export type Browser = {
	userAgent: string;
	touchPoints: number;
	/** The main way to point is a finger, not a mouse. */
	coarse: boolean;
	standalone: boolean;
	/** The browser has every function that notifications need. */
	push: boolean;
};

/** Browsers inside other apps, which can neither add to the Home Screen nor notify. */
const inside = /\bwv\)|FBA[NV]\/|Instagram|LinkedInApp|Snapchat|musical_ly|BytedanceWebview|Line\//;

export function detect(b: Browser): Device {
	const ua = b.userAgent;
	const push = b.push ? 'ask' : 'browser';
	// An iPad describes itself as a Mac, but no Mac has a touch screen.
	if (/iPhone|iPad|iPod/.test(ua) || (ua.includes('Macintosh') && b.touchPoints > 1)) {
		const version = /(?:iPhone OS|CPU OS) (\d+)[_.](\d+)/.exec(ua) ?? /Version\/(\d+)\.(\d+)/.exec(ua);
		const tooOld = version !== null && (+version[1] < 16 || (+version[1] === 16 && +version[2] < 4));
		if (b.standalone) return { kind: 'apple', app: 'installed', push: tooOld ? 'iosTooOld' : push };
		if (tooOld) return { kind: 'apple', app: 'iosTooOld', push: 'iosTooOld' };
		// Every real browser on iOS names Safari; a page inside another app usually doesn't.
		if (inside.test(ua) || !ua.includes('Safari/')) return { kind: 'apple', app: 'insideApp', push: 'insideApp' };
		return { kind: 'apple', app: 'possible', push: 'homeScreen' };
	}
	// Large Android tablets describe themselves as a Linux computer. Any other phone gets the Android steps.
	if (/Android|Mobi/.test(ua) || (/X11; Linux/.test(ua) && b.touchPoints > 1 && b.coarse)) {
		if (b.standalone) return { kind: 'android', app: 'installed', push };
		if (inside.test(ua)) return { kind: 'android', app: 'insideApp', push: 'insideApp' };
		return { kind: 'android', app: 'possible', push };
	}
	return { kind: 'computer', app: b.standalone ? 'installed' : 'possible', push };
}

/** In the browser only. */
export const thisDevice = (): Device =>
	detect({
		userAgent: navigator.userAgent,
		touchPoints: navigator.maxTouchPoints,
		coarse: matchMedia('(pointer: coarse)').matches,
		standalone: matchMedia('(display-mode: standalone)').matches || 'standalone' in navigator && navigator.standalone === true,
		push: 'serviceWorker' in navigator && 'PushManager' in window && 'Notification' in window
	});

// Hints dismissed on this device (FR-028). A browser that refuses storage shows them again.
export type Hint = 'itk_app_hint' | 'itk_push_hint';
export function isDismissed(hint: Hint): boolean {
	try {
		return localStorage.getItem(hint) !== null;
	} catch {
		return false;
	}
}
export function dismiss(hint: Hint) {
	try {
		localStorage.setItem(hint, '1');
	} catch {
		// Nothing to do: it is only a preference.
	}
}
