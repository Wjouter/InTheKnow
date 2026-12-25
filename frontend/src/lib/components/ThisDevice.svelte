<script lang="ts">
	import { onMount } from 'svelte';
	import { refreshAll } from '$app/navigation';
	import AppSteps from './AppSteps.svelte';
	import Button from './Button.svelte';
	import { dismiss, thisDevice, type Device } from '#lib/device.ts';
	import type { Dict } from '#lib/i18n/index.ts';
	import { turnOn, works, type TurnedOn } from '#lib/push.ts';

	// What applies to the device in use (019 contracts/device.md § Notifications page).
	type Props = { t: Dict; publicKey: string; /** This device is in the list and not failing. */ listed: boolean; emailToo: boolean };
	let { t, publicKey, listed, emailToo }: Props = $props();
	const w = $derived(t.devices);

	let device = $state.raw<Device | null>(null); // known only in the browser
	let permission = $state<NotificationPermission>('default');
	let working = $state(false);
	let pending = $state(false);
	let result = $state.raw<TurnedOn | null>(null);

	async function look() {
		device = thisDevice();
		if (device.push !== 'ask') return;
		permission = Notification.permission;
		working = await works(publicKey);
	}
	onMount(() => {
		void look();
		// Coming back from the settings of the phone.
		const again = () => document.visibilityState === 'visible' && void look();
		document.addEventListener('visibilitychange', again);
		return () => document.removeEventListener('visibilitychange', again);
	});

	const on = $derived(listed && working);

	async function start() {
		const answer = turnOn(publicKey); // Nothing before this: an iPhone wants it straight from the tap.
		pending = true;
		result = await answer;
		if (result === 'on') {
			dismiss('itk_push_hint');
			await refreshAll();
		}
		await look();
		pending = false;
	}
</script>

{#if device}
	<div class="section">
		<h3>{w.onThisDevice}</h3>
		{#if device.push === 'homeScreen'}
			<p>{w.homeScreenFirst}</p>
			<AppSteps {t} kind={device.kind} parts={['home', 'on']} />
		{:else if device.push !== 'ask'}
			<p class="notice">{t.app.reasons[device.push]}</p>
		{:else if permission === 'denied'}
			<p class="notice warning" role="status">{w.refused}</p>
			<AppSteps {t} kind={device.kind} parts={['again']} />
		{:else if on}
			<p class="notice success" role="status">{w.on}{#if emailToo} {w.emailToo}{/if}</p>
		{:else}
			{#if result === 'unanswered'}
				<p class="notice" role="status">{w.unanswered}</p>
			{:else if result && typeof result === 'object'}
				<p class="notice error" role="alert">{result.message ?? w.failed}</p>
			{/if}
			<div><Button type="button" disabled={pending} onclick={start}>{pending ? w.turningOn : w.turnOn}</Button></div>
		{/if}
	</div>
{/if}

<style>
	h3 {
		font: var(--type-h4);
	}
</style>
