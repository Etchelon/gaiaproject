# Solo play against the Automa: design

Date: 2026-11-29. Status: draft, waiting for the reviewers and then the owner's review.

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
- The rulebook's fixed "first game" setup (fixed board, Hadsch Hallas against Taklons). The Automalein difficulty exists;
  the fixed board does not.
- An opponent that plays by the normal rules (a real AI).
- Statistics, rankings or notifications for solo games.
- A recorded solo game in `Backend/Test/Server.Test/Recordings` (can follow once solo games are being played).

## Anti-goals

- A game between people behaving differently in any way. The replay test and its snapshots stay green with no
  re-recording.
- The browser learning the cards the Automa has not drawn yet.
- A saved game that rests on the Automa's turn: every request ends with a person to move, or with the game over.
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
  files and does not edit existing ones.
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

- `GameOptions` gains `Automa` (null in every game between people): `{ Race? Faction, AutomaDifficulty Difficulty }`.
  A null faction means "draw one of the seven at random".
- `ValidateCreateGameCommand`: no other player is allowed exactly when `Options.Automa` is set; `Automa` together
  with other players is refused ("The Automa only plays solo games."); a faction outside the seven is refused. The
  "Solo mode not yet supported." answer goes away.
- In a solo game the server forces: no auction; the person is first in turn order and the Automa second;
  `FactionSelectionMode` applies to the person only. The Automa's faction is settled at creation; the person then gets
  (random mode) or picks (free mode) a faction of another colour. `RotateSectorsInSetup` stays available and the person
  does the rotating. `PreventSandwiching` constrains the person only.
- The board is made as for two players (the same 7 sectors, 5 round boosters), which is what the Automa rules ask.
  One change: every federation token pile holds one token fewer than in a game between people.
- Drawn at creation and stored (see 3): the order of the set-aside cards, the six decks, and the four setup cards.
- The Automa seat: `Id = "Automa"`, `Username = "Automa"`, `RaceId` = its faction, `InitialOrder = 2`, and a state made by
  a new `Factory.InitialAutomaState`: points by difficulty; all six research tracks at 0 except the faction's setup
  level (the level only, no reward); every list empty; `Resources` and `Buildings` present and zeroed, so a stray read
  finds zeros and not null.
- `PlayerInGame.IsAutoma` is computed from the id (not stored). `games.player_ids` holds people only.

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

- New `AutomaTurnAction : PlayerAction` with no payload, `ActionType.AutomaTurn` appended at the end of the enum, and
  its handler. It is stored in `Actions` like any move, so rollback replays it.
- After a person's action is applied, and after a rollback is rebuilt, `GameManager` runs: while the game is active
  and the active player is the Automa, apply one `AutomaTurnAction`. Then it saves once (one live-update broadcast).
  The loop also covers the Automa starting a round, and several Automa turns in a row once the person has passed.
- The person's pending decisions come first, as today: when the Automa builds next to the person, the person's
  charge-power decision makes the person active and the loop stops until it is answered.
- The handler decides by phase: starting mine (setup), starting round booster (setup), a card turn (action phase).
  Its turn always ends inside the same action: no "convert or pass the turn" decision, the turn goes to the next
  player who has not passed by the effects `PassTurnActionHandler` uses.
- An `AutomaTurnAction` can never arrive from the browser: `ActionReader` does not read that type.
- If the Automa's turn throws, the request fails, nothing is saved (the person's move included), and the error is
  logged with the game id and the card numbers. That is a bug to fix, not a state to recover from.

### 5. How the Automa chooses

Words used below. *Automa planet*: a planet hex holding an Automa structure. *The person's planet*: a planet hex
holding a mine, trading station, research lab, academy or planetary institute of the person (the Lost Planet and a
Lantids mine on an Automa planet count; a gaiaformer does not). *Distance*: the map's hex distance
(`MapService`). *Empty planet*: a planet hex with no building at all, a gaiaformer included.

**Tie-breaks** narrow the candidates in the listed order until one is left. A tie-break that no candidate satisfies
leaves the candidates as they are.

**Directional selection.** The rules read the board in horizontal rows after turning it. The app's hexes stand in
vertical columns, so the app reads it as a board turned a quarter turn clockwise: columns from the left of the screen
to the right, and inside a column from the bottom of the screen up (`Hex.Column`, then `Hex.Row`). Arrow right:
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
   supply (1 planetary institute, 4 trading stations, 2 academies, 3 research labs). The Firaks faction action uses its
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
- The booster row is `RoundBoosters.AvailableRoundBooster` in array order. In a solo game a booster returned by
  either player moves to the end of the array. The Automa gains nothing from the booster it holds.

### 7. Setup

- Starting mines follow the normal order: the person, the Automa, the Automa, the person (then the third Xenos mine,
  the Ivits institute, as today; an Automa playing Xenos places three). Each Automa mine goes on the empty planet of
  its home type nearest to the centre hex of the centre sector; ties by directional selection with the next unused
  `SetupCards` entry.
- Starting round booster: the Automa picks first (it is last in turn order): the booster at the setup-booster position
  (1 to 5) of the fourth `SetupCards` entry. Then the person picks and the rounds begin.
- Faction selection never waits on the Automa: it has its faction from creation. The person cannot take a faction of
  the Automa's colour.

### 8. Guards: where the Automa is skipped

A place that reads a wallet, an income, a gaiaformer, a decision or a user profile must not do so for the Automa:

- `GameManager.PerformUpkeep`: income (resources, power, sort-incomes decision) and the Gaia phase skip the Automa;
  the reset for a new round, the turn-order rollover and the round counter include it.
- Final scoring: research VP (4 per level from 3) include the Automa; left-over resources and auction points skip it.
  Both final scoring tiles count it like a player, with one rule of its own: for BuildingsInAFederation its count is
  its number of structures on planets minus one. The neutral player stays in the ranking as today. The live display
  (`UpdateFinalScorings`) shows the same counts.
- `PowerManagementUtils.GetChargePowerEffects`: the Automa is never offered power.
- Every branch on `RaceId` reached while going over all players (Terrans and Itars in the Gaia phase, BalTaks, Taklons,
  Bescods, Firaks, Ivits and so on) applies to people only. The third starting mine of Xenos is the one race rule the
  Automa shares.
- `GameViews.LoadUsers` / `PlayerInfo`: the Automa gets a made-up entry (id "Automa", username "Automa", no avatar) and no
  profile lookup. `ActivePlayerResolver` answers "no actions" if the Automa is ever current.
- `SupabaseGameDataProvider`: `player_ids` leaves the Automa out.

The builder greps the Engine and the Server for every loop over `Players` and every `RaceId` test and sorts each
into "includes the Automa" or "people only"; the list above is what is known today, not a promise that it is complete.

### 9. Server views and the contract with the website

Follow the `api-contract` skill: both sides in the same commit.

- The game's options view gains `automa` (`{ faction, difficulty }`), absent for games between people.
- A player's view gains `automa`, present for the Automa seat only:
  `{ difficulty, cardsLeft, discard: number[], actionCard: number | null, supportCard: number | null }`.
  Never the decks, the set-aside order or the setup cards. The rest of the Automa's player view is the normal shape
  filled with zeros and empty lists.
- New keys are left out of the JSON when null, so the views of games between people stay byte for byte what they are
  and the replay snapshots need no update. If the server's JSON settings cannot do that for a key, the snapshots are
  updated in the same commit and the commit says so.
- `ActionType` and the new `AutomaDifficulty` enum are mirrored in `Frontend/Web/src/lib/dto`.
- `CreateGame` accepts an empty player list with `options.automa`. No new route, no database change, no new policy.
- Log: each Automa turn is one log entry of the Automa (its faction colour, like a player's), for example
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
- While the server plays the Automa nothing new is shown: its turn arrives in the same answer as the person's move.

### 11. Proof

- **Engine tests (test first, new files in `Backend/Test/Engine.Test`):** the three tables; directional and numbered
  selection (the rulebook's wrap-around example); each action's valid options and tie-break chain on small hand-made
  boards; card turns and the two ways of passing; the deck sizes of every round for every difficulty; each faction's
  action and ongoing ability.
- **Whole solo games:** for each of the seven Automa factions, a game created through `GameManager` and driven to the
  end by a scripted person who answers every decision and otherwise passes; checks: no exception, the game ends after
  round 6 with placements, the Automa's wallet stayed zero, it never had a pending decision, the game never rested on
  its turn. One game more where the person also builds next to the Automa, to cover power charging both ways.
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
