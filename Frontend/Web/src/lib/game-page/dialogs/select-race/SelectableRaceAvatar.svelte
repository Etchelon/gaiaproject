<script lang="ts">
	import type { Race } from '#lib/dto/enums.js';
	import Icon from '#lib/ui/Icon.svelte';
	import { assetUrl } from '#lib/utils/miscellanea.js';
	import { getRaceColors, getRaceImage, getRaceName } from '#lib/utils/race-utils.js';

	let { race, selected, onSelected }: { race: Race; selected: boolean; onSelected: (r: Race) => void } = $props();

	const [background, color] = $derived(getRaceColors(race));
	const raceName = $derived(getRaceName(race));
</script>

<button
	type="button"
	class="relative cursor-pointer p-1"
	style:background-color={background}
	style:color
	aria-pressed={selected}
	aria-label={raceName}
	onclick={() => onSelected(race)}
>
	<div class="size-16 overflow-hidden rounded-full">
		<img class="size-full object-cover" src={assetUrl(`Races/${getRaceImage(race)}`)} alt={raceName} />
	</div>
	{#if selected}
		<div class="absolute right-0 -bottom-1 rounded-full bg-white text-ion-primary">
			<Icon name="checkmark-circle" class="size-6" />
		</div>
	{/if}
</button>
