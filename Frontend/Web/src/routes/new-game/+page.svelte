<script lang="ts">
	import { goto } from '$app/navigation';
	import Page from '#lib/components/Page.svelte';
	import { RaceSelectionMode } from '#lib/dto/enums.js';
	import type { UserInfoDto } from '#lib/dto/interfaces.js';
	import { createGame } from '#lib/remote/games.remote.js';
	import { getProfile } from '#lib/remote/profile.remote.js';
	import { searchUsers } from '#lib/remote/users.remote.js';
	import Button from '#lib/ui/Button.svelte';
	import Dialog from '#lib/ui/Dialog.svelte';
	import Icon from '#lib/ui/Icon.svelte';
	import ListHeader from '#lib/ui/ListHeader.svelte';
	import ListItem from '#lib/ui/ListItem.svelte';
	import RadioGroup from '#lib/ui/RadioGroup.svelte';
	import Spinner from '#lib/ui/Spinner.svelte';
	import { toast } from '#lib/ui/toast.js';
	import { debounce } from '#lib/utils/collections.js';
	import LoadError from '#lib/components/LoadError.svelte';

	// Only a signed-in user gets this page: a signed-out visitor is redirected to sign-in on the server (the query checks)
	await getProfile();

	const MAX_OTHER_PLAYERS = 3;

	let selectedUsers = $state<UserInfoDto[]>([]);
	let gameName = $state('');
	let raceSelectionMode = $state<'turn-order' | 'random'>('turn-order');
	let balancingMethod = $state<'auction' | 'sector-rotation' | ''>('');
	let startingVPs = $state(10);
	let isCreating = $state(false);

	// the player search dialog: the filter is applied half a second after the last key
	let isSearching = $state(false);
	let typed = $state('');
	let filter = $state('');
	const applyFilter = debounce((text: string) => (filter = text.trim()), 500);
	const canSearch = $derived(filter.length >= 2);

	function selectUser(user: UserInfoDto) {
		selectedUsers.push(user);
		toast.success(`${user.username} added to the match`);
		typed = filter = '';
		if (selectedUsers.length === MAX_OTHER_PLAYERS) isSearching = false;
	}

	function onRaceSelectionModeChange(mode: 'turn-order' | 'random') {
		if (mode === 'random' && balancingMethod === 'sector-rotation') balancingMethod = '';
	}

	const canStart = $derived(!isCreating && selectedUsers.length >= 1 && gameName.trim() !== '' && startingVPs >= 10);

	async function start() {
		isCreating = true;
		try {
			const id = await createGame({
				gameName,
				playerIds: selectedUsers.map((u) => u.id),
				raceSelectionMode: raceSelectionMode === 'random' ? RaceSelectionMode.Random : RaceSelectionMode.TurnOrder,
				balancingMethod: balancingMethod || null,
				startingVPs
			});
			await goto(`/game/${id}`);
		} catch (e) {
			toast.error((e as { body?: { message?: string }; message?: string })?.body?.message ?? 'The game could not be created.');
			isCreating = false;
		}
	}
</script>

<Page title="New Game">
	<div class="p-1 md:p-3">
		<div class="flex flex-col gap-2 md:gap-4 lg:container lg:mx-auto">
			<section>
				<h2 class="gaia-font px-4 pt-2 text-base">Player Selection</h2>
				<div class="p-2">
					<Button expand disabled={selectedUsers.length === MAX_OTHER_PLAYERS} onclick={() => (isSearching = true)}>Search Player</Button>
				</div>
				{#each selectedUsers as user, index (user.id)}
					<ListItem lines={index < selectedUsers.length - 1 ? 'inset' : 'none'}>
						{#snippet start()}
							<img src={user.avatar} alt="" class="size-10 rounded-full object-cover" />
						{/snippet}
						<span class="gaia-font">{user.username}</span>
						{#snippet end()}
							<Button
								fill="clear"
								color="danger"
								icon
								aria-label="Remove {user.username}"
								onclick={() => (selectedUsers = selectedUsers.filter((u) => u.id !== user.id))}
							>
								<Icon name="trash-bin-outline" />
							</Button>
						{/snippet}
					</ListItem>
				{:else}
					<ListItem lines="none"><span class="gaia-font">Add at least 1 player</span></ListItem>
				{/each}
			</section>

			<section class="bg-surface-item pb-2">
				<h2 class="gaia-font px-4 pt-2 pb-1 text-base">Game Options</h2>
				<label class="flex items-center gap-3 border-b border-line px-4 py-2">
					<span class="gaia-font w-1/3 shrink-0">Game Name</span>
					<input
						bind:value={gameName}
						type="text"
						required
						placeholder="Choose a game name (required)"
						autocomplete="off"
						class="w-full bg-transparent py-1.5 text-base outline-none"
					/>
				</label>
				<ListHeader>Race Selection Mode</ListHeader>
				<RadioGroup
					bind:value={raceSelectionMode}
					name="raceSelectionMode"
					options={[
						{ value: 'turn-order', label: 'Free Choice' },
						{ value: 'random', label: 'Random' }
					]}
					class="gaia-font"
				/>
				<ListHeader>Balancing Method</ListHeader>
				<RadioGroup
					bind:value={balancingMethod}
					name="balancingMethod"
					options={[
						{ value: 'auction', label: 'Auction' },
						{ value: 'sector-rotation', label: 'Sector Rotation', disabled: raceSelectionMode === 'random' }
					]}
					class="gaia-font"
				/>
				<label class="flex items-center gap-3 border-t border-line px-4 py-2">
					<span class="gaia-font w-1/3 shrink-0">Starting VPs</span>
					<input bind:value={startingVPs} type="number" min="10" placeholder="Min 10 VPs" class="w-full bg-transparent py-1.5 text-base outline-none" />
				</label>
			</section>
		</div>
	</div>
	{#snippet footer()}
		<div class="flex justify-end p-1">
			<Button href="/games" fill="clear" color="dark">Cancel</Button>
			<Button fill="clear" disabled={!canStart} onclick={start}>Start</Button>
		</div>
	{/snippet}
</Page>

<Dialog bind:open={isSearching} title="Search Player">
	<div class="px-4 pb-2">
		<input
			type="search"
			bind:value={typed}
			oninput={() => applyFilter(typed)}
			placeholder="Search"
			inputmode="search"
			autocomplete="off"
			aria-label="Search players"
			class="gaia-font w-full rounded bg-ion-dark/5 px-3 py-2 text-base outline-none"
		/>
	</div>
	<div class="min-h-24">
		{#if canSearch}
			<svelte:boundary>
				{@const found = (await searchUsers(filter)).filter((u) => !selectedUsers.some((s) => s.id === u.id))}
				{#each found as user (user.id)}
					<ListItem lines="inset">
						{#snippet start()}
							<img src={user.avatar} alt="" class="size-10 rounded-full object-cover" />
						{/snippet}
						<button type="button" class="gaia-font w-full cursor-pointer text-left" onclick={() => selectUser(user)}>{user.username}</button>
					</ListItem>
				{:else}
					<ListItem lines="none"><span class="gaia-font">No players found</span></ListItem>
				{/each}
				{#snippet pending()}
					<Spinner padded />
				{/snippet}
				{#snippet failed(error, reset)}
					<LoadError message="Error trying to search for users. Try again later" {error} retry={reset} />
				{/snippet}
			</svelte:boundary>
		{/if}
	</div>
	{#snippet footer()}
		<Button fill="clear" onclick={() => (isSearching = false)}>Done</Button>
	{/snippet}
</Dialog>
