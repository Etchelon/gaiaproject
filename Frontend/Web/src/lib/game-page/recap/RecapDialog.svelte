<script lang="ts">
	import { untrack } from 'svelte';
	import Button from '#lib/ui/Button.svelte';
	import Dialog from '#lib/ui/Dialog.svelte';
	import { targetsOf } from '../animation/event-targets.js';
	import { getGamePageContext } from '../GamePage.context.js';
	import MoveLine from '../logs/MoveLine.svelte';
	import { latestActionId, type LogEntry } from '../moves/log-entries.js';

	/**
	 * "While you were away": the moves the player missed (store.seen.recap), oldest first. Behind it every piece they
	 * changed glows; a click on a line lights up only that move's pieces. Closing it clears the glow and reports the
	 * latest move as seen.
	 */
	const { store } = getGamePageContext();

	const keysOf = (entries: LogEntry[]) => [
		...new Set(entries.flatMap((entry) => entry.events.flatMap((event) => targetsOf(event, store.game).changed)))
	];

	$effect(() => {
		const recap = store.seen.recap;
		if (recap) untrack(() => store.animation.highlightOnly(keysOf(recap)));
	});

	const close = () => {
		store.animation.clear();
		store.seen.closeRecap(latestActionId(store.game.gameLogs));
	};
</script>

<Dialog bind:open={() => store.seen.recap !== null, (open) => !open && close()} title="While you were away" size="large" dismissible>
	<ul class="flex w-full flex-col gap-1 p-2">
		{#each store.seen.recap ?? [] as entry (entry.key)}
			<li>
				<button
					type="button"
					class="gaia-font w-full cursor-pointer rounded px-2 py-1.5 text-left text-sm hover:bg-ion-dark/5"
					onclick={() => store.animation.highlightOnly(keysOf([entry]))}
				>
					<MoveLine {entry} />
				</button>
			</li>
		{/each}
	</ul>
	{#snippet footer()}
		<Button fill="clear" onclick={close}>Close</Button>
	{/snippet}
</Dialog>
