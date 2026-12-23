import { fail, redirect } from '@sveltejs/kit';
import { api } from '#lib/server/api.ts';
import { refuse } from '#lib/server/actions.ts';
import { calendarId } from '#lib/server/calendar.ts';
import type { Refusal } from '#lib/refusal.ts';

export const actions = {
	remove: async (event) => {
		const r = await api(event, 'DELETE', `/api/me/calendars/${calendarId(event)}`);
		if (!r.ok) {
			if (r.status !== 404) return refuse(event, r);
			const { t, me } = event.locals;
			return fail(404, { reason: 'notInAccount', message: t.errors.notInAccount(me?.email ?? '') } satisfies Refusal);
		}
		redirect(303, '/calendars');
	}
};
