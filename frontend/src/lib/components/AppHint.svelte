<script lang="ts">
	import X from '@lucide/svelte/icons/x';
	import { onMount } from 'svelte';
	import { page } from '$app/state';
	import { dismiss, isDismissed, thisDevice, type Hint } from '#lib/device.ts';
	import { dicts } from '#lib/i18n/index.ts';
	import { subscription } from '#lib/push.ts';

	// At most one hint, in the page above its content (019 FR-027, FR-028, FR-032).
	const pages = ['/', '/changes', '/calendars'];
	const w = $derived(dicts[page.data.lang].app.hints);

	let hint = $state<Hint | null>(null);
	let dismissedOn = $state<string | null>(null);

	onMount(async () => {
		const device = thisDevice();
		if (device.kind === 'computer') return;
		if (device.app === 'possible') {
			if (!isDismissed('itk_app_hint')) hint = 'itk_app_hint';
		} else if (device.app === 'installed' && device.push === 'ask' && Notification.permission !== 'denied' && !isDismissed('itk_push_hint')) {
			// A subscription that is no device of this account was removed by the student, so that is no reason either.
			if (await subscription()) return;
			const { publicKey } = await fetch('/notifications/device').then((r) => r.json()).catch(() => ({}));
			if (publicKey) hint = 'itk_push_hint';
		}
	});

	const path = $derived(page.url.pathname);
	const dismissed = $derived(dismissedOn === path);
	// Looked up again on every page: turning on, on another page, dismisses it too.
	const show = $derived(hint !== null && pages.includes(path) && (dismissed || !isDismissed(hint)));

	function close() {
		dismiss(hint!);
		dismissedOn = path;
	}
</script>

{#if show}
	<aside class="app-hint" aria-label={w.label}>
		{#if dismissed}
			<p role="status">{w.later}</p>
		{:else}
			<p>
				{#if hint === 'itk_app_hint'}{w.app} <a href="/settings/app">{w.appLink}</a>{:else}{w.push} <a href="/notifications">{w.pushLink}</a>{/if}
			</p>
			<button type="button" onclick={close} aria-label={w.dismiss}><X size={20} aria-hidden="true" /></button>
		{/if}
	</aside>
{/if}

<style>
	aside {
		display: flex;
		align-items: center;
		gap: var(--space-2);
		padding: var(--space-1) var(--space-2) var(--space-1) var(--space-4);
		min-height: var(--hit-min);
		background: var(--status-info-soft);
		border-bottom: 1px solid var(--border-subtle);
		font: var(--type-small);
	}
	p {
		flex: 1;
	}
	button {
		display: inline-flex;
		align-items: center;
		justify-content: center;
		flex: none;
		width: var(--hit-min);
		height: var(--hit-min);
		padding: 0;
		border: 0;
		background: transparent;
		color: var(--text-strong);
		cursor: pointer;
		border-radius: var(--radius-md);
	}
</style>
