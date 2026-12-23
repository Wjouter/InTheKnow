import { defineEnvVars } from '@sveltejs/kit/env';

/** The settings the app reads itself, from `$app/env/private`. Without API_URL it uses a local API (lib/server/api.ts). */
export const variables = defineEnvVars({ API_URL: { schema: (value) => value } });
