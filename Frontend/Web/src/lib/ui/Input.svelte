<script lang="ts">
	import type { HTMLInputAttributes } from 'svelte/elements';

	type Props = HTMLInputAttributes & {
		/** the label above the field */
		label: string;
		/** validation messages to show under the field (a remote form field's issues()) */
		issues?: { message: string }[];
	};

	let { label, issues, class: className = '', ...rest }: Props = $props();
	const fallbackId = $props.id();
	const id = $derived(rest.id ?? fallbackId);
</script>

<!-- A labelled text field. Spread a remote form field on it: <Input label="…" {...form.fields.x.as('text')} /> -->
<div class="flex flex-col gap-1.5 {className}">
	<label for={id} class="text-xs tracking-wide text-nebula">{label}</label>
	<input {...rest} {id} class="field-input" />
	{#each issues ?? [] as issue (issue.message)}
		<p class="text-sm text-alert">{issue.message}</p>
	{/each}
</div>
