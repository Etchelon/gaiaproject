<script lang="ts">
	import { BuildingType } from '#lib/dto/enums.js';
	import { assetUrl } from '#lib/utils/miscellanea.js';
	import { getGamePageContext } from '../../GamePage.context.js';
	import Building from '../map/hex/Building.svelte';

	/** The Lost Fleet's colonization overlay tile, as wide as its parent, with the Gaiaformers used up on asteroids on its asteroid field */
	const { store } = getGamePageContext();

	// the field has no limit (LF p.10): one piece per retired Gaiaformer, the players in the game's order
	const retired = $derived(
		store.game.players.flatMap(({ id, username, raceId, state }) =>
			raceId === null
				? []
				: (state?.availableGaiaformers ?? [])
						.filter((gf) => gf.retired)
						.map((gf) => ({ key: `${id}_${gf.id}`, raceId, title: `${username}: retired on asteroids` }))
		)
	);
</script>

<div class="colonization-overlay" data-colonization-overlay>
	<img class="picture" src={assetUrl('Boards/Overlays/Colonization.webp')} alt="" />
	<div class="asteroids">
		{#each retired as gf (gf.key)}
			<div class="gaiaformer" data-retired-gaiaformer title={gf.title}>
				<div class="piece">
					<Building type={BuildingType.Gaiaformer} raceId={gf.raceId} noAnimation />
				</div>
			</div>
		{/each}
	</div>
</div>

<style>
	.colonization-overlay {
		position: relative;
		width: 100%;
		height: 100%;
	}

	/* the parent gives the tile its proportions: the strip under the board has the picture's, the Q.I.C. corner nearly */
	.picture {
		display: block;
		width: 100%;
		height: 100%;
	}

	/* the asteroid field, in percentages of the picture, measured on a test page; the pieces are centred on it, so the
	   first ones lie on the asteroids rather than on the ship in its top left corner */
	.asteroids {
		position: absolute;
		left: 65%;
		top: 16%;
		width: 30%;
		height: 70%;
		display: flex;
		flex-wrap: wrap;
		align-content: center;
		justify-content: center;
	}

	.gaiaformer {
		width: 25%;
		height: 33.3%;
		display: flex;
		align-items: center;
		justify-content: center;
	}

	/* Building draws a Gaiaformer's picture twice as tall as its box, and the piece fills only part of the picture */
	.piece {
		height: 75%;
	}
</style>
