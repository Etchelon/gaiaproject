<script lang="ts">
	import { untrack } from 'svelte';
	import { getNotes, saveNotes } from '#lib/remote/game.remote.js';
	import Icon from '#lib/ui/Icon.svelte';
	import Spinner from '#lib/ui/Spinner.svelte';
	import { debounce } from '#lib/utils/collections.js';
	import type { LoadingStatus } from '#lib/utils/types.js';

	/** The signed-in player's notes about the game, saved 2 seconds after the last keystroke (the old PlayerConfig). */
	const props: { gameId: string } = $props();
	// the game page lives for one game
	const gameId = untrack(() => props.gameId);

	let notes = $state(await getNotes(gameId));
	let saveNotesProgress = $state<LoadingStatus>('idle');
	let feedbackTimer: ReturnType<typeof setTimeout> | undefined;

	const save = debounce(async (text: string) => {
		saveNotesProgress = 'loading';
		try {
			await saveNotes({ gameId, notes: text });
			saveNotesProgress = 'success';
		} catch {
			saveNotesProgress = 'failure';
		}
		clearTimeout(feedbackTimer);
		feedbackTimer = setTimeout(() => (saveNotesProgress = 'idle'), 5000);
	}, 2000);

	// leaving the view does not drop a save still waiting: it is sent when its 2 seconds are over
	$effect(() => () => clearTimeout(feedbackTimer));
</script>

<div class="wh-full overflow-y-auto bg-space p-2 text-starlight">
	<div class="mb-2 flex items-center gap-2">
		<h5 class="gaia-font text-xl">Notes</h5>
		<div class="flex-auto"></div>
		{#if saveNotesProgress === 'loading'}<Spinner />{/if}
		{#if saveNotesProgress === 'success'}<span class="text-ion-primary" aria-label="Saved"><Icon name="checkmark-circle" /></span>{/if}
		{#if saveNotesProgress === 'failure'}<span class="gaia-font text-ion-danger">Not saved</span>{/if}
	</div>
	<textarea
		class="gaia-font min-h-60 w-full border border-rule bg-hull-raised p-2 outline-none focus:border-atmosphere md:w-1/2"
		placeholder="Use this area to write down your notes about the game..."
		aria-label="Notes"
		bind:value={notes}
		oninput={() => {
			// the next opening of the tab reads this text, not the one loaded when it was first opened
			getNotes(gameId).set(notes);
			save(notes);
		}}
	></textarea>
</div>
