<script lang="ts">
	import { afterNavigate } from '$app/navigation';
	import AppPage from '#lib/components/AppPage.svelte';
	import AllGamesList from '#lib/components/games/AllGamesList.svelte';
	import GameCard from '#lib/components/games/GameCard.svelte';
	import LoadError from '#lib/components/LoadError.svelte';
	import SectionHeading from '#lib/components/SectionHeading.svelte';
	import { getSignedInUser } from '#lib/remote/auth.remote.js';
	import { getUserGames } from '#lib/remote/games.remote.js';

	const user = $derived(await getSignedInUser());
	const RECENTLY_FINISHED = 3;

	// Entered from another page of the app: the cached lists may be from an earlier visit
	afterNavigate(({ type }) => {
		if (type === 'enter' || !user) return;
		for (const kind of ['waiting', 'active', 'finished'] as const) void getUserGames(kind).refresh();
	});
</script>

{#snippet grid(games: Awaited<ReturnType<typeof getUserGames>>, userId: string)}
	<div class="grid grid-cols-[repeat(auto-fill,minmax(min(100%,380px),1fr))] gap-3.5">
		{#each games as game (game.id)}
			<GameCard {game} {userId} />
		{/each}
	</div>
{/snippet}

{#if user}
	<AppPage title="Gaia Project Online" heading="Home">
		<svelte:boundary>
			{@const [waiting, active, finished] = await Promise.all([getUserGames('waiting'), getUserGames('active'), getUserGames('finished')])}
			{@const inProgress = active.filter((g) => !waiting.some((w) => w.id === g.id))}

			<SectionHeading tone="gold">
				Your turn
				{#snippet extra()}
					<span class="text-[13px] text-nebula">
						{waiting.length === 0 ? 'No game is waiting for you' : waiting.length === 1 ? '1 game is waiting for your move' : `${waiting.length} games are waiting for your move`}
					</span>
				{/snippet}
			</SectionHeading>
			{@render grid(waiting, user.id)}

			<SectionHeading tone="cyan">
				In progress
				{#snippet extra()}<a href="/games" class="ml-auto text-[13px] text-atmosphere no-underline">See all active →</a>{/snippet}
			</SectionHeading>
			{#if inProgress.length}
				{@render grid(inProgress, user.id)}
			{:else}
				<p class="hud p-5 text-nebula">
					{active.length ? 'No other game in progress.' : 'No game in progress.'}
					<a href="/new-game" class="ml-1 text-atmosphere">Start a new one</a>
				</p>
			{/if}

			{#if finished.length}
				<SectionHeading tone="muted">
					Recently finished
					{#snippet extra()}<a href="/games?kind=finished" class="ml-auto text-[13px] text-atmosphere no-underline">See all finished →</a>{/snippet}
				</SectionHeading>
				{@render grid(finished.slice(0, RECENTLY_FINISHED), user.id)}
			{/if}

			{#snippet failed(error, reset)}
				<LoadError message="Could not fetch games" {error} retry={reset} />
			{/snippet}
		</svelte:boundary>
	</AppPage>
{:else}
	<AppPage title="Gaia Project Online" heading="Welcome to Gaia Project Online!">
		<div class="hud mb-7 flex flex-col gap-4 p-5 sm:flex-row sm:items-center sm:justify-between">
			<p class="text-nebula">Play Gaia Project online with your friends. Sign in to see your games and start new ones.</p>
			<a href="/login" class="btn btn-primary shrink-0">Sign in to play</a>
		</div>
		<SectionHeading tone="cyan">Games in progress</SectionHeading>
		<AllGamesList kind="active" />
	</AppPage>
{/if}
