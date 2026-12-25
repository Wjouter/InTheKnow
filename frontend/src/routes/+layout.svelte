<script lang="ts">
	import '@fontsource/lato/400.css';
	import '@fontsource/lato/700.css';
	import '@fontsource/lato/900.css';
	import '@fontsource/jetbrains-mono/600.css';
	import '#lib/styles/tokens.css';
	import '#lib/styles/base.css';
	import AppHint from '#lib/components/AppHint.svelte';
	import Header from '#lib/components/Header.svelte';
	import PhoneNav from '#lib/components/PhoneNav.svelte';
	import Button from '#lib/components/Button.svelte';
	import Toast from '#lib/components/Toast.svelte';
	import { goto, refreshAll } from '$app/navigation';
	import { onMount } from 'svelte';
	import { page } from '$app/state';
	import { dicts } from '#lib/i18n/index.ts';
	import { listenForInstall } from '#lib/install.svelte.ts';
	import { link } from '#lib/push.ts';

	let { data, children } = $props();
	const t = $derived(dicts[data.lang]);
	// Svelte sets document.title from <svelte:head> only when the value changes, and pages set their own. So this reruns
	// only when the unavailable view comes or goes, not on every navigation.
	const unavailable = $derived(Boolean(data.unavailable));
	const release = __VERSION__ === 'dev' ? '' : `/releases/tag/v${__VERSION__}`;

	// The chosen theme (011 research R5): <html data-theme> follows the page data, which another tab's change reloads.
	$effect(() => {
		document.documentElement.dataset.theme = data.theme ?? '';
	});
	onMount(() => {
		if (typeof BroadcastChannel === 'undefined') return;
		const channel = new BroadcastChannel('itk_theme');
		channel.onmessage = () => refreshAll();
		return () => channel.close();
	});

	onMount(listenForInstall);

	// Once per page load and after each sign-in: this browser's notifications belong to the session in use, or end when
	// they were another account's (019 research R4).
	const account = $derived(data.me?.email);
	$effect(() => {
		if (!account) return;
		void link().then((linked) => {
			// The list of devices was loaded before the link, so it may not know yet which one this is.
			if (linked && location.pathname === '/notifications') void refreshAll();
		});
	});

	// A notice handed over by a redirecting action (enhance.svelte.ts). Taken once and cleared from the history entry,
	// so Back doesn't show it again; a new object each time, so the same text twice shows twice.
	let notice = $state<{ text: string } | null>(null);
	$effect(() => {
		if (!page.state.notice) return;
		notice = { text: page.state.notice };
		goto('', { shallow: true, replace: true, state: {} });
	});
</script>

<svelte:head><title>{unavailable ? `${t.errors.unavailableTitle} · InTheKnow` : 'InTheKnow'}</title></svelte:head>

<Header />
<main class={{ 'with-phone-nav': data.me }}>
	{#if data.unavailable}
		<div class="wrap stack">
			<h1>{t.errors.unavailableTitle}</h1>
			<p>{t.errors.unavailable}</p>
			<!-- A full load: a client-side visit to the same address reruns no load. -->
			<div data-sveltekit-reload><Button href={page.url.pathname + page.url.search}>{t.errors.tryAgain}</Button></div>
		</div>
	{:else}
		{#if data.me}{#key data.me.email}<AppHint />{/key}{/if}
		{@render children()}
	{/if}
	<footer>
		<a href="https://github.com/Wjouter/InTheKnow{release}">InTheKnow {__VERSION__}</a>
		<span aria-hidden="true">·</span>
		<a href="/about">{t.about.link}</a>
	</footer>
</main>
{#if data.me}<PhoneNav />{/if}
{#key notice}<Toast message={notice?.text} />{/key}

<style>
	main.with-phone-nav {
		padding-bottom: var(--tabbar-h);
	}
	h1 {
		font: var(--type-h3);
	}
	footer {
		display: flex;
		justify-content: center;
		gap: var(--space-2);
		padding: var(--space-4);
		border-top: 1px solid var(--border-subtle);
		font: var(--type-small);
		color: var(--text-muted);
	}
	footer a {
		color: inherit;
	}
	@media (min-width: 768px) {
		main.with-phone-nav {
			padding-bottom: 0;
		}
	}
</style>
