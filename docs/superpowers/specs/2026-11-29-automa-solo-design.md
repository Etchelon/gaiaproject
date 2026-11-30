# Solo play against the Automa: design

Date: 2026-11-29. Status: reviewed by two fresh reviewers (findings folded in); approved by the owner on 2026-11-29.

## Intent

The owner wants to play whole games alone on the app, to live with the interface and find what to improve, without
asking friends to play on a site that is not stable yet. The opponent is the board game's official solo opponent, the
Automa: a deck of 17 decision cards and one of 7 faction cards that say what it does each turn. It is not a player
that follows the normal rules.

Why the Automa and not "one person plays two seats": a solo game against the Automa is a real game the owner wants to
play; steering two factions is double the thinking for the same testing value.

## Goals

- A signed-in player creates a game with no other player in it and plays it to the end against the Automa.
- The server plays every Automa turn by itself, at once, following the official Automa rules (rulebook and player aid),
  for all 7 Automa factions and all 5 difficulty levels.
- The player sees what the Automa did and with which cards: lines in the game log and a small Automa panel.
- Rollback and replay of a solo game give the same Automa turns again.

## Non-goals

- The Automa in a game with two or more people.
- Drawing the Automa's cards as pictures. The first version names them in words.
- The rulebook's fixed "first game" setup (fixed board, Hadsch Hallas against Taklons). The Automalein difficulty is
  offered; the fixed board (`MapShape.IntroductoryGame2P` exists in the Engine) is not.
- An opponent that plays by the normal rules (a real AI).
- Statistics, rankings or notifications for solo games.
- A recorded solo game in `Backend/Test/Server.Test/Recordings` (can follow once solo games are being played).

## Anti-goals

- A game between people behaving differently in any way, with one kind of exception: a fault in shared code that the
  solo game runs into is fixed for everyone, in a commit of its own (see "Shared faults" in 8). The replay test and its
  snapshots stay green with no re-recording.
- The browser learning the cards the Automa has not drawn yet.
- A saved game that waits on the Automa: every request ends with a person as the active player (`ActivePlayerId`), or
  with the game over.
- The Automa ever holding, gaining or spending credits, ore, knowledge, Q.I.C., power, technology tiles or federation
  tokens.

## Constraints

- Rollback rebuilds a game from `initial_game_states` (players, board, setup) plus the stored actions
  (`GameManager.GetGameAtAction`). Whatever the Automa does must come out identical when replayed.
- No action draws a random number today (all randomness is in `CreateGame`). This design keeps that true.
- `games.player_ids` is `uuid[]`; `GameViews.LoadUsers` and `PlayerInfo` look every player up in `profiles`
  and throw when there is none.
- `Server.Test`'s replay compares JSON key by key: a new key in a view of a two-player game is a failure.
- Another session is writing tests for the Engine's rules in the `chore/tests` worktree. This work adds new test
  files and does not edit existing ones. That worktree touches no Engine or Server code; its test VAR-01 expects a game
  with no other player and no `automa` option to be refused, which stays true here.
- The app has no users: no migration of stored games, no backfill.

## Approaches considered

1. **The Automa sits in a normal seat** (chosen by the owner, "we may revisit if it doesn't fit well"). It is one more
   `PlayerInGame` in `Players`, marked as the Automa, with an empty wallet. The server plays its turn as a stored
   action right after the person's. The map, research board, round boosters, turn order, passing, power charging for
   the neighbour, final scoring and the player panels mostly work as they are. Cost: every place that assumes a wallet
   or a user profile gets a "skip the Automa" guard (list below); a missed guard is a crash, so tests play whole solo
   games.
2. **The Automa beside the players**, as its own record on the game. Safe from rules written for people, but the map,
   power charging, research level 5, boosters, passing, final scoring, the views and the website would each have to
   learn a second kind of owner. Rejected: far more code and new screens for the same game.
3. **The person moves the Automa's pieces by hand**, the app only flips cards. Rejected: the person still resolves
   every tie-break each turn, and it needs throwaway controls for moving an opponent's pieces.

## The design

### 1. Rule data (new, in the Engine)

Three constant tables. They are the rule book of this feature; a test pins each.

**Decision cards.** Number = the number in the card's setup section. "Start" = green number (starting deck).
"Pass" = the card has the red X in its passing section. "Pass booster" = position (1 to 3) of the green bar of the 3-bar
icon. "Setup booster" = position (1 to 5) of the green bar of the 5-bar icon. "Final tile" = the final scoring
tie-break icon of the support column. "Dir" = the zigzag arrow. "Count" = the numbered arrow.

| No | Start | Action           | VP | Pass | Pass booster | Setup booster | Final tile | Range | Dir   | Count   |
|----|-------|------------------|----|------|--------------|---------------|------------|-------|-------|---------|
| 1  | yes   | Upgrade          | 1  | X    | 1            | 1             | top        | 4     | right | 1 right |
| 2  | yes   | Upgrade          | 1  | X    | 2            | 2             | bottom     | 2     | right | 2 right |
| 3  |       | Research highest | 1  | X    | 3            | 3             | top        | 2     | right | 3 right |
| 4  | yes   | Build a mine     | 1  |      | 1            | 4             | none       | 2     | left  | 4 left  |
| 5  | yes   | Power/Q.I.C.     | 1  | X    | 2            | 5             | bottom     | 2     | left  | 5 left  |
| 6  |       | Build a mine     | 3  |      | 3            | 1             | top        | 2     | right | 1 left  |
| 7  | yes   | Research random  | 0  |      | 3            | 2             | top        | 2     | right | 4 right |
| 8  |       | Build a mine     | 3  | X    | 2            | 3             | bottom     | 4     | left  | 1 left  |
| 9  |       | Faction action   | -  |      | 3            | 4             | bottom     | 2     | left  | 2 left  |
| 10 |       | Upgrade          | 3  | X    | 1            | 5             | top        | 2     | left  | 3 left  |
| 11 |       | Upgrade          | 2  |      | 2            | 1             | bottom     | 4     | right | 1 right |
| 12 |       | Power/Q.I.C.     | 3  | X    | 3            | 2             | top        | 2     | left  | 1 left  |
| 13 | yes   | Faction action   | -  |      | 3            | 3             | none       | 2     | left  | 2 left  |
| 14 |       | Power/Q.I.C.     | 3  |      | 2            | 4             | bottom     | 2     | left  | 3 left  |
| 15 |       | Research highest | 1  |      | 1            | 5             | top        | 2     | left  | 2 right |
| 16 |       | Power/Q.I.C.     | 3  | X    | 1            | 1             | top        | 2     | right | 3 right |
| 17 |       | Research random  | 2  |      | 1            | 2             | bottom     | 2     | right | 5 right |

Checks for the pinning test: 17 cards; starting cards are 1, 2, 4, 5, 7, 13; 4 Upgrade, 3 Build a mine, 4 Power/Q.I.C.,
2 Research highest, 2 Research random, 2 Faction action; 8 cards carry the pass X.

**Faction cards** (the Automa's `RaceId` is one of these seven; one per colour).

| Faction       | Setup | Faction action (in order) | VP | Ongoing ability |
|---------------|-------|---------------------------|----|-----------------|
| Terrans       | level 1 in Gaia Project | 1. advance in Gaia Project by the "execute" rules of a research action; 2. Build a mine with range 4 and tie-break 3a "Transdim planet" | 2 | none |
| Geodens       | level 1 in Terraforming | 1. Research random; 2. Power/Q.I.C. | 1 | after a Build a mine action whose mine is the Automa's first on that planet type: 2 VP more |
| Hadsch Hallas | level 1 in Economy | Upgrade; if no upgrade can be resolved, Build a mine with range 3 instead | 1 | after upgrading to a trading station: 3 VP more |
| Xenos         | level 1 in Artificial Intelligence; 3 starting mines | 1. Build a mine with range 2; 2. one Power/Q.I.C. (not doubled) | 2 | a Power/Q.I.C. action outside the faction action is resolved twice with the same support card |
| Itars         | none | two Power/Q.I.C. actions with the same support card | 4 | none |
| Taklons       | none | 1. Build a mine with range 3 and tie-break 3a "shortest distance to one of the person's planets"; 2. Power/Q.I.C. | 2 | none |
| Firaks        | none | Upgrade with this priority list: planetary institute; trading station by downgrading a research lab; trading station from a mine; academy; research lab | 2 | after upgrading to a research lab: one Research random action |

A range named by the faction card replaces the support card's range.

**Round scoring tiles, VP for the Automa when it passes** (printed at the top of each tile).

| Tile (`RoundScoringTileType`)                      | Rounds 1 to 3 | Rounds 4 to 6 |
|----------------------------------------------------|---------------|---------------|
| PointsPerTerraformingStep2                         | 4             | 6             |
| PointsPerResearchStep2                             | 2             | 4             |
| PointsPerMine2                                     | 4             | 6             |
| PointsPerTradingStation3, PointsPerTradingStation4 | 3             | 6             |
| PointsPerGaiaPlanet3, PointsPerGaiaPlanet4         | 2             | 2             |
| PointsPerBigBuilding5, PointsPerBigBuilding5Bis    | 0             | 5             |
| PointsPerFederation5                               | 0             | 5             |

**Difficulty** (`AutomaDifficulty`, in this order): Automalein (card 2 leaves the game; the Automa starts at 0 VP),
Automa (no change; default), Automaechtig (card 9 joins the starting cards), Ultoma (cards 9 and 15 join), Alptrauma
(as Ultoma, and every VP gain of the Automa before the final scoring is one VP larger). Except for Automalein the
Automa starts at 10 VP, whatever `GameOptions.StartingVPs` says.

### 2. Creating a solo game

- `GameOptions` gains `Automa` (null in every game between people): `{ Race? Faction, AutomaDifficulty Difficulty }`,
  copied by `GameOptions.Clone()` (it copies member by member, on every action). A null faction means "draw one of the
  seven at random".
- `ValidateCreateGameCommand`: no other player is allowed exactly when `Options.Automa` is set; `Automa` together
  with other players is refused ("The Automa only plays solo games."); a faction outside the seven or a difficulty outside the five is refused.
  A game with no other player and no `Automa` is still refused, with a message that no longer says "not yet supported".
- In a solo game the server forces: no auction; the person is first in turn order and the Automa second;
  `FactionSelectionMode` applies to the person only. The Automa's faction is settled at creation; the person then gets
  (random mode) or picks (free mode) a faction of another colour. `RotateSectorsInSetup` stays available and the person
  does the rotating. (`PreventSandwiching` is declared but does nothing in the code today; that does not change.)
- The board is made as for two players (the same 7 sectors, 5 round boosters), which is what the Automa rules ask;
  the board follows the number of seats (two) and `options.MapShape` is ignored, as today. One change: every federation
  token pile holds one token fewer than in a game between people.
- Drawn at creation and stored (see 3): the six decks and the four setup cards. The shuffled order of the set-aside
  cards is used to build the decks and is not stored by itself.
- The Automa seat: `Id = "Automa"`, `Username = "Automa"`, `RaceId` = its faction, `InitialOrder = 2`, and a state made by
  a new `Factory.InitialAutomaState`: points by difficulty; all six research tracks at 0 except the faction's setup
  level (the level only, no reward); every list empty; `Resources` and `Buildings` present and zeroed, so a stray read
  finds zeros and not null.
- `CreateGame`'s loop that gives every player with a race its starting state skips the Automa (it would overwrite it
  with a person's state).
- `PlayerInGame.IsAutoma` is computed from the id (not stored). `games.player_ids` holds people only. The id "Automa"
  can never equal a user's id (those are UUIDs).

### 3. What is stored

`PlayerInGame` gains `Automa` (an `AutomaState`; null and not written for people), copied by `Clone()`:

- `Decks`: six lists of card numbers, one per round, each already shuffled, top card first. Round 1 holds the starting
  cards of the difficulty plus the first set-aside card; each later round holds the round before plus the next
  set-aside card. The last three numbers of a list are that round's "bottom three".
- `SetupCards`: four card numbers drawn from all 17: one for each possible tie among starting mines (three), one
  for the starting round booster.
- `Drawn`: how many cards of the current round's deck have been drawn. The action card, the support card and the
  discard pile follow from it (action = last drawn, support = the one before, discard = the rest).

Because every shuffle happens in `CreateGame` and is part of the initial state, a replay deals the same cards and no
action needs a random number. The Automa's satellites are only a number (`State.Buildings.Satellites`): no piece goes
on the map, since they matter for the "satellites" final scoring only.

### 4. The Automa's turn as an action

- Two new actions with no payload, both stored in `Actions` like any move so that rollback replays them:
  `AutomaSetupAction` (`ActionType.AutomaSetup`, available in the Setup phase: a starting mine or the starting round
  booster) and `AutomaTurnAction` (`ActionType.AutomaTurn`, available in the Rounds phase: a card turn). Two types
  because `AvailableInPhaseAttribute` names one phase and `ActionState` and `ActionReader` rely on it. Both values are
  appended at the end of `ActionType`; both classes join `PlayerAction`'s `[JsonDerivedType]` list.
- **The loop.** While the game is active and the active player is the Automa, apply one Automa action. It runs in
  three places: at the end of the public `GameManager.HandleAction(string, PlayerAction)` before the single save (one
  live-update broadcast); in `GetGameAtAction` after the stored actions have been replayed; at the end of `CreateGame`
  before the game is stored (a person dealt Ivits does not place first, so the Automa can be first to act). Never in
  the private per-action `HandleAction`, which the replay calls for every stored action.
- The loop covers the Automa starting a round and several Automa turns in a row once the person has passed.
- **How its turn ends.** When the action leaves no pending decision for the person, the turn passes in the same action
  (`PassTurnToPlayerEffect` to the next player who has not passed). When it leaves one (the Automa built or upgraded
  next to the person), it ends as a person's "build and pass" does: `AutoPassAfterPendingDecisionsEffect`, the Automa
  stays the current player, the person is the active player, and the turn passes when the person answers. Emitting
  both effects in one action would erase the person's decision (`ActionEffectsApplier` applies the pending decision,
  then the pass, and the pass clears decisions). There is never a "convert or pass the turn" decision for the Automa.
- **Several steps in one turn.** `ActionEffectsApplier` applies most effect types with `SingleOrDefault`: two effects
  of such a type in one action throw. An Automa turn can hold two steps of the same kind (Itars: two Power/Q.I.C.
  actions; Xenos' ongoing ability; an upgrade followed by research). The handler must not emit two effects of a
  single-instance type: it applies those steps itself or through effects of its own.
- The Automa's pass never goes through `PassActionHandler` (that would add a person's pass VP from booster and tiles).
- **From the browser.** `ActionReader` refuses both action types before anything else and the route answers 400. (A
  posted one would also fail the "you are not the active player" check, but it must not reach it as a 500.)
- **Failure.** Any exception inside the loop, an `InvalidActionException` included, is a server error (500) that is
  logged with the game id and the card numbers; it is not reported as a refused move of the person. Nothing is saved,
  the person's move included. That is a bug to fix, not a state to recover from.

### 5. How the Automa chooses

Words used below. *Automa planet*: a planet hex holding an Automa structure. *The person's planet*: a planet hex
holding a mine, trading station, research lab, academy or planetary institute of the person (the Lost Planet and a
Lantids mine on an Automa planet count; a gaiaformer does not). *Distance* between two
hexes: `max(|ΔColumn|, (|ΔRow| + |ΔColumn|) / 2)`, the measure `MapService.FindHexesWithinDistance` uses (there is no
distance function today). *Empty planet*: a planet hex with no building; a gaiaformer counts as a building.

**Tie-breaks** narrow the candidates in the listed order until one is left. A tie-break that no candidate satisfies
leaves the candidates as they are.

**Directional selection.** The rules read the board in horizontal rows after turning it. The app's hexes stand in
vertical columns, so the app reads it as a board turned a quarter turn clockwise: columns from the left of the screen
to the right, and inside a column from the bottom of the screen up: `Hex.Column` ascending, then `Hex.Row` descending
(rows grow down the screen). Arrow right:
the first candidate in that order. Arrow left: the last.

**Numbered selection.** Take the valid options in board order, left to right. Arrow right with number n: option
`(n - 1) mod count` from the left. Arrow left: the same from the right. Power/Q.I.C. board order: the seven power
actions then the three Q.I.C. actions, in enum order. Research board order: `ResearchTrackType` order.
(Rulebook example: "5 left" with four free spaces picks the rightmost one.)

**Build a mine.**
1. Condition: fewer than 8 Automa mines on the map.
2. Valid: empty planets (Transdim included) within the range of an Automa planet. Range: the faction card's when it
   names one, else the support card's.
3. Tie-breaks: (a) the faction action's, when the mine comes from one; (b) the final scoring tile named by the support
   card ("top" = `FinalScoring1`, "bottom" = `FinalScoring2`, "none" = skip): Sectors prefers planets in a sector with
   no Automa planet, KnownPlanetTypes prefers planet types the Automa has not colonized, GaiaPlanets prefers Gaia and
   Transdim planets, any other tile adds nothing; (c) fewest terraforming steps for the Automa's faction
   (`TerraformationUtils`'s table; Gaia counts 1, Transdim 2); (d) smallest distance to any of the person's planets;
   (e) directional selection.
4. Execute: the mine goes on the planet through the same effects a person's mine uses for the map and the counters
   (`BuildingDeployedEffect`, `HexColonizedEffect`), with no cost, no round-scoring VP and no income change. A Transdim
   planet becomes a Gaia planet at once. If no Automa structure stands on a hex next to the new mine, the satellite
   number goes up by one. The person is offered power as for any neighbour's build.
5. If the condition fails or nothing is valid: take an Upgrade action instead, with the same support card.

**Upgrade.**
1. Priority list: trading station to planetary institute; mine to trading station; research lab to academy; trading
   station to research lab. Take the first entry for which the Automa has such a structure and the target is still in
   supply (1 planetary institute, 4 trading stations, 2 academies, 3 research labs). The Automa's two academies are the
   same to it: it builds `AcademyLeft` first, then `AcademyRight`, and no action space is shown for either. The Firaks faction action uses its
   own list (table above).
2. Tie-breaks among the planets holding that structure: smallest distance to any of the person's planets, then
   directional selection.
3. Execute: replace the structure. The person is offered power. No technology tile.
4. If no entry can be resolved: no action this turn.

**Power/Q.I.C. action.** Valid: spaces still available this round. Numbered selection. The space becomes unavailable;
the Automa gains nothing. None valid: no action.

**Research (highest, random).** A track is valid when the Automa is at level 0 to 3 on it; or at level 4 and the
track's advanced tile is still there; or at level 4, the tile gone and nobody at level 5. "Highest": keep the valid
tracks where the Automa's level is highest, then numbered selection. "Random": numbered selection. Execute: at level 4
with the advanced tile there, the tile is removed and the Automa stays at 4; otherwise it goes up one level. No
reward of any level, no federation token needed, no Lost Planet. A person can no longer reach level 5 on a track the
Automa stands on at 5 (the existing rule already looks at every player).

**Faction action.** The steps of the faction table, each by its own rules above, including Build a mine's fall-back
to Upgrade. A step that cannot be done is skipped; the others still happen.

**VP.** After its action the Automa gains the action card's VP, also when the action could not be done. After a
faction action it gains the faction card's VP instead. Ongoing-ability VP come on top. With Alptrauma each separate
gain above zero is one larger (card or faction VP, each ongoing bonus, the round tile's VP when passing).

### 6. Card turns and passing

- First Automa turn of a round: draw two cards. The first drawn is the support card, the second the action card.
- Later turns: if the deck has no card left, the Automa passes. Otherwise draw one card: it is the new action card and
  the previous action card becomes the support card. If the drawn card is one of the round's bottom three and carries
  the pass X, the Automa passes instead: no action, no VP from that card.
- The action reads the action card's action and VP, and everything else (range, arrows, final tile) from the support
  card. Passing reads the pass booster from the support card, which is the previous action card in both pass cases.
- Passing, in order: VP from the round's scoring tile (table in 1); in rounds 1 to 5 the Automa takes the available
  booster at the support card's pass-booster position (1 to 3, in row order) and its old booster goes to the right end
  of the row; the Automa is marked passed with the existing effect, so the first to pass starts the next round;
  `Drawn` goes back to 0 and the next round uses the next deck.
- Nothing of `PointUtils.GetPointsUponPassing` applies to the Automa.
- The booster row is `RoundBoosters.AvailableRoundBooster` in array order. In a solo game a booster returned by
  either player moves to the end of the array. The Automa gains nothing from the booster it holds.

### 7. Setup

- Starting mines follow the normal order: the person, the Automa, the Automa, the person (then the third Xenos mine,
  the Ivits institute, as today; an Automa playing Xenos places three). Each Automa mine goes on the empty planet of
  its home type nearest to the centre of the board, which is the centre hex (`Index` 9) of the sector at the centre position of the
  two-player layout (in `MapData.json` the position at row 8, column 5; the builder confirms); ties by directional selection with the next unused
  `SetupCards` entry.
- Starting round booster: the Automa picks first (it is last in turn order): the booster at the setup-booster position
  (1 to 5) of the fourth `SetupCards` entry. Then the person picks and the rounds begin.
- Faction selection never waits on the Automa: it has its faction from creation, and the hand-off after the person's
  `SelectRace` skips the Automa's seat. The person cannot take a faction of the Automa's colour.

### 8. Guards: where the Automa is skipped

A place that reads a wallet, an income, a gaiaformer, a decision or a user profile must not do so for the Automa:

- `GameManager.PerformUpkeep`: income (resources, power, sort-incomes decision) and the Gaia phase skip the Automa;
  the reset for a new round, the turn-order rollover and the round counter include it.
- Final scoring: research VP (4 per level from 3) include the Automa; left-over resources and auction points skip it.
  Both final scoring tiles count it like a player, with one rule of its own: for BuildingsInAFederation its count is
  `max(0, structures on planets - 1)`. The neutral player stays in the ranking as today. The live display
  (`UpdateFinalScorings`) shows the same counts.
- `PowerManagementUtils.GetChargePowerEffects`: the Automa is never offered power. Two cases the tests name: an Automa
  at 0 VP next to the person's build (today's code would hand it 1 power for free), and an Automa playing Taklons with
  a planetary institute (today's code would create a leech decision for it).
- Every branch on `RaceId` reached while going over all players (Terrans and Itars in the Gaia phase, BalTaks, Taklons,
  Bescods, Firaks, Ivits and so on) applies to people only. The third starting mine of Xenos is the one race rule the
  Automa shares.
- `GameViews.LoadUsers` / `PlayerInfo`: the Automa gets a made-up entry (id "Automa", username "Automa", no avatar) and no
  profile lookup. `ActivePlayerResolver` answers "no actions" if the Automa is ever current.
- `SupabaseGameDataProvider`: `player_ids` leaves the Automa out.

The builder greps the Engine and the Server for every loop over `Players` and every `RaceId` test and sorts each
into "includes the Automa" or "people only"; the list above is what is known today, not a promise that it is complete.

**Shared faults.** One is known. `TaklonsLeechActionHandler` lacks the hand-off that `ChargePowerActionHandler` does
when the builder asked to pass after pending decisions (`AutoPassAfterPendingDecisions`): after a person playing
Taklons with a planetary institute answers the leech, the turn does not move on. In a solo game the Automa would stay
current and play a second turn. The fix is the same hand-off in that handler, in a commit of its own with a test; in
games between people it changes only a case that stalls today. The rule for any further one: a shared fault the solo
game depends on is fixed in the shared code when the replay test stays green without re-recording, each in its own
commit and named in the final report; anything larger goes to the owner first. (Confirmed by the owner on 2026-11-29.)

### 9. Server views and the contract with the website

Follow the `api-contract` skill: both sides in the same commit.

- **Request.** `CreateGame` accepts an empty `playerIds` together with `options.automa`. On the website side:
  `GameOptions` in `Frontend/Web/src/lib/dto/interfaces.ts` (the CreateGame body) gains
  `automa?: { faction: Race | null; difficulty: AutomaDifficulty }`, and the `createGame` schema in
  `games.remote.ts` drops `minLength(1)` on the players when `automa` is set and sends `mapShape: Standard2P` for a solo
  game (today it sends the number of other players, which would be 0, `Custom`).
- **No game-level key.** No view carries the game's options today and none is added. The website learns that a game
  is solo from its Automa seat.
- **The Automa's seat in a game view.** A player's view gains `automa`, written for the Automa's seat only:
  `{ difficulty, cardsLeft, discard: number[], actionCard, supportCard }`, where each of the two cards is null or
  `{ number, text }`: the text is composed by the server from the card table (action card: "Build a mine · 3 VP";
  support card: "range 2 · dir left · 4 left"), so the website holds no copy of the table. Never the decks or the
  setup cards. The faction is the seat's `raceId`. The rest of the Automa's player view is the normal
  shape filled with zeros and empty lists.
- **Absent, not null.** `ServerJson` writes nulls, so the new member carries
  `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]` and the TypeScript side declares it `automa?:`. The
  views of games between people stay byte for byte what they are; no snapshot is updated.
- **Recognising the seat elsewhere** (game lists, a booster's owner, final scoring entries use `PlayerInfo`): by its
  id. The website gets one shared constant `AUTOMA_PLAYER_ID = 'Automa'` next to its DTOs, mirroring the Engine's
  constant; `PlayerInfo` gains no key.
- **Enums.** `ActionType` (two new values at the end) and the new `AutomaDifficulty` are mirrored in
  `Frontend/Web/src/lib/dto`, same names and order.
- **Who may do what** is unchanged: creating a game and sending an action need a signed-in user; rollback and delete
  are for the creator, who is the person; a game's view and the list of all games are readable without signing in,
  so solo games are as visible as any game. No new route, no database change, no new policy; the website never reads
  the `games` table.
- **Log.** Each Automa turn is one log entry of the Automa (its faction colour, like a player's), for example
  "plays card 8 with support card 4: builds a mine in sector 3", with sub-lines for VP, for a removed advanced tile,
  for the booster taken on passing. A turn with no possible action says so ("card 12: no power or Q.I.C. action left").

### 10. Website

- **New game page.** A switch "Play solo against the Automa". On: the player search and the auction choice are hidden;
  two choices appear: the Automa's faction (Random, then the seven) and the difficulty (five, "Automa" preselected, each
  with a few words: "easier: one card fewer, starts at 0 VP", "standard", "one more card", "two more cards", "two more
  cards and +1 VP on every gain"). `createGame` in `games.remote.ts` allows no other player when solo is on.
- **Game page.** The Automa is shown wherever a player is: turn order, its structures on the map in its faction's
  colour, its markers on the research and scoring boards, its round booster. Its player box is a new small panel
  in place of the resources box:

  ```
  ┌ Automa · Taklons · Ultoma ───────── 34 VP ┐
  │ Booster: [tile]            Cards left: 5  │
  │ Action:  8  Build a mine · 3 VP           │
  │ Support: 4  range 2 · dir left · 4 left   │
  │ Discard: 1, 13, 7                         │
  └───────────────────────────────────────────┘
  ```

  It has no faction board: the tab or area that shows a player's board is not offered for the Automa.
- **Game lists.** The Automa appears as an opponent with a cog in place of an avatar.
- While the server plays the Automa nothing new is shown: the move's answer is still only "handled or not", and the
  Automa's turns are already in the game view the page fetches right after it.
- `README.md` stops saying "the automa is not available".

### 11. Proof

- **Engine tests (test first, new files in `Backend/Test/Engine.Test`):** the three tables; directional and numbered
  selection (the rulebook's wrap-around example); each action's valid options and tie-break chain on small hand-made
  boards; card turns and the two ways of passing; the deck sizes of every round for every difficulty; each faction's
  action and ongoing ability.
- **Whole solo games:** for each of the seven Automa factions, a game created through `GameManager` and driven to the
  end by a scripted person who answers every decision and otherwise passes; checks: no exception, the game ends after
  round 6 with placements, the Automa's wallet stayed zero, it never had a pending decision, the game never rested on
  its turn. One game more where the person also builds next to the Automa, to cover power charging both ways. Named cases: a
  person dealt Ivits (the Automa places the first mine at creation); a person playing Taklons with a planetary
  institute answering a leech after an Automa build (exactly one Automa turn follows); the Itars faction action and
  Xenos' doubled Power/Q.I.C. (two steps of one kind in a turn).
- **Server:** a posted `AutomaSetup` or `AutomaTurn` action answers 400; creating a game with no other player and no
  `automa` is still refused.
- **Replay:** a solo game rolled back to several earlier actions equals the state it had there, and playing on from
  there gives the same Automa turns.
- **Stored format:** `StoredFormatGraphTests` covers the new stored classes by itself; it must pass.
- **Games between people:** `Server.Test` passes with its recordings and snapshots untouched.
- **Running site** (`local-dev`): create a solo game, place the starting mines, play into round 2. The owner's own
  play is the real acceptance test.

## Calls made by the author (not decided by the owner)

1. Every shuffle is done when the game is created and stored with it, instead of a saved random seed.
2. Directional selection reads the screen's columns left to right, each from the bottom up (a quarter turn clockwise).
   The rules leave the turning direction to the player.
3. The Automa's satellites are a number, not pieces on the map.
4. The Automa's faction is settled at creation and the person chooses after it; the rulebook has the person choose
   first. The outcome rule (different colours) is the same.
5. "Top" final scoring tile = `FinalScoring1`, "bottom" = `FinalScoring2`.
6. A research track is valid by the "can advance or advanced tile available" sentence; the looser sentence in the
   numbered-selection paragraph is read as the same rule.
7. A faction action's "Build a mine" step keeps the fall-back to Upgrade.
8. Alptrauma adds one VP to each separate gain above zero.
9. No booster is taken when the Automa passes in round 6.
10. A planet with a gaiaformer is not "empty" for the Automa.
11. A failure during the Automa's turn fails the whole request and saves nothing.
12. The fixed "first game" board is left out.
13. Two action types (setup, card turn) instead of one, because an action type belongs to one phase.
14. The Automa builds its left academy first.
15. Shared faults the solo game depends on are fixed in the shared code (first one: the Taklons leech hand-off),
    each in its own commit. Confirmed by the owner on 2026-11-29.
16. The website recognises the Automa's seat by its id, not by a new key on `PlayerInfo`.

## Left to the builder

- Class and file names, and how the handler is split into pure, testable functions.
- Which existing effects are reused as they are and which need an Automa twin.
- The full sort of `Players` loops and `RaceId` tests into "includes the Automa" and "people only".
- The exact log wording and the panel's layout and styling, within the sketch.
- How the scripted person of the whole-game tests is written.

## Sources

- Automa rulebook and Automa player aid (Feuerland / Automa Factory), the base rulebook's Appendix V.
- The 17 decision cards, read from the publisher's card sheet; the Automa VP of the round scoring tiles, read from
  the tile pictures in `Frontend/Web/static/assets/Resources/Boards/ScoringTiles`.
