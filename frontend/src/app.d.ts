import type { Dict, Lang } from '#lib/i18n/index.ts';
import type { Theme } from '#lib/theme.ts';

declare global {
	/** The release version (vite.config.ts), "dev" outside a release build. */
	const __VERSION__: string;

	type Me = {
		email: string;
		role: 'user' | 'admin';
		language: Lang;
		twoFactor: boolean;
		recoveryCodesLeft: number;
		hasPassword: boolean;
		pendingEmail: string | null;
		homePage: 'changes' | 'combined';
	};

	namespace App {
		interface Locals {
			token: string | null;
			me: Me | null;
			tz: string;
			lang: Lang;
			t: Dict;
			/** The theme chosen on this device, or null for "same as this device" (011). */
			theme: Theme | null;
			unavailable: boolean;
		}
		// From the root layout. Dictionaries hold functions, so pages look them up as dicts[page.data.lang].
		interface PageData {
			lang: Lang;
			me: Me | null;
			theme: Theme | null;
		}
		// A notice for the next page, handed over by an action that redirects there (a removal). `history` is the card
		// over the feed (010 research R8): the data of /changes/{id}; `historyAll` the toggle set inside a history.
		interface PageState {
			notice?: string;
			history?: { history: import('#lib/history.ts').HistoryPage; openedId: number; all: boolean | null };
			historyAll?: boolean;
		}
		interface Error {
			message: string;
			kind?: 'locked' | 'notAllowed' | 'notInAccount' | 'unavailable' | 'notFound';
			email?: string;
		}
	}
}

export {};
