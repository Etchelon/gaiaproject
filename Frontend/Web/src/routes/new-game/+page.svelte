<script lang="ts">
	import { untrack } from 'svelte';
	import { goto } from '$app/navigation';
	import AppPage from '#lib/components/AppPage.svelte';
	import LoadError from '#lib/components/LoadError.svelte';
	import OptionCard from '#lib/components/OptionCard.svelte';
	import ShellIcon from '#lib/components/ShellIcon.svelte';
	import { AutomaDifficulty, Expansion, Race, RaceSelectionMode } from '#lib/dto/enums.js';
	import type { UserInfoDto } from '#lib/dto/interfaces.js';
	import { createGame, getRandomGameName } from '#lib/remote/games.remote.js';
	import { getProfile } from '#lib/remote/profile.remote.js';
	import { searchUsers } from '#lib/remote/users.remote.js';
	import Spinner from '#lib/ui/Spinner.svelte';
	import { toast } from '#lib/ui/toast.js';
	import { debounce } from '#lib/utils/collections.js';
	import { DEFAULT_AVATAR } from '#lib/utils/miscellanea.js';

	// Only a signed-in user gets this page: a signed-out visitor is redirected to sign-in on the server (the query checks)
	const profile = $derived(await getProfile());

	const MAX_OTHER_PLAYERS = 3;
	const MIN_VPS = 10;

	let selectedUsers = $state<UserInfoDto[]>([]);
	// the name field: opens with a random name (random mode); typing switches to the player's own name (own mode)
	let mode = $state<'random' | 'own'>('random');
	let lastRandom = $state<string | null>(null);
	let gameName = $state('');
	let nameInput = $state<HTMLInputElement | null>(null);
	// not awaited: it would hold back the whole page, and a failed draw leaves the field usable and empty
	const randomName = getRandomGameName();
	$effect(() => {
		const name = randomName.current;
		if (name == null) return;
		lastRandom = name;
		if (untrack(() => mode) === 'random') gameName = name;
	});

	function useOwnName() {
		gameName = '';
		mode = 'own';
		nameInput?.focus();
	}

	function useRandomName() {
		gameName = lastRandom ?? '';
		mode = 'random';
	}
	let raceSelectionMode = $state<'turn-order' | 'random'>('turn-order');
	let balancingMethod = $state<'auction' | 'sector-rotation' | ''>('');
	let startingVPs = $state(MIN_VPS);
	let isCreating = $state(false);
	let expansion = $state<Expansion>(Expansion.None);
	const expansionLabels = { [Expansion.None]: 'Base game', [Expansion.LostFleet]: 'The Lost Fleet' };

	// solo: the Automa takes the other seat, so nobody is invited
	let solo = $state(false);
	let automaFaction = $state<Race | null>(null);
	let automaDifficulty = $state(AutomaDifficulty.Automa);
	const automaFactions: { race: Race | null; label: string }[] = [
		{ race: null, label: 'Random' },
		{ race: Race.Terrans, label: 'Terrans' },
		{ race: Race.Geodens, label: 'Geodens' },
		{ race: Race.HadschHallas, label: 'Hadsch Hallas' },
		{ race: Race.Xenos, label: 'Xenos' },
		{ race: Race.Itars, label: 'Itars' },
		{ race: Race.Taklons, label: 'Taklons' },
		{ race: Race.Firaks, label: 'Firaks' }
	];
	const baseAutomaDifficulties: { level: AutomaDifficulty; label: string; hint: string }[] = [
		{ level: AutomaDifficulty.Automalein, label: 'Automalein', hint: 'Easier: one card fewer, starts at 0 VP' },
		{ level: AutomaDifficulty.Automa, label: 'Automa', hint: 'Standard' },
		{ level: AutomaDifficulty.Automaechtig, label: 'Automaechtig', hint: 'One more card' },
		{ level: AutomaDifficulty.Ultoma, label: 'Ultoma', hint: 'Two more cards' },
		{ level: AutomaDifficulty.Alptrauma, label: 'Alptrauma', hint: 'Two more cards and +1 VP on every gain' }
	];
	// LF p.12: in a Lost Fleet game the Automa starts with 0, 15, 20, 25 and 10 VP by level; the decks change as in the base
	// game. Same labels and order as the base list: the robot clicks a level by its label and reads "starts at <n> VP"
	const lostFleetAutomaDifficulties: { level: AutomaDifficulty; label: string; hint: string }[] = [
		{ level: AutomaDifficulty.Automalein, label: 'Automalein', hint: 'Easier: one card fewer, starts at 0 VP' },
		{ level: AutomaDifficulty.Automa, label: 'Automa', hint: 'Standard, starts at 15 VP' },
		{ level: AutomaDifficulty.Automaechtig, label: 'Automaechtig', hint: 'One more card, starts at 20 VP' },
		{ level: AutomaDifficulty.Ultoma, label: 'Ultoma', hint: 'Two more cards, starts at 25 VP' },
		{ level: AutomaDifficulty.Alptrauma, label: 'Alptrauma', hint: 'Two more cards and +1 VP on every gain, starts at 10 VP' }
	];
	const automaDifficulties = $derived(expansion === Expansion.LostFleet ? lostFleetAutomaDifficulties : baseAutomaDifficulties);
	const automaFactionLabel = $derived(automaFactions.find((f) => f.race === automaFaction)?.label ?? 'Random');
	const automaDifficultyLabel = $derived(automaDifficulties.find((x) => x.level === automaDifficulty)?.label ?? '');
	function setSolo(on: boolean) {
		solo = on;
		// the auction is not offered against the Automa
		if (on && balancingMethod === 'auction') balancingMethod = '';
	}

	// the player search: the filter is applied half a second after the last key
	let typed = $state('');
	let filter = $state('');
	const applyFilter = debounce(() => (filter = typed.trim()), 500);
	const canSearch = $derived(filter.length >= 2);
	const emptySeats = $derived(Math.max(0, MAX_OTHER_PLAYERS - selectedUsers.length - 1));

	// a user without a picture of their own may carry one that no longer loads
	const avatarFallback = (e: Event) => ((e.currentTarget as HTMLImageElement).src = DEFAULT_AVATAR);

	function clearSearch() {
		applyFilter.cancel();
		typed = filter = '';
	}

	// Safari (every browser on iOS) does not focus a tapped or clicked button, so the focus leaving the search often
	// names no element: the list closes on a press outside it, or on the focus landing outside it (the Tab key)
	let searchBox = $state<HTMLDivElement | null>(null);
	function closeSearchUnlessInside(target: EventTarget | null) {
		if (searchBox && !(target instanceof Node && searchBox.contains(target))) clearSearch();
	}

	function selectUser(user: UserInfoDto) {
		selectedUsers.push(user);
		clearSearch();
	}

	function setRaceSelectionMode(mode: 'turn-order' | 'random') {
		raceSelectionMode = mode;
		// sector rotation lets the last player rotate sectors before choosing a faction: there is no choice when random
		if (mode === 'random' && balancingMethod === 'sector-rotation') balancingMethod = '';
	}

	const factionLabels = { 'turn-order': 'Free choice', random: 'Random' };
	const balancingLabels = { '': 'None', auction: 'Auction', 'sector-rotation': 'Sector rotation' };
	// only the boards for the solo game and for 2 players exist so far: the server refuses more seats
	const tooManyForLostFleet = $derived(expansion === Expansion.LostFleet && !solo && selectedUsers.length > 1);
	const canStart = $derived(!isCreating && (solo || selectedUsers.length >= 1) && !tooManyForLostFleet && startingVPs >= MIN_VPS);

	async function start() {
		isCreating = true;
		try {
			const { slug } = await createGame({
				gameName: gameName.trim() || lastRandom || 'Untitled game',
				playerIds: solo ? [] : selectedUsers.map((u) => u.id),
				automa: solo ? { faction: automaFaction, difficulty: automaDifficulty } : null,
				raceSelectionMode: raceSelectionMode === 'random' ? RaceSelectionMode.Random : RaceSelectionMode.TurnOrder,
				balancingMethod: balancingMethod || null,
				startingVPs,
				expansion
			});
			await goto(`/game/${slug}`);
		} catch (e) {
			toast.error((e as { body?: { message?: string }; message?: string })?.body?.message ?? 'The game could not be created.');
			isCreating = false;
		}
	}
</script>

<svelte:document onpointerdown={(e) => closeSearchUnlessInside(e.target)} />

{#snippet panelHead(step: number, title: string, hint?: string)}
	<div class="mb-3.5 flex items-start gap-3.5">
		<span class="gaia-font grid size-[26px] shrink-0 place-items-center border border-atmosphere/45 text-xs text-atmosphere" aria-hidden="true">{step}</span>
		<div>
			<h2 id="panel-{step}" class="gaia-font text-[15px]">{title}</h2>
			{#if hint}<p class="mt-1 text-[13px] text-nebula">{hint}</p>{/if}
		</div>
	</div>
{/snippet}

{#snippet seatPerson(avatar: string, name: string, note: string)}
	<img src={avatar || DEFAULT_AVATAR} alt="" class="size-10 shrink-0 rounded-full object-cover" onerror={avatarFallback} />
	<div class="min-w-0">
		<p class="ellipsify text-sm font-medium">{name}</p>
		<p class="text-xs text-nebula">{note}</p>
	</div>
{/snippet}

<AppPage title="New game">
	<div class="grid items-start gap-6 lg:grid-cols-[1fr_320px]">
		<div class="flex flex-col gap-3.5">
			<section class="hud z-10 p-4 lg:p-5">
				{@render panelHead(1, 'Players', solo ? 'You play alone against the Automa.' : 'Invite 1 to 3 other players. Turn order is decided at random.')}
				<label class="mb-3.5 flex cursor-pointer items-center gap-3 text-sm">
					<input type="checkbox" class="size-4 cursor-pointer accent-atmosphere" checked={solo} onchange={(e) => setSolo(e.currentTarget.checked)} />
					Play solo against the Automa
				</label>
				<div class="grid gap-2.5 sm:grid-cols-2">
					<div class="flex min-h-[60px] items-center gap-3 border border-rule bg-hull-raised px-3 py-2.5">
						{@render seatPerson(profile.avatar, profile.username, 'You · host')}
					</div>
					{#if solo}
						<div class="flex min-h-[60px] items-center gap-3 border border-rule bg-hull-raised px-3 py-2.5">
							<span class="grid size-10 shrink-0 place-items-center rounded-full border border-atmosphere/45 text-atmosphere"><ShellIcon name="cog" class="size-5" /></span>
							<div class="min-w-0">
								<p class="text-sm font-medium">Automa</p>
								<p class="text-xs text-nebula">Your opponent</p>
							</div>
						</div>
					{/if}
					{#each solo ? [] : selectedUsers as user (user.id)}
						<div class="flex min-h-[60px] items-center gap-3 border border-rule bg-hull-raised px-3 py-2.5">
							{@render seatPerson(user.avatar, user.username, 'Invited')}
							<button
								type="button"
								class="ml-auto cursor-pointer p-1 text-alert"
								aria-label="Remove {user.username}"
								onclick={() => (selectedUsers = selectedUsers.filter((u) => u.id !== user.id))}
							>
								<ShellIcon name="close" class="size-5" />
							</button>
						</div>
					{/each}
					{#if !solo && selectedUsers.length < MAX_OTHER_PLAYERS}
						<div class="relative" bind:this={searchBox} onfocusout={(e) => e.relatedTarget && closeSearchUnlessInside(e.relatedTarget)}>
							<label class="flex min-h-[60px] items-center gap-3 border bg-hull-raised px-3 text-nebula {typed ? 'border-atmosphere' : 'border-rule focus-within:border-atmosphere'}">
								<ShellIcon name="search" class="size-5" />
								<input
									type="search"
									bind:value={typed}
									oninput={() => applyFilter()}
									onkeydown={(e) => e.key === 'Escape' && clearSearch()}
									placeholder="Find a player by name"
									inputmode="search"
									autocomplete="off"
									aria-label="Search players"
									class="min-w-0 flex-1 bg-transparent text-sm text-starlight outline-none placeholder:text-nebula"
								/>
							</label>
							{#if canSearch}
								<div class="absolute inset-x-0 top-[calc(100%+6px)] z-20 border border-rule-strong bg-hull-raised p-1.5 shadow-[0_16px_40px_#000a]">
									<svelte:boundary>
										{@const found = (await searchUsers(filter)).filter((u) => u.id !== profile.id && !selectedUsers.some((s) => s.id === u.id))}
										{#each found as user (user.id)}
											<button
												type="button"
												class="flex w-full cursor-pointer items-center gap-2.5 p-2 text-left text-sm hover:bg-atmosphere/10"
												onclick={() => selectUser(user)}
											>
												<img src={user.avatar || DEFAULT_AVATAR} alt="" class="size-7 rounded-full object-cover" onerror={avatarFallback} />
												<span class="font-medium">{user.username}</span>
												<span class="ml-auto text-xs text-atmosphere" aria-hidden="true">Add</span>
											</button>
										{:else}
											<p class="p-2 text-sm text-nebula">No players found</p>
										{/each}
										{#snippet pending()}
											<Spinner padded />
										{/snippet}
										{#snippet failed(error, reset)}
											<LoadError message="Error trying to search for users. Try again later" {error} retry={reset} />
										{/snippet}
									</svelte:boundary>
								</div>
							{/if}
						</div>
					{/if}
					{#each { length: solo ? 0 : emptySeats }, i (i)}
						<div class="hidden min-h-[60px] items-center justify-center border border-dashed border-rule text-[13px] text-nebula sm:flex">Empty seat</div>
					{/each}
				</div>
				{#if solo}
					<h3 id="automa-faction" class="mt-4 mb-2 text-xs tracking-wide text-nebula">Automa faction</h3>
					<div role="radiogroup" aria-labelledby="automa-faction" class="grid gap-2.5 sm:grid-cols-2">
						{#each automaFactions as f (f.label)}
							<OptionCard name="automaFaction" label={f.label} hint={f.race === null ? 'Drawn at random' : ''} checked={automaFaction === f.race} onselect={() => (automaFaction = f.race)} />
						{/each}
					</div>
					<h3 id="automa-difficulty" class="mt-4 mb-2 text-xs tracking-wide text-nebula">Difficulty</h3>
					<div role="radiogroup" aria-labelledby="automa-difficulty" class="grid gap-2.5 sm:grid-cols-2">
						{#each automaDifficulties as dd (dd.level)}
							<OptionCard name="automaDifficulty" label={dd.label} hint={dd.hint} checked={automaDifficulty === dd.level} onselect={() => (automaDifficulty = dd.level)} />
						{/each}
					</div>
				{/if}
				<h3 id="game-kind" class="mt-4 mb-2 text-xs tracking-wide text-nebula">Game</h3>
				<div role="radiogroup" aria-labelledby="game-kind" class="grid gap-2.5 sm:grid-cols-2">
					<OptionCard name="expansion" label="Base game" hint="The game as it comes in its box" checked={expansion === Expansion.None} onselect={() => (expansion = Expansion.None)} />
					<OptionCard name="expansion" label="The Lost Fleet" hint="With the expansion" checked={expansion === Expansion.LostFleet} onselect={() => (expansion = Expansion.LostFleet)} />
				</div>
			</section>

			<section class="hud p-4 lg:p-5">
				{@render panelHead(2, 'Factions', solo ? 'How you get a faction.' : 'How each player gets a faction.')}
				<div role="radiogroup" aria-labelledby="panel-2" class="grid gap-2.5 sm:grid-cols-2">
					<OptionCard
						name="raceSelectionMode"
						label="Free choice"
						hint={solo ? 'You pick your faction' : 'Players pick in turn order'}
						checked={raceSelectionMode === 'turn-order'}
						onselect={() => setRaceSelectionMode('turn-order')}
					/>
					<OptionCard
						name="raceSelectionMode"
						label="Random"
						hint="Factions are dealt at random"
						checked={raceSelectionMode === 'random'}
						onselect={() => setRaceSelectionMode('random')}
					/>
				</div>
			</section>

			<section class="hud p-4 lg:p-5">
				{@render panelHead(3, 'Balancing', 'Optional: evens out the advantage of turn order.')}
				<div role="radiogroup" aria-labelledby="panel-3" class="grid gap-2.5 {solo ? 'sm:grid-cols-2' : 'sm:grid-cols-3'}">
					<OptionCard name="balancingMethod" label="None" hint="Standard rules" checked={balancingMethod === ''} onselect={() => (balancingMethod = '')} />
					{#if !solo}
						<OptionCard
							name="balancingMethod"
							label="Auction"
							hint="Bid victory points for factions"
							checked={balancingMethod === 'auction'}
							onselect={() => (balancingMethod = 'auction')}
						/>
					{/if}
					<OptionCard
						name="balancingMethod"
						label="Sector rotation"
						hint={solo ? 'You rotate the sectors (free choice only)' : 'The last player rotates sectors (free choice only)'}
						checked={balancingMethod === 'sector-rotation'}
						disabled={raceSelectionMode === 'random'}
						onselect={() => (balancingMethod = 'sector-rotation')}
					/>
				</div>
			</section>

			<section class="hud p-4 lg:p-5">
				{@render panelHead(4, 'Details')}
				<div class="flex flex-col gap-3.5 sm:flex-row">
					<div class="flex flex-1 flex-col gap-1.5">
						<label for="game-name" class="text-xs tracking-wide text-nebula">Game name</label>
						<div class="flex gap-2">
							<input
								id="game-name"
								bind:this={nameInput}
								bind:value={gameName}
								oninput={() => (mode = 'own')}
								type="text"
								autocomplete="off"
								placeholder={randomName.loading ? 'Drawing a name…' : ''}
								class="field-input min-w-0 flex-1"
							/>
							{#if mode === 'random'}
								<button
									type="button"
									class="grid h-[42px] w-10 shrink-0 cursor-pointer place-items-center border border-rule bg-hull-raised text-atmosphere"
									aria-label="Draw another name"
									onclick={() => getRandomGameName().refresh().catch(() => toast.error('Could not draw another name.'))}
								>
									<ShellIcon name="dice" class="size-5" />
								</button>
							{/if}
						</div>
						<button
							type="button"
							class="cursor-pointer self-start text-xs text-nebula underline"
							onclick={() => (mode === 'random' ? useOwnName() : useRandomName())}
						>
							{mode === 'random' ? 'You can give it a name instead' : 'Use a random name instead'}
						</button>
					</div>
					<div class="flex flex-col gap-1.5 sm:w-[180px]">
						<label for="starting-vps" class="text-xs tracking-wide text-nebula">Starting VPs</label>
						<div class="flex items-center border border-rule bg-hull-raised focus-within:border-atmosphere">
							<button
								type="button"
								class="grid h-[42px] w-10 cursor-pointer place-items-center text-atmosphere disabled:cursor-default disabled:opacity-40"
								aria-label="Fewer starting VPs"
								disabled={startingVPs <= MIN_VPS}
								onclick={() => (startingVPs = Math.max(MIN_VPS, startingVPs - 1))}><ShellIcon name="minus" class="size-4" /></button
							>
							<input
								id="starting-vps"
								bind:value={startingVPs}
								type="number"
								min={MIN_VPS}
								class="w-full [appearance:textfield] bg-transparent text-center font-medium outline-none [&::-webkit-inner-spin-button]:appearance-none"
							/>
							<button
								type="button"
								class="grid h-[42px] w-10 cursor-pointer place-items-center text-atmosphere"
								aria-label="More starting VPs"
								onclick={() => (startingVPs = Math.max(MIN_VPS, startingVPs + 1))}><ShellIcon name="plus" class="size-4" /></button
							>
						</div>
					</div>
				</div>
			</section>
		</div>

		<aside class="hud p-5 lg:sticky lg:top-0">
			<h2 class="gaia-font mb-3.5 text-[15px]">Summary</h2>
			<dl class="mb-5 grid grid-cols-[auto_1fr] gap-x-3.5 gap-y-2.5 text-[13px]">
				<dt class="text-nebula">Game</dt>
				<dd class="text-right">{expansionLabels[expansion]}</dd>
				<dt class="text-nebula">Players</dt>
				<dd class="text-right">
					{#if solo}
						you and the Automa
					{:else}
						{selectedUsers.length + 1} of 4
					{/if}
					{#if !solo && selectedUsers.length === 0}<small class="block text-[11px] text-alert">Add at least 1 player</small>{/if}
					{#if tooManyForLostFleet}<small class="block text-[11px] text-alert">The Lost Fleet is playable solo or with 2 players for now</small>{/if}
				</dd>
				{#if solo}
					<dt class="text-nebula">Automa faction</dt>
					<dd class="text-right">{automaFactionLabel}</dd>
					<dt class="text-nebula">Difficulty</dt>
					<dd class="text-right">{automaDifficultyLabel}</dd>
				{/if}
				<dt class="text-nebula">Factions</dt>
				<dd class="text-right">{factionLabels[raceSelectionMode]}</dd>
				<dt class="text-nebula">Balancing</dt>
				<dd class="text-right">{balancingLabels[balancingMethod]}</dd>
				<dt class="text-nebula">Starting VPs</dt>
				<dd class="text-right">{startingVPs}</dd>
			</dl>
			<button type="button" class="btn btn-primary w-full py-3.5 text-sm" disabled={!canStart} onclick={start}>Launch game</button>
			<a href="/games" class="btn btn-ghost mt-1.5 w-full">Cancel</a>
		</aside>
	</div>
</AppPage>
