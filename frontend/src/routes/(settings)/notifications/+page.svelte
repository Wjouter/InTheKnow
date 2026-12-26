<script lang="ts">
	import { enhance } from '$app/forms';
	import Badge from '#lib/components/Badge.svelte';
	import Button from '#lib/components/Button.svelte';
	import ConfirmAction from '#lib/components/ConfirmAction.svelte';
	import Field from '#lib/components/Field.svelte';
	import ThisDevice from '#lib/components/ThisDevice.svelte';
	import Toast from '#lib/components/Toast.svelte';
	import { dismiss } from '#lib/device.ts';
	import { submitter } from '#lib/enhance.svelte.ts';
	import { dicts } from '#lib/i18n/index.ts';
	import { cancel } from '#lib/push.ts';
	import { refusal } from '#lib/refusal.ts';

	let { data, form } = $props();
	const t = $derived(dicts[data.lang]);
	const w = $derived(t.channels);
	const s = submitter();
	// Removing the device in use also ends its subscription, and the hint to turn it on stays away (019 FR-032).
	const own = submitter({
		onResult: (result) => {
			if (result.type !== 'success') return;
			dismiss('itk_push_hint');
			void cancel();
		}
	});
	const r = $derived(refusal(form));
	const done = $derived(form && 'done' in form ? (form.done as keyof typeof w.done) : null);
	type Row = (typeof data.devices)[number];
	type Words = Pick<typeof w, 'lastMessage' | 'removeTitle' | 'removeBody'>;
	const tones = { awaitingConfirmation: 'blue', active: 'green', paused: 'neutral', unsubscribed: 'neutral', failing: 'red' } as const;
</script>

<svelte:head><title>{t.settings.notifications} · InTheKnow</title></svelte:head>

{#snippet row(c: Row, words: Words)}
		<li class="section">
			<div class="head">
				<span class="target">{c.target}</span>
				<Badge tone={tones[c.status]}>{w.status[c.status]}</Badge>
				{#if c.current}<Badge tone="magenta">{t.devices.thisDevice}</Badge>{/if}
				{#if c.accountAddress}<Badge tone="magenta">{w.accountAddress}</Badge>{/if}
			</div>
			{#if c.failure}<p>{c.failure}</p>{/if}
			{#if c.lastMessage}<p class="muted">{words.lastMessage(c.lastMessage)}</p>{/if}
			<div class="row">
				{#each c.actions.filter((a) => a !== 'remove') as action (action)}
					<form method="POST" action="?/{action}" {@attach enhance(s.enhance)}>
						<input type="hidden" name="channelId" value={String(c.id)} />
						<Button size="sm" variant="secondary" disabled={s.pending}>{w.actions[action]}</Button>
					</form>
				{/each}
				{#if !c.accountAddress}
				<ConfirmAction
					label={w.actions.remove}
					title={words.removeTitle}
					confirm={w.removeConfirm}
					action="?/remove"
					fields={{ channelId: String(c.id) }}
					enhanceWith={c.current ? own.enhance : s.enhance}
					pending={s.pending || own.pending}
					variant="ghost"
					size="sm"
				>
					<p>{words.removeBody(c.target)}</p>
				</ConfirmAction>
				{/if}
			</div>
		</li>
{/snippet}

<div class="stack">
	{#if r && r.values?.form !== 'add'}<p class="notice error" role="alert">{r.message}</p>{/if}

	<h2>{t.devices.title}</h2>
	{#if data.publicKey}
		<p>{t.devices.intro}</p>
		<ThisDevice {t} publicKey={data.publicKey} listed={data.devices.some((c) => c.current && c.status !== 'failing')} emailToo={data.addresses.some((c) => c.status === 'active')} />
	{:else}
		<p class="notice">{t.devices.unavailable}</p>
	{/if}
	{#if data.devices.length > 0}
		<ul class="channels">
			{#each data.devices as c (c.id)}{@render row(c, t.devices)}{/each}
		</ul>
	{:else if data.publicKey}
		<p class="muted">{t.devices.none}</p>
	{/if}
	{#if data.publicKey}<p><a href="/settings/app">{t.devices.guide}</a></p>{/if}

	<h2>{w.title}</h2>
	<p>{w.intro}</p>
	{#if done === 'added'}<p class="notice success" role="status">{w.done.added}</p>{/if}
	<ul class="channels">
		{#each data.addresses as c (c.id)}{@render row(c, w)}{/each}
	</ul>

	{#if data.emailAvailable}
		<form method="POST" action="?/add" {@attach enhance(s.enhance)} class="section">
			<h3>{w.add}</h3>
			<Field
				label={w.address}
				id="target"
				name="target"
				type="email"
				autocomplete="email"
				required
				maxlength={254}
				error={r?.values?.form === 'add' ? r.message : undefined}
				value={r?.values?.form === 'add' ? (r.values.target ?? '') : ''}
			/>
			<div><Button disabled={s.pending}>{w.addSubmit}</Button></div>
		</form>
	{:else}
		<p class="notice">{w.unavailable}</p>
	{/if}

	<p class="muted">{w.languageNote} <a href="/settings/preferences">{t.settings.preferences}</a></p>
	<p class="muted">{w.perCalendarNote} <a href="/calendars">{t.nav.calendars}</a></p>
</div>
<Toast message={done && done !== 'added' ? w.done[done] : null} />

<style>
	h2 {
		font: var(--type-h3);
	}
	h3 {
		font: var(--type-h4);
	}
	.channels {
		list-style: none;
		margin: 0;
		padding: 0;
		display: flex;
		flex-direction: column;
		gap: var(--space-3);
	}
	.head {
		display: flex;
		flex-wrap: wrap;
		gap: var(--space-2);
		align-items: center;
	}
	.target {
		font-weight: var(--fw-bold);
		color: var(--text-strong);
		overflow-wrap: anywhere;
		margin-right: var(--space-2);
	}
</style>
