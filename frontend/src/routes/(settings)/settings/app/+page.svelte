<script lang="ts">
	import { onMount } from 'svelte';
	import AppSteps from '#lib/components/AppSteps.svelte';
	import Button from '#lib/components/Button.svelte';
	import { dismiss, thisDevice, type Device, type Kind } from '#lib/device.ts';
	import { dicts } from '#lib/i18n/index.ts';
	import { install } from '#lib/install.svelte.ts';

	let { data } = $props();
	const t = $derived(dicts[data.lang]);
	const w = $derived(t.app);

	// Only the browser knows the device. Until then, and without script, all kinds are there, folded.
	let device = $state.raw<Device | null>(null);
	onMount(() => {
		device = thisDevice();
	});
	const others = $derived((['apple', 'android', 'computer'] as Kind[]).filter((k) => k !== device?.kind));

	let result = $state<'installed' | 'failed' | null>(null);
	async function ask() {
		try {
			if (!(await install.ask())) return;
			result = 'installed';
			dismiss('itk_app_hint');
		} catch {
			result = 'failed';
		}
	}
</script>

<svelte:head><title>{w.title} · InTheKnow</title></svelte:head>

<div class="stack">
	<h2>{w.title}</h2>
	<p>{w.intro}</p>
	{#if device}
		<section class="section">
			<h3>{w.kinds[device.kind]} <span class="muted">({w.thisDevice})</span></h3>
			{#if device.app === 'installed'}
				<p class="notice success">{w.installed}</p>
			{:else if device.app !== 'possible'}
				<p class="notice">{w.reasons[device.app]}</p>
			{:else if result === 'installed'}
				<p class="notice success" role="status">{w.added}</p>
			{:else if result === 'failed'}
				<p class="notice" role="status">{w.failed}</p>
			{:else if install.available}
				<div><Button type="button" onclick={ask}>{w.install}</Button></div>
			{/if}
			<AppSteps {t} kind={device.kind} parts={device.app === 'installed' ? ['on', 'again'] : undefined} />
			<p><a href="/notifications">{w.toNotifications}</a></p>
		</section>
	{/if}
	{#each others as kind (kind)}
		<details class="section">
			<summary>{w.kinds[kind]}</summary>
			<div class="stack"><AppSteps {t} {kind} /></div>
		</details>
	{/each}
</div>

<style>
	h2 {
		font: var(--type-h3);
	}
	h3 {
		font: var(--type-h4);
	}
	details {
		display: block;
	}
	summary {
		font: var(--type-h4);
		color: var(--text-strong);
		cursor: pointer;
		min-height: var(--hit-min);
		align-content: center;
	}
	details .stack {
		margin-top: var(--space-4);
	}
</style>
