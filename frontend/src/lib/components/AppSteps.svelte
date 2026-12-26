<script lang="ts">
	import type { Kind } from '#lib/device.ts';
	import type { Dict } from '#lib/i18n/index.ts';

	// The one set of steps for the guide and the Notifications page (019 FR-029). `parts` picks some of them.
	let { t, kind, parts }: { t: Dict; kind: Kind; parts?: string[] } = $props();
	const shown = $derived(Object.entries(t.app.steps[kind]).filter(([part]) => !parts || parts.includes(part)));
</script>

{#each shown as [part, { title, steps }] (part)}
	<section>
		<h4>{title}</h4>
		<ol>
			{#each steps as step (step)}<li>{step}</li>{/each}
		</ol>
	</section>
{/each}

<style>
	h4 {
		font: 700 var(--fs-16) / 1.4 var(--font-body);
	}
	ol {
		margin: var(--space-2) 0 0;
		padding-left: var(--space-6);
		display: flex;
		flex-direction: column;
		gap: var(--space-2);
	}
</style>
