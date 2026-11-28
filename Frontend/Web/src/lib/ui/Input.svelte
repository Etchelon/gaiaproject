<script lang="ts">
	import type { HTMLInputAttributes } from 'svelte/elements';

	type Props = HTMLInputAttributes & {
		/** the stacked label above the field */
		label: string;
		/** validation messages to show under the field (a remote form field's issues()) */
		issues?: { message: string }[];
	};

	let { label, issues, class: className = '', ...rest }: Props = $props();
	const fallbackId = $props.id();
	const id = $derived(rest.id ?? fallbackId);
</script>

<!-- A labelled text field, Ionic-style. Spread a remote form field on it: <Input label="…" {...form.fields.x.as('text')} /> -->
<div class="border-b border-line bg-surface-item px-4 pt-3 pb-1 focus-within:border-ion-primary {className}">
	<label for={id} class="gaia-font block text-xs">{label}</label>
	<input {...rest} {id} class="w-full bg-transparent py-1.5 text-base outline-none" />
	{#each issues ?? [] as issue (issue.message)}
		<p class="pb-1 text-sm text-ion-danger">{issue.message}</p>
	{/each}
</div>
