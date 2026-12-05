<script lang="ts">
	import type {
		FederationTokenStackDto,
		RoundBoosterTileDto,
		ScoringBoardExtensionDto,
		ScoringTrackDto
	} from '#lib/dto/interfaces.js';
	import RoundBooster from '../RoundBooster.svelte';
	import FederationTokenStack from './FederationTokenStack.svelte';
	import ScoringBoardExtension from './ScoringBoardExtension.svelte';
	import ScoringTrack from './scoring-track/ScoringTrack.svelte';

	interface Props {
		board: ScoringTrackDto;
		roundBoosters: RoundBoosterTileDto[];
		federationTokens: FederationTokenStackDto[];
		/** The Lost Fleet's scoring board extension, below the track (LF p.5) */
		extension?: ScoringBoardExtensionDto;
	}

	let { board, roundBoosters, federationTokens, extension }: Props = $props();

	// measured in the browser; the server renders the track at this width
	let width = $state(400);
</script>

<div class="scoring-board wh-full">
	<div class="lg:container lg:mx-auto">
		<div class="grid grid-cols-2 gap-2 md:gap-4">
			<div class="col-span-2 md:col-span-1" bind:clientWidth={width}>
				<ScoringTrack {board} {width} />
				{#if extension}
					<div class="extension">
						<ScoringBoardExtension {extension} />
					</div>
				{/if}
			</div>
			<div class="col-span-2 flex flex-col gap-2 md:col-span-1 md:gap-4">
				<div class="round-boosters wh-full">
					{#each roundBoosters as booster (booster.id)}
						<div class="booster">
							<RoundBooster {booster} />
						</div>
					{/each}
				</div>
				<div class="federation-tokens wh-full">
					{#each federationTokens.filter((stack) => stack.remaining > 0) as stack (stack.type)}
						<div class="stack">
							<FederationTokenStack {stack} />
						</div>
					{/each}
				</div>
			</div>
		</div>
	</div>
</div>

<style>
	.scoring-board {
		align-self: flex-start;
		overflow: hidden;
	}

	/* as BGA lays it out: 609 px wide under the 1068 px round board, centred, tucked 20 px under its bottom edge */
	.extension {
		width: calc(100% * 609 / 1068);
		margin: calc(-100% * 20 / 1068) auto 0;
	}

	.round-boosters {
		display: flex;
		flex-wrap: wrap;
		align-items: flex-start;
	}

	.round-boosters > .booster {
		width: calc((100% - 4 * (8px)) / 5);
		max-width: 100px;
		margin: 0 8px 8px 0;
	}

	.round-boosters > .booster:last-child {
		margin-right: 0;
	}

	.federation-tokens {
		display: flex;
		flex-wrap: wrap;
		align-items: flex-start;
	}

	.federation-tokens > .stack {
		width: 6%;
		min-width: 75px;
		max-width: 150px;
		margin: 0 12px 12px 0;
	}
</style>
