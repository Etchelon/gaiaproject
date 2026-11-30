# Forming a federation: legal federations, suggestions and manual mode: design

Date: 2026-11-30. Status: reviewed by a fresh reviewer (findings folded in); approved by the owner on 2026-11-30.

## Intent

Forming a federation is the one action of the base game the engine barely checks and the website barely helps with.
Today the server offers "Form a federation" whenever the player's structures outside a federation add up to 7 power,
wherever they are on the map, and `FormFederationActionHandler` accepts nearly any selection: its checks for gaps,
needless planets and needless satellites are stubs that return false. On the website the player clicks structures
until the power reaches 7, then any space hexes, then a token.

The owner wants the rulebook's rules (RB p.14, p.20) enforced, and wants the action to be as slick as possible to
play: the game finds the legal federations, shows them on the map in colours and as buttons, and the player picks one.
Building one by hand stays possible.

## Goals

- "Form a federation" is offered only when the player can form a legal federation now.
- Choosing it shows up to 6 suggested federations: on the map (a coloured ring on every hex of each one) and in the
  status bar (one button each).
- Hovering (desktop) or clicking (desktop and mobile) a hex or a button brings one federation to full colour; clicking
  a hex shared by several suggestions cycles through them.
- "Select manually" lets the player build any federation by hand; the server says whether it is legal before the
  player chooses a token.
- The engine refuses every federation the rulebook refuses. The 11 rule tests marked `KnownBug` for this action pass.

## Non-goals

- The two known bugs about colonizing next to federations, ACT-FED-22 and ACT-FED-25: another action
  (`ColonizePlanetActionHandler`, `PlaceLostPlanetActionHandler`).
- Letting the player choose which power areas pay for the satellites (LATER.md, `PowerTokensCost.Create`).
- The "flexible federations" variant of the reference implementation (see Rules, R6).
- The questions LATER.md leaves to the owner about the Ivits (a space station next to the federation, the value of the
  federation after the big-buildings tile), and how `FederationTokenUtils.CanIvitsTakeMoreTokens` counts.
- The Automa: it forms no federation on the map.
- Turn-structure bugs (TURN-04 and those with the same cause).

## Anti-goals

- The action hidden while a legal federation exists: the player would be locked out of a legal move. This is why the
  search is exact and why it has a fallback (see Search, "Work limit").
- A legal hand-made federation refused, or an illegal one accepted.
- A game page that hangs on the search. The reference implementation had two production games stuck this way.
- The rules of a legal federation written twice (in C# and in TypeScript). The browser never judges legality.

## Constraints

- The engine is the only judge. One component in `Backend/Libraries/Engine` answers three questions with the same
  code: is the action offered, which federations are suggested, is this selection legal.
- The action the website posts is unchanged: `FormFederation` with `SelectedBuildings`, `SelectedSatellites`,
  `SelectedFederationToken`. The stored format and `ActionReader` need no change. A game stored before this change
  that is rolled back replays its federation moves under the new membership rule (see "Judging a selection"); the app
  has no users yet, so no stored game is migrated.
- No table, column, policy or Realtime change. The check route saves nothing, so the database announces nothing.
- The contract between the two sides is kept by hand (`api-contract` skill): every change below names both sides.
- Colours already taken on the map: `--selectable-color` (dodgerblue), `--qic-color` (#049e3f), `--selected-color`
  (red), in `Frontend/Web/src/routes/layout.css`. Federation colours differ from all three.
- The walk scripts (`scripts/walk/`) find clickable hexes as `polygon.clickable` and commands as
  `#statusBar button`, the primary one by `data-primary`. The new flow keeps those hooks.
- Work is on the branch `feat/federation-validation`, cut from `main`; one draft pull request, merged by the owner.
  (The `dev-flow` skill still names `develop/upgrade`, which was merged and retired on 2026-11-28: the plan says so
  in its first lines, and its tasks commit to this branch.)

## Approaches

**Where the rules live.** Considered: (a) in the engine only, the website asking the server; (b) the engine for the
final check and a TypeScript copy for instant feedback in the browser. Chosen by the owner: (a), with a server check
before the token step. (b) means two copies of the hardest rules in the game, which nothing would keep in step.

**How the legal federations are found.** Considered: (1) port the reference implementation's heuristic
(`engine/src/algorithms/spanning-tree.ts` of boardgamers/gaia-project): fast, proven in play, but it can miss a legal
federation or a cheaper connection, and that project keeps the action visible with a manual mode whenever it is
unsure; (2) an exact search with a safety limit. Chosen by the owner: (2). With (1) the first goal cannot be met: a
missed federation would hide the action. The reference stays useful as a second opinion for the tests and for the
rule readings below.

**How many suggestions.** Considered: all of them with repeating colours; all of them with paged buttons; the best 6.
Chosen by the owner: the best 6, the rest reachable through "Select manually".

**A hex in several suggestions.** Considered: it never reacts; it picks the cheapest federation; clicking it cycles.
Chosen by the owner: clicking cycles, hovering it lights nothing, and its ring shows every colour, the circumference
divided equally.

**When a hand-made federation is judged.** Considered: at every click; only at the final confirm; when leaving the map
for the token. Chosen by the owner: when leaving the map for the token, through a check route that plays nothing.

## Rules

Words used below, for one player at one moment:

- **Loose structure**: a hex holding one of the player's mine, trading station, research lab, planetary institute,
  academy, Lost Planet, a Lantids mine on another player's planet, or an Ivits space station, that is in none of the
  player's federations. Gaiaformers and satellites are not structures here. The value of a structure is its
  `Building.PowerValueInFederation`.
- **Group**: a largest set of loose structures connected to each other through adjacent hexes. Adjacent structures are
  always connected (RB p.14: "planets you have colonized that are directly adjacent to each other are connected"), so
  a group joins a federation whole or not at all. The reference reads it the same way. The finder computes groups over
  loose structures only: not with `MapService.GetBuildingCluster`, which also walks through the player's satellites
  and through hexes already in a federation (the cause of RACE-IVITS-06 and of ACT-FED-20's cluster).
- **Space**: a hex with no planet (the Lost Planet's hex has one).
- **Needed power**: 7; 6 for the Xenos with their planetary institute; for an Ivits expansion, what
  `FederationTokenUtils.CanIvitsTakeMoreTokens` gives today (7 minus the federation's excess; 0 when the federation
  is already worth one more token).

A federation is a set of groups G and a set of spaces S (the new satellites). It is **legal** when all of these hold:

- **R1 Own loose structures only.** Every structure is a loose structure of the player (ACT-FED-01, ACT-FED-19).
- **R2 Satellite spaces.** Each hex of S is a space, appears once, and holds no satellite and no space station of
  the player yet (ACT-FED-12, ACT-FED-13). Other players' satellites and space stations do not matter (ACT-FED-14, RACE-IVITS-17).
- **R3 Away from other own federations.** For every faction but the Ivits: no hex of G or S is adjacent to a hex of
  one of the player's existing federations (ACT-FED-20). A group with such a hex can join no federation.
- **R4 Connected.** The hexes of G and S form one connected set (ACT-FED-09, ACT-FED-11, ACT-FED-15). A stray
  satellite makes the set not connected.
- **R5 Closed.** No loose structure outside G is adjacent to a hex of G or S: it would be connected, so it is part of
  the federation (the owner's ruling of 2026-11-30: a planet of the player that touches a planet or a satellite of the
  federation being formed joins it). The engine never refuses for this: it adds the missing groups to G first (see "Judging a selection")
  and judges the result.
- **R6 Fewest satellites.** |S| is the smallest number of satellites that connects the groups of G, where the
  connection may also pass next to or through the player's other loose groups (ACT-FED-16). A federation may not take
  a longer way round to avoid one of the player's own planets: if the shortest connection of G touches another group,
  G alone cannot be formed with that number, and the legal federation is the one that includes that group. This is the
  reference's default reading; its "flexible" option, which allows the detour, is not offered.
- **R7 Enough power.** The values of the structures of G add up to the needed power or more (ACT-FED-02).
- **R8 Nothing needless.** There is no proper subset G' of G that reaches the needed power and can be formed by
  itself with fewer satellites than |S| (ACT-FED-17; RB p.14 "at least one fewer planet and one fewer satellite").
  "Formed by itself" means: some connection of G' of its smallest size (R6) touches no loose structure outside G'
  (R5), the groups of G left out included. More planets for the same number of satellites is allowed (RB p.14's red
  possibility, ACT-FED-18). The owner's example: with the tile that makes big structures worth 4, a planetary
  institute and an academy (8) are joined by a straight line of satellites, and a mine of the player touches that
  line. The mine joins (R5) and the federation of 9 is legal: leaving the mine out would save no satellite. The mine
  is simply spent on this federation.
- **R9 Payable.** |S| is at most the satellites the player has left (23 in a game, ACT-FED-23: 25 less the two on the
  final scoring tracks, counted with `DeployedBuildings.Satellites`) and the player can pay for them: one power token
  each as `PowerTokensCost.Remove` and `ResourceUtils.CanPayCost` decide today, one Q.I.C. each for the Ivits.

A federation of one group needs no satellite and is legal as soon as R1, R3 and R7 hold.

**The Ivits** (RB p.20). Their first federation follows the rules above, with Q.I.C. for satellites. Afterwards every
federation action expands that federation: the existing federation (all its hexes) is part of every G, R3 does not
apply, R4 connects the added groups to it, R7 uses the needed power above, and R8 compares only with subsets that
still contain the existing federation. When the needed power is 0, taking a token with nothing added is legal, as
today (the owner's ruling of 2026-11-30; the website then skips the map); a selection that adds groups is judged by the same rules, so R8 refuses any
that needs a satellite. A loose structure that touches the existing federation is added by R5 in every case.

**Applying a legal federation** stays as today (`FederationCreatedEffect`, `BuildingDeployedEffect` for each
satellite, the cost, the token), with one fix: `IvitsFederationExpandedEffect` adds only the hexes that are new to
the federation and only their power value (RACE-IVITS-06 counts the old hexes twice today).

## The engine

A new component in `Backend/Libraries/Engine/Logic` (the builder names it; "the finder" below), with no state, built
from a game and a player. `FormFederationActionHandler`, the server's view and the check route all use it; the
handler keeps no federation rule of its own.

### Judging a selection

Input: the hexes of the selected structures and of the selected satellites. Steps, each with its refusal:

| Order | Check | Refusal (the quoted words are pinned by rule tests) |
|---|---|---|
| 1 | Every selected structure hex holds a structure of the player (a hex listed twice counts once) | a message naming the hex (today this throws `InvalidOperationException`, LATER.md) |
| 2 | None is already in a federation of the player (Ivits: the existing federation's hexes are ignored) | "... already part of **another federation**." (as today) |
| 3 | R2 for every selected satellite (a hex in both lists fails here) | one message per case: on a planet, twice, already holds your satellite or space station |
| 4 | Closure (R5): G = the groups of the selected structures (for an Ivits expansion, the existing federation too), plus every group adjacent to a hex of the federation, repeated until nothing is added | none |
| 5 | R3 | "... is next to one of your federations" |
| 6 | R4 | "Some of the buildings are **not connected**" |
| 7 | R7 | "The federation **doesn't have enough power**" (as today) |
| 8 | R6 | "... can be connected with **fewer satellites**", with the smaller number |
| 9 | R8 | "You must create the federation using **fewer buildings**" |
| 10 | R9: satellites left, then the cost | "You have no satellites left" / the cost's own message (as today) |

The handler then checks the token pile as today and applies the effects to the hexes of G and S. The power value it
checks is that of G after closure, not of the selected hexes only (today it sums only the selected ones).

G after closure is worked out when the handler is initialized (`InitializeImpl`), not inside the refusals: a rollback
replays the stored actions with validation off (`GameManager.GetGameAtAction`, `ActionHandlerBase.Handle`), and must
build the same federations.

The engine checks nothing more about the turn than it does for every action today (the caller is the active player):
whether a main action is still allowed is TURN-04, a non-goal.

### The search

Input: the game and the player. Output: the suggestions, whether more exist, whether the search finished, and the
data manual mode needs.

- A **suggestion** is a legal federation (R1 to R9). There is one per set of groups: when the same structures can be
  connected through different spaces, one connection is kept, always the same one for the same position: the search
  works on hexes and groups sorted by id, so its answer does not depend on the order it is given them in. A
  suggestion does not change between two fetches of the same position.
- **Order**: fewest satellites; then lowest total power value (it leaves structures for the next federation); then
  fewest hexes; then the sorted, comma-joined hex ids in ordinal string order. The first 6 are returned, with a flag
  when more exist.
- **Exact**: every legal federation is found unless the work limit stops the search. The builder chooses the
  algorithm. One that fits: treat every usable group as one node, find the cheapest connection for every subset of
  groups at once with the subset dynamic programme for Steiner trees (Dreyfus-Wagner, node weights: a space costs 1, a
  group 0), cut off at the number of satellites the player can pay for; then apply R5, R6 and R8 to the subsets that
  reach the needed power. The map has at most 190 hexes and a player rarely has more than 10 groups.
- **Work limit**: the search stops after a fixed amount of work (a count of search steps, never a clock: the same
  position must always give the same answer, and the replay and snapshot tests compare views) and reports that it did
  not finish. The builder sets the count so that it is about 250 ms on a development machine. Then the action is
  offered with whatever was found, and manual mode is how the player goes on. No recorded game and no realistic
  position reaches the limit. Judging one selection has no limit: it looks at one set of groups and its subsets.
- **When it runs**: `ActivePlayerResolver.GetAvailableActions` runs for every viewer of the game while it is that
  player's turn, and returns the actions only to that player. The search runs for every viewer all the same: the
  view's `Reason` line depends on how many actions are offered, and must read the same for everyone. The work limit
  bounds its cost.

## The contract

Follow the `api-contract` skill: both sides in the same commit.

### The offered action

`ActivePlayerResolver.GetFormFederationAction` offers `FormFederation` when at least one federation token is left in
the supply, and one of: a suggestion exists; the search did not finish; the Ivits' needed power is 0.

`AvailableActionViewModel.AdditionalData` carries, as today for the Ivits, a JSON text with PascalCase names. Its
class `IvitsExpandFederationInfoViewModel` is replaced by `FormFederationInfoViewModel`, sent for every faction
(website: `IvitsExpandFederationInfoDto` becomes `FormFederationInfoDto` in `lib/dto/interfaces.ts`):

| Member | Type | Meaning |
|---|---|---|
| `RequiredPower` | int | the needed power |
| `CanTakeMoreTokens` | bool | Ivits with needed power 0: no map step |
| `MaxSatellites` | int | how many satellites the player can pay for and still has |
| `Suggestions` | list of `{ Buildings: string[], Satellites: string[], PowerValue: int }` | at most 6, in order; hex ids. For an Ivits expansion, only the hexes and the power value of what is added |
| `MoreSuggestionsExist` | bool | legal federations beyond the 6 were found (when the search did not finish, others may exist whatever this says) |
| `SearchComplete` | bool | false when the work limit stopped the search |
| `Groups` | list of `{ HexIds: string[], PowerValue: int }` | the groups that can still join a federation (R3), for manual mode |
| `SatelliteHexes` | string[] | the spaces where a satellite could go (R2, R3), for manual mode |

`InteractionState.ClickableHexes` holds the hexes of `Groups`, as it holds the loose structures today.
`Description` stays "Form a federation" / "Form your federation" / "Expand your federation".

### The check route

`POST api/GaiaProject/CheckFederation/{gameId}`, in the group of `GameCommandsEndpoints` (signed-in users only), not
`.Recorded()`: it changes nothing.

- Body: `{ "selectedBuildings": string[], "selectedSatellites": string[] }` (C#: a class `CheckFederationData` in
  `GameCommandsEndpoints`, as `SaveNotesData`). A missing body is answered as the other routes of the file answer it
  (`MissingBody`); a missing list counts as empty.
- Answer 200: `{ "valid": bool, "errorMessage": string | null }` (C#: a record `FederationCheckAnswer` next to
  `ActionAnswer`). `valid` is false, with the reason, when the selection is refused by "Judging a selection", when
  the caller is not the game's active player, and when the game is over or still in its setup.
- An unknown game: 404, checked first as `RollbackGameAtAction` does (`gameManager.GetGame(id) == null`).
- The engine side is a read-only method (on `GameManager`, reached through `GamesService`) that loads the game and
  judges the selection for the caller. It saves nothing and announces nothing.
- Website: a route string in `lib/server/api.ts`, a remote function `checkFederation` in
  `lib/remote/game.remote.ts` (`command`, `requireUser('command')`, as `performAction`), and its answer's type
  `FederationCheckAnswer` next to `ActionAnswer` in that file.

## The website

Everything is in `Frontend/Web/src/lib/game-page`. `FormFederationWorkflow` is rewritten; the board gains two small
abilities that any workflow can use.

### What the board learns

- **Coloured, dimmed rings.** `InteractiveElement` (`workflows/types.ts`) gains `colors?: string[]` and
  `dimmed?: boolean`. They reach `Hex.svelte` through `interactionState()` (`store/selectors.ts`), which returns
  them with `clickable`, `selected` and `notes`. `Hex.svelte` hands them to `Selector.svelte`, which draws the ring
  in equal arcs, one per colour, at reduced opacity when dimmed. Without colours the ring is what it is today.
- **Hover.** `Hex.svelte` reports the mouse entering and leaving a clickable hex (mouse only, never touch) through the
  game page context; the store hands it to the workflow (`elementHovered`, a no-op in the base class).
- **Buttons with a colour, and hover.** `Command` gains `color?: string`. `StatusBar.svelte` draws a fixed icon in
  that colour before the text (an inline SVG ring, the map's ring in small) and reports the mouse entering and leaving
  a command to the workflow (`commandHovered`, a no-op in the base class). The status bar wraps its buttons onto
  several rows when they do not fit.
- **Six colours**, as CSS variables next to the three existing ones: `--federation-color-1` to `-6`. Starting
  values: #ff9f1c, #ff4fd8, #ffe14d, #2ee6d6, #b388ff, #ffffff. The builder adjusts them in the running app so that
  each is told apart from the others, from the three taken colours and from the map. Dimmed is about 45% opacity. (As built, after tuning in the running app: colour 5 is #d6b4ff; a dimmed ring is 3 px at 60% opacity, a full one 4 px.)

### The flow

```
Status bar, picking:
  Pick a federation   [o Federation 1] [o Federation 2] [o Federation 3] [Select manually] [Abort]
  once one is picked: ... [Choose token]

Status bar, manual:
  Power 5 / 7 - Satellites 2 (you can pay for 4)   [Choose token] [Suggestions] [Abort]
```

1. **Picking** (map view). Every hex of every suggestion is clickable and has a dimmed ring in the colours of the
   suggestions that contain it. Suggestion N has colour N and the button "Federation N". When
   `MoreSuggestionsExist`, the message adds that more exist and names "Select manually"; when `SearchComplete` is
   false, it says that more may exist.
   - Hovering a hex that is in exactly one suggestion, or a button: that federation's hexes show its colour alone, at
     full opacity. Hovering a hex in several: nothing changes.
   - Clicking a hex in exactly one suggestion, or a button: that federation is picked and stays at full opacity; the
     others stay dimmed.
   - Clicking a hex in several: if the picked federation contains the hex, the next suggestion that contains it is
     picked, going round; otherwise the first that contains it.
   - With a federation picked: hovering another one shows that one at full opacity too, for as long as the hover
     lasts (a hex in both shows the hovered one's colour); clicking the picked one's button again changes nothing; and
     the primary command "Choose token" becomes usable. (As built: it is shown from the start, disabled until a
     federation is picked. A button that appeared after the pick moved the others under the mouse, and the next
     federation lit up as hovered.)
2. **Manual** (map view), from "Select manually". The hexes of `Groups` and `SatelliteHexes` are clickable with
   today's ring; a click selects, a second click removes. Clicking a structure selects its whole group. A selected
   satellite next to a group selects that group too, and that group cannot be removed while the satellite stays (the
   browser's own reading of the rules stops there: the server judges; adjacency is `|column difference| <= 1` and
   `|row difference| + |column difference| <= 2`, as `MapService.FindHexesWithinDistance`). The message counts the
   power of the selected groups against `RequiredPower` and the satellites against `MaxSatellites`. Commands:
   "Choose token" (primary), "Suggestions" (back to picking, when there are any), "Abort".
   "Choose token" calls `checkFederation`. While it is out the status bar shows "Checking..." and no command. Valid:
   go on. Refused: stay, with the reason as the message. A failed call: stay, with "Could not check the federation,
   try again".
3. **Token** (scoring board view), as today. Command: "Back" (to where the player came from).
4. **Confirm**, as today: "Reset" (back to where the flow started, nothing picked), "Cancel" (back to the token),
   "Confirm". The action posted carries the picked suggestion's `Buildings` and `Satellites`, or the manual selection:
   every hex of the selected groups, those added by a satellite included, and the selected satellites. The check
   route gets the same lists.

Where the flow starts: at the token when `CanTakeMoreTokens`; at manual, with a line saying the suggestions could not
be worked out, when there is no suggestion (the search did not finish); at picking otherwise.

On a phone the buttons read the icon and the number only ("o 1"), to fit; "Select manually" and the others keep their
text.

## Tests and proof

- **Rule tests** (`Backend/Test/Rules.Test`). These lose `Status=KnownBug` and pass with their rulebook values
  untouched: ACT-FED-09, 11, 12, 13, 15, 16, 17, 20, 23, RACE-IVITS-06, RACE-IVITS-09. Each is retired as `dev-flow`
  Stage 3 says (trait, checklist row, `KNOWN-BUGS.md` row, the `COVERAGE-EXCEPTIONS.md` rows naming it, here the two
  of `FormFederationActionHandler`), until `pnpm rules:coverage` exits 0: every row of `COVERAGE-EXCEPTIONS.md` that
  names `FormFederationActionHandler` is removed or rewritten, and finder code no rule test reaches gets a rule test
  or a row. The LATER.md line about `FormFederationActionHandler.HasEnoughPower` throwing goes too.
  Two tests are arranged in a way the rules above do not allow, and get a new arrangement with the same rulebook
  values:
  - ACT-FED-20 (`ANewFederationCannotTouchAnotherOwnFederation`): its first federation puts satellites on 3-13 and
    3-11, both next to the loose institute on 3-16, which R5 would pull in. New arrangement: `Base()` is formed first;
    then, with academies on 4-0 and 4-4 and a research lab on 3-6, `Form({4-0,4-4,3-6},{3-13,3-11})` is refused (both
    satellites touch 3-16) and `Form({4-0,4-4,3-6},{2-15,3-8})` is formed. The builder checks the two hexes on the map.
  - RACE-IVITS-07 (`AnIvitsExpansionMustBringTheFederationToSevenTimesTokensPlusOne`): it selects the academy on 2-0
    without the mine on 2-1 next to it, which is the same group. New arrangement: no mine on 2-1 in that test, so that
    the academies bring 13.
  Every other federation rule test that passes today keeps passing as it is.
- **Engine tests** (`Backend/Test/Engine.Test`, test-first). For the finder: the three pictures of RB p.14 (two
  possibilities both allowed; the mine and its satellite not allowed; the Xenos' federation of 11 allowed); three
  groups of 4 giving three suggestions that share every structure; one suggestion per set of groups; the order, the
  cap of 6 and the "more exist" flag; R9 with power tokens, with the satellites left, with the Ivits' Q.I.C.; R3; R6
  with another own group on the shortest way; the owner's example under R8 (institute and academy worth 4 each, a mine
  touching their line of satellites: legal at 9, and the detour that avoids the mine refused); an Ivits expansion; a Lantids mine on a shared planet; the Lost Planet.
  **Exactness**: on small boards with seeded random positions, the finder's legal federations equal those of a
  brute-force enumeration written for the test. **Speed**: a constructed late-game position (10 or more groups,
  plenty of power tokens) is searched within the work limit; a test with a tiny limit sees `SearchComplete` false
  with the action still offered.
- **Server tests** (`Backend/Test/Server.Test`). The check route: signed out, not the active player, a legal and a
  refused selection, an unknown game, a game that is over. The recordings `full-2p-b` and `full-2p-basic` contain federation moves and
  views that offer the action: both change, so they are recorded again as `api-contract` section 4 says, in the
  commit that changes the view, followed by their snapshots (`UPDATE_SNAPSHOTS=1`, the diff read, then a normal run).
  If a recording cannot be made again by `pnpm walk:full`, the owner is told before it is replaced.
- **Website**: `pnpm check`, `pnpm build`; the walk still forms a federation (its script is adapted if the new
  commands need it); and in the running app (`local-dev`): the dimmed rings, a split ring, hover on a hex and on a
  button, cycling on a shared hex, manual mode with a refused and an accepted check, the phone width.

## Left to the builder

- The finder's name, shape and algorithm, within "The search".
- The exact colours, opacity and ring thickness, within "Six colours".
- The wording of the new refusals, keeping the pinned words of the table.
- Whether the walk script needs a change.
- The work limit's value.
