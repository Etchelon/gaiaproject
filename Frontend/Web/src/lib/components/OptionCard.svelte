<script lang="ts">
	interface Props {
		/** the radio group's name */
		name: string;
		label: string;
		/** a short explanation under the label */
		hint: string;
		checked: boolean;
		disabled?: boolean;
		onselect: () => void;
	}

	let { name, label, hint, checked, disabled = false, onselect }: Props = $props();
	const hintId = $props.id();
</script>

<!-- One choice of a radio group, as a card: a diamond, the label and a hint. -->
<label
	class="relative flex cursor-pointer items-start gap-3 border bg-hull-raised p-3.5 has-[input:focus-visible]:outline-2 has-[input:focus-visible]:outline-atmosphere {checked
		? 'border-atmosphere bg-atmosphere/4 shadow-[inset_3px_0_0_var(--color-atmosphere)]'
		: 'border-rule'} {disabled ? 'cursor-default opacity-45' : ''}"
>
	<!-- the radio covers the whole card, invisible: a click anywhere on the card lands on it -->
	<input type="radio" class="absolute inset-0 cursor-pointer opacity-0 disabled:cursor-default" {name} {checked} {disabled} aria-label={label} aria-describedby={hintId} onchange={onselect} />
	<span class="mx-[3px] mt-1 size-3 shrink-0 rotate-45 border-2 {checked ? 'border-atmosphere bg-atmosphere' : 'border-[#4a6190]'}" aria-hidden="true"></span>
	<span class="flex flex-col">
		<span class="text-sm font-medium">{label}</span>
		<span id={hintId} class="text-xs text-nebula">{hint}</span>
	</span>
</label>
