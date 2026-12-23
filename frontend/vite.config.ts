import adapter from '@sveltejs/adapter-node';
import { sveltekit } from '@sveltejs/kit/vite';
import { loadEnv } from 'vite';
import { defineConfig } from 'vitest/config';

const botCheckScripts: `https://${string}.${string}`[] = [
	'https://challenges.cloudflare.com',
	'https://www.google.com',
	'https://www.gstatic.com'
];

export default defineConfig(({ mode }) => ({
	plugins: [
		sveltekit({
			adapter: adapter(),
			// research R16. Kit adds the nonce for its own inline scripts.
			csp: {
				mode: 'auto',
				directives: {
					'default-src': ['self'],
					'script-src': ['self', ...botCheckScripts],
					'frame-src': ['https://challenges.cloudflare.com', 'https://www.google.com'],
					'style-src': ['self', 'unsafe-inline'],
					'img-src': ['self', 'data:'],
					'font-src': ['self'],
					'connect-src': ['self'],
					'form-action': ['self'],
					'frame-ancestors': ['none'],
					'base-uri': ['none'],
					'object-src': ['none']
				}
			},
			// Kit's Origin check would refuse our own form posts: no-referrer makes browsers send `Origin: null`.
			// hooks.server.ts checks Sec-Fetch-Site instead (research R4).
			csrf: { trustedOrigins: ['*'] }
		})
	],
	// Fonts stay separate files: `font-src 'self'` blocks fonts inside the stylesheet (015 research R3).
	build: { assetsInlineLimit: (file) => (file.includes('.woff') ? false : undefined) },
	define: { __VERSION__: JSON.stringify(loadEnv(mode, '.', 'INTHEKNOW_').INTHEKNOW_VERSION || 'dev') },
	test: {
		environment: 'node',
		include: ['src/**/*.test.ts'],
		// theme.test.ts reads the token file as text (?raw), which Vitest empties unless CSS is processed.
		css: { include: [/tokens\.css/] }
	}
}));
