# The Lost Fleet expansion: design

Date: 2026-12-02. Status: reviewed by two fresh reviewers (findings folded in); the owner answered the four open
questions on 2026-12-02 (see "Decided by the owner") and, once pull request 125 had fixed the base game's known
bugs, said to rebase and start (2026-12-02).

Integration branch: `epic/implement-lost-fleet` (owner). Every slice below is its own branch cut from it and its own draft
pull request into it; the owner merges. Nothing of the expansion reaches `main` before the last slice. (The `dev-flow`
skill still names `develop/upgrade`, which is retired: every plan says so in its first lines.)

Decisions marked "owner" are the owner's. The rest are the author's calls and are listed again at the end.

## Before the first slice

The owner fixes the known bugs of the base game first, in work of their own, outside this design. The expansion
starts only when that is done (owner). So:

- No slice starts while `KNOWN-BUGS.md` still lists a rule as broken. The epic branch is brought up to `main`
  (`update-branch` skill) before slice 1 is planned.
- Every expansion rule is written and tested on a correct base. No `LF-` line is ever marked `known-bug` because
  a base rule under it is wrong.
- This document describes the code as it was on 2026-12-02 before the fixes. Each slice's plan reads the code
  again and follows what it finds.

Done on 2026-12-02: pull request 125 fixed the 31 known rule bugs, `KNOWN-BUGS.md` lists no broken rule, and the
epic branch was brought up to `main` at that commit.

## Intent

The app plays the base game of Gaia Project: 2 to 4 people, or one person against the Automa. The owner wants the
official expansion, The Lost Fleet (Feuerland / Capstone, rulebook v1.0, 2024), playable in full: by people, and
solo against the Automa with the changes the expansion's rulebook makes to it. The owner will test against the
Automa first; what a solo game cannot reach is proven by the browser robot (owner).

A game is played either with the expansion or without it, and that fact stays plain in the stored data (owner): it
is what later work will count on, above all statistics for game balance.

The rule tests of the base game (`Backend/Test/Rules.Test`) were written for this moment: they say what the base
rulebook says, so a change that breaks a base rule fails a test with the rule's name on it.

## Goals

1. Every rule and component of the expansion's rulebook is implemented, for 2, 3 and 4 players and for the solo
   game, and offered on the website.
2. One switch per game: base game or The Lost Fleet. A base game plays, is stored and is shown exactly as today.
3. The switch is stored in the game document and in a column of `games`. Every tile, token, faction and action
   space says which set it belongs to, in one place.
4. Every expansion rule has one line in the rule checklist and one rule test, with expected values taken from the
   rulebook and from the pictures of the components, never from the code.
5. The browser robot (`scripts/web-play.mjs`, `scripts/walk/`) creates and plays expansion games to the end, with
   2, 3 and 4 seats and solo, using ships, artifacts, the new planets and each of the four new factions (owner).
6. The three revised components (the standard tech tile, the advanced tech tile and the final scoring tile about
   planet types) show their old picture in a base game and their new picture in an expansion game (owner).

## Non-goals

- Statistics themselves. This design only makes the data ready for them.
- Parts of the expansion switched on one by one (the new factions without the ships, and so on). The rulebook
  treats the box as one unit.
- House rules, such as keeping the "4 Q.I.C. for a tech tile" action in 2-player games.
- The Automa playing one of the four new factions: the rulebook forbids it (LF p.11).
- More than 4 players.
- Fixes to base-game rules. They are done before the expansion starts, in work of their own (owner; see "Before
  the first slice").
- New pictures for base-game components. The picture source has them at the size the app already has.
- Translations.

## Anti-goals

- An expansion component in a base game: a tile in a shuffle, a faction in the random pick or in the Automa's
  list, an action offered.
- A base game whose stored document or whose views change. The replays of `Server.Test` and the rule tests of
  the base game are the proof, in every slice.
- A rule of the expansion judged in the browser. The engine stays the only judge.
- Expected values of a rule test copied from the engine, or from another implementation.
- "Is this an expansion game?" asked all over the rules code. The question is asked where content is chosen
  (setup, catalogs) and in the handful of rules the expansion changes, each named in this document.

## Sources of truth

| Source | Where | Cited as |
|---|---|---|
| The expansion's rulebook, English, v1.0 | `~/Downloads/GP_Exp_Rule_EN_V1_Web.pdf` on the owner's Mac; a text copy is made with `pdftotext -layout` | `LF p.N` |
| The components' pictures | `Frontend/Web/static/assets/Resources`, added by the branch `chore/lost-fleet-assets` | `LF art <path>` |
| The base rulebook and FAQ | as in `CHECKLIST.md` today | `RB p.N`, `FAQ "..."` |

Many values exist only as artwork: faction boards, ship boards, exploration boards, tiles. They are read from the
pictures, and the picture's path is the source.

The public repository `boardgamers/gaia-project` holds another implementation and a ledger of the values it read
from the artwork (`docs/lost-fleet/RULES_CLARIFICATIONS.md`, `COMPONENTS.md`). It is a second pair of eyes: a
value we read is compared with theirs, and a difference is settled by looking at the picture again, then by the
owner's physical copy. It is never a source, its owner's house rulings are not ours, and no code is copied from it
(it carries no licence). It has no Automa.

Pictures that are small today (the exploration boards at about 160 pixels, the Darkanians and Moweyds faction
boards at 1114 pixels and cut without their top track) will be replaced by the owner's scans. Where a picture is
not good enough to show, the board is drawn on screen instead (owner).

## Constraints

- Enums are stored and sent as numbers, and `Frontend/Web/src/lib/dto/enums.ts` mirrors them by order. New members
  are appended, never inserted.
- The contract between the two sides is kept by hand (`api-contract` skill): a slice that changes a ViewModel, an
  enum the website reads, an action or the schema names both sides and changes them in the same commit.
- The game document is read with System.Text.Json: unknown fields are ignored, a missing field takes its
  initializer. A base game stored today therefore reads as a base game. The app has no users, so no stored game is
  migrated.
- **Nothing new is written for a base game.** The document serializer writes every member (`GameDocumentSerializer`
  sets no ignore rule), and so does the server's JSON (`ServerJson`). So every member this design adds to the stored
  document, and every member it adds to a view, is nullable (or an enum whose base value is 0) and carries
  `[JsonIgnore]` with `WhenWritingNull` (`WhenWritingDefault` for such an enum), as `GameOptions.Automa` and
  `MoveEventViewModel` already do. On the website the matching member is optional (`?:`). This is the one place
  where the new members depart from the `api-contract` rule that a null arrives as `null`. Each new stored member
  is also copied in its class's `Clone()`. A test creates a base game and compares the member names of its document
  with the list `main` writes today.
- Lists kept by hand, each extended by the slice that needs it: the `[JsonDerivedType]` lists of `PlayerAction`,
  `PendingDecision`, `Income` and `PendingDecisionViewModel`; for a new `ActionType` its `[AvailableInPhase]`
  attribute, its `*ActionViewModel`, its case in `ActionReader` and its workflow in `lib/game-page/workflows/`; for a
  move only the Automa makes, `ActionReader.IsPlayedByTheServer`.
- No new route. Every new move goes through `POST api/GaiaProject/Action/{gameId}` (its group requires a signed-in
  user) and every new piece of state through the existing game view. `games` keeps row level security on with no
  policy; the grant the server's role has on the table covers the new column.
- **Refusals.** A move that is not allowed is refused the way the engine refuses today (handled false, with a
  message), never by an exception that reaches the client as an error: an expansion action or an expansion faction
  in a base game, a base Q.I.C. action in an expansion game (`QicActionHandler` would throw on the empty list
  today), an action whose space, tile, token or artifact is gone.
- `ActionEffectsApplier` applies effects in a hand-written order: each new effect class is placed in it.
- `pnpm rules:coverage` already exits 1 on `main`. A slice proves itself by adding no uncovered rules code of its
  own, not by turning that command green.

## Approaches

**How the expansion enters the engine.** Considered:

- (a) Switches in place: add the new members to the existing enums and check "expansion game?" wherever the
  behaviour differs. Quickest start. But the randomizer shuffles whole enums today, so one forgotten check puts an
  expansion tile in a base game, and afterwards nobody can say what the expansion changed.
- (b) Make room first, then fill it: reshape the few places that are hard-wired to the base game, without changing
  how a base game plays, proven by the rule tests and the replays; then add the expansion through those openings.
  Slower start. "What belongs to the expansion" becomes a stored fact.
- (c) A second rule set beside the first, the engine asking a rule-set object for every rule. The engine is not
  built that way: it would mean rewriting most handlers for one expansion.

Chosen by the owner: (b).

**In which order.** Considered: layer by layer (all the engine, then all the website), or slices that each end in
something playable. Chosen by the owner: playable slices, the solo game first, the new factions late, the 3- and
4-player maps last. The order is in "Slices".

## The switch

**Engine.** A new enum `Expansion { None = 0, LostFleet = 1 }` and a new member `GameOptions.Expansion`, `None` by
default, copied in `Clone()`. `GameManager.CreateGame` passes the options to `BoardRandomizer`, which today sees
the player ids and whether the game is solo. `GameManager.ValidateCreateGameCommand` refuses a value that is not a
member of the enum. The engine keeps ignoring `GameOptions.MapShape`, as today.

**Database.** A new migration adds `games.expansion text not null default 'none'` with a check constraint
(`'none'`, `'lost_fleet'`). `GameRow` gets the column, `SupabaseGameDataProvider.ToRow` fills it from the document
(the one place that turns `LostFleet` into `'lost_fleet'`), `db.ts` is regenerated. Text, not a number, because
people will read it in statistics queries. No index: two values, and nothing reads the column yet.

**Views.** `GameBaseViewModel` gets `Expansion? Expansion`, null for a base game and then left out of the JSON
(see Constraints). It is filled where the two views are built, `GameViews.Info` and `GameViews.State`
(`Backend/Server/Games/Views`). On the website: `Expansion` in `lib/dto/enums.ts`, `expansion?: Expansion` on
`GameBaseDto` and on `GameOptions` in `lib/dto/interfaces.ts`; a missing value reads as `None`.

**Website.** The new-game page gets one more choice in its first panel, "Game: Base game / The Lost Fleet", with
its line in the summary. `createGame` (`lib/remote/games.remote.ts`) checks and sends it in
`CreateGameCommand.options`. The game list and the game page show a small "Lost Fleet" mark on such a game.

**Sets.** Every component enum the randomizer or a picker draws from (`RoundScoringTileType`,
`FinalScoringTileType`, `StandardTechnologyTileType`, `AdvancedTechnologyTileType`, `RoundBoosterType`,
`FederationTokenType`, `Race`, `PowerActionType`, `QicActionType`, and the new enums below) is read through
one catalog: given the game's expansion and the purpose of the draw it answers "which members are in play". A
member says its set with an attribute, in the style the engine already uses for action costs and phases. There
are four sets:

| Set | In a base game | In an expansion game |
|---|---|---|
| base (no attribute) | in play | in play |
| base only | in play | out: the three Q.I.C. actions of the research board |
| Lost Fleet | out | in play, shuffled with the base members |
| Lost Fleet, ships only | out | dealt to the ships, never part of a general draw: the 3 new standard tech tiles (LF p.3) and the 8 new federation tokens (LF p.6) |

Everything that lists a component enum asks the catalog and never calls `Enum.GetValues` on it: `BoardRandomizer`,
`RaceUtils.RandomizeRaces`, the auction's draw in `Factory`, the human's random faction of a solo game in
`GameManager`, and in the server `ActivePlayerResolver` (the factions a player may pick, the
standard tiles on offer). A guard test in `Rules.Test/Guard` fails when code of the Engine or of the Server does.
`AutomaFactions` is a hand-written list of the seven factions the Automa plays, not a listing of the enum, and stays
as it is.
`SelectRaceActionHandler` and the bid handler refuse a faction that is not in the game's catalog.

In the first slice the catalog exists and every member is in the base set: the proof is that the base tests and
the replays do not move.

## The map

**What changes (LF p.4-5).** The space sectors are slid one space along each other, which opens single-space
holes between them; a single-hex **interspace tile** goes in each hole. **Deep space sectors**, 3 hexes each,
fill the notches along the outer edge.

| Players | Space sectors | Centre | Interspace tiles | Deep space tiles |
|---|---|---|---|---|
| 2, and solo | 01-07; 05, 06, 07 on their outlined side | 1 of 01-04 | 6 | 6: tiles 11-16 |
| 3 | 01-10 without 08; 05, 06, 07 outlined | 1 of 01-04 | 8 | 8, two of them side by side in the larger gap |
| 4 | all 10; 05, 06, 07 on their solid side | 2 of 01-04, next to each other | 10 | 8 |

| Interspace set | Ships | Asteroids | Protoplanet | Empty |
|---|---|---|---|---|
| Solo | Eclipse, T F Mars, Rebellion | 2 | 1 | 0 |
| 2 players | Eclipse, T F Mars, Twilight | 2 | 1 | 0 |
| 3 players | all four | 2 | 1 | 1 |
| 4 players | all four | 4 | 1 | 1 |

The sets and the contents of the 16 deep-space faces are read from the pictures (`Sectors/DeepSpace`,
`Sectors/Interspace`) and from LF p.2-6; the tables above are the author's reading and each cell becomes a
checklist line.

Rules of the layout, each a checklist line:

- Interspace tiles are placed at random. 2 players and solo: ship tiles alternate with the other tiles round the
  ring of 6 holes (LF p.4). 3 and 4 players: no ship tile within 3 spaces of another (LF p.4-5).
- Each deep-space tile shows a random side, in a random one of the 3 turns that fit its notch.
- If the final scoring tile "most asteroids" is in play and fewer than 6 asteroids are on the map, deep-space
  tile 16 is turned to its other side. The rulebook says so under the 2-player setup (LF p.4); the author applies
  it at every player count, since tile 16 is always in play. By the tile contents turning it always reaches 6: a
  test checks that over every combination of sides. So the scoring tiles are drawn before the map.
- The last player may still rotate the space sectors in setup (the existing option `RotateSectorsInSetup`);
  deep-space and interspace tiles are never rotated by a player.
- The engine's check that no two neighbouring hexes hold the same standard planet, and its repair by turning
  sectors (`MapService.FindInvalidHexes`, `FixInvalidHexes`), look at space-sector hexes only. The
  `AdjustSectors` handler refuses the id of a deep-space or interspace tile.
- Solo: the 2-player layout turned as LF p.11 shows (a row of 5 hexes along the top), with the solo set. It is a
  shape of its own.

**Model.** The map stays a flat list of `Hex` with absolute `Row`/`Column`. Distance, range and the federation
search already work from those and from adjacency, so they need nothing. What is added:

- `Hex.TileKind`: `SpaceSector` (0, what a stored base hex reads as), `DeepSpace`, `Interspace`.
- `Hex.Spaceship`: null, or which of the four ships sits on this interspace hex.
- `PlanetType` gets `Asteroids` and `Protoplanet`, appended.
- A deep-space tile is a sector of 3 hexes with its own id (`11a` ... `18b`); an interspace tile is a sector of 1
  hex with an id of its own per hole. Hex ids stay `{SectorId}-{Index}`.
- `MapShape` gets `LostFleet1P`, `LostFleet2P`, `LostFleet3P`, `LostFleet4P`, appended. `MapData.json` gets, per shape, the
  positions of the sectors, of the holes and of the notches, and the tile data. A game's shape is chosen from the
  expansion and the player count, in the one place that does it today (`BoardRandomizer`).
- `MapService` builds a tile from its own list of hex positions and its own turns: 19 hexes and 6 turns for a
  space sector as today, 3 hexes and 3 turns for deep space, 1 hex for interspace.

**What reads the tile kind.**

- A hex with a ship is not space: no satellite on it (LF p.10), no building. Empty interspace and deep-space hexes
  are space like any other.
- "Sectors" for scoring. Interspace tiles are never sectors (LF p.13, p.14). Which tiles count space sectors, deep
  space sectors or both is read tile by tile from its picture and text: the new tiles that show the 3-hex symbol
  count deep space sectors, the new round tile shows both symbols, and the Darkanians' institute names both (LF
  p.13). The base-game tiles about sectors (the final scoring tile and the two advanced tiles) count space
  sectors only (owner).
- The Automa's first mine goes nearest the centre of the map. Today the centre is a fixed coordinate of the base
  2-player layout (`AutomaSetup`); it becomes the middle hex of the centre sector, which is the same hex in a
  base game.

**Views and website.** `SectorViewModel` gets the tile kind, `HexViewModel` the ship, both left out in a base game.
The website stops placing tiles with numbers tuned per map shape: one formula turns the `row`/`column` the
server already sends into a position, for every tile kind, and a tile lays out its hexes from their own
`row`/`column` instead of the 19-hex index table. The proof for base games: on the shapes `Standard1P` to `Standard4P` (the
only ones `Map.svelte` handles) every hex centre lands where it lands today, within one pixel, checked by a
script that reads the positions before and after. Tile pictures: `Sectors/{id}.webp` as today, `Sectors/DeepSpace/{id}.webp`, `Sectors/Interspace/{name}.webp`.
The sector-rotation workflow offers space sectors only.

## New planets (LF p.10)

- **Protoplanet.** A mine needs 3 terraforming steps, for every faction; free steps count as on any planet. The
  builder gets 6 VP at once. No VP for a starting structure on a protoplanet.
- **Asteroids.** A mine needs an available Gaiaformer and no terraforming; the mine's own cost (1 ore, 2 credits)
  is not paid. The Gaiaformer is retired for the rest of the game: it carries a flag in the player's state, and it no longer
  counts as a Gaiaformer wherever Gaiaformers are counted (LF p.14, booster 1). The cost of a Gaia project follows
  the level reached on the research track and does not change. A faction that starts on an asteroid spends
  no Gaiaformer for it.
- The four new factions have no home planet: they pay these costs like everyone (LF p.7).
- The cost of a new planet type is decided before the per-faction terraforming table is read, so that table is
  not touched for base factions.
- "Planet types" now counts up to 11 kinds (LF p.3) in an expansion game.
- The rest (range, power to neighbours, round tiles for mines) is the existing "build a mine" action.

On the website the two planets are part of the tile pictures. The colonization overlay
(`Boards/Overlays/Colonization.webp`) covers the Q.I.C. actions of the research board and shows each player's
retired Gaiaformers; it arrives with the ships slice, when the Q.I.C. actions leave the board.

## The four ships

**State.** `BoardState.LostFleet`, null in a base game, holds what the expansion puts on the table:

- per ship in play: its id (`Spaceship` enum: Twilight, Rebellion, TFMars, Eclipse), the shuttles on its 4 spaces
  (player, space), its 3 action spaces (used or not), its stack of a new standard tech tile (Rebellion, T F Mars,
  Eclipse), its federation token, and on Twilight the artifacts;
- the extra advanced tile, its condition (25 VP, or 3 ships explored) and whether it was taken;
- the side of the economy tile;
- the colour row of the terraforming board (for the Moweyds and the Tinkeroids);
- in a solo game, the three Automa ship tiles. They are not stored (slice 4c): a tile lies action side up when the
  Automa has a shuttle on that ship, and its power tokens are that ship's action tokens of the round (LF p.12 places
  and removes the two together), so they are read from the ships' state above.

`PlayerState` gets: shuttles left, artifacts owned, retired Gaiaformers, and what the new factions need.

**Setup (LF p.5-6).** 2 players and solo: 3 ships (see the interspace sets); 3 and 4 players: all 4. The three new
standard tech tiles go at random on the ships that have a place for one, a stack of 4 each. 4 of the 8 new
federation tokens go at random, one per ship (3 with 3 ships). As many artifacts as players, at random, on
Twilight. A player has 3 shuttles, 2 in a 2-player game. In a solo game the person has 2, since the solo game
uses the 2-player setup, and the Automa 3 (LF p.11).

**Action: explore a ship (LF p.9).** A new `ActionType`. The ship's hex must be in range of one of the player's
planets, with Q.I.C. and the range bonuses counting as for a mine. The player needs a shuttle left and none on
that ship. The shuttle goes on the free space with the lowest number; unless it is the first on the ship, the
player charges the power printed on the space. The cost is printed on the player's exploration board: 5 VP; the
Bal T'aks 7 VP; the Taklons also move their brainstone to the Gaia area; the Nevlas and the Itars also discard 1
power token. Range is never measured from a ship.

**Action: use a ship's action space.** One new `ActionType` for all of them, carrying the ship and the space. The
player needs a shuttle on that ship, the space must be free this round, and the cost printed above it is paid
(Q.I.C., power with ore or knowledge, knowledge, or credits). The 12 effects are read from the ship pictures and
LF p.13-14. Ship spaces are reset with the other action spaces at the end of the round. In an expansion game the
research board has no Q.I.C. action spaces: its list is empty, and a posted Q.I.C. action is refused.

**Standard tech tiles on ships (LF p.10).** Whenever a player takes a standard tech tile, the tile of a ship they
have a shuttle on is among the choices; taking it advances one research area of their choice, as with the three
free tiles.

**Federation tokens on ships (LF p.10).** When a player forms a federation, the token of a ship they have a
shuttle on is among the choices, while it is there.

**Action: examine an artifact (LF p.9).** With a shuttle on Twilight: discard 6 power tokens from any areas, take
one artifact, get its effect (LF p.15 and the pictures in `Boards/Artifacts`). The rulebook sets no limit per
player, so a player may take several, in separate actions. The action is not offered when none is left. Not in
the solo game.

**The extra advanced tile (LF p.5, p.10).** A seventh advanced tile lies on the scoring board extension. To take
it, the first of the usual three conditions (level 4 or 5 in the tile's research area) is replaced by the
extension's: at least 25 VP, or 3 different ships explored. 2 players and the solo game always use the 25 VP
side; with 3 or 4 players the side is drawn at random in every game (owner; the rulebook allows it "in later
games"). Once taken it is gone: taking it again is refused.

**The economy tile (LF p.6).** One of its two sides, at random, replaces the income of levels 3 and 4 of the
economy area (`Boards/Overlays/EconomyPower.webp`, `EconomyVP.webp`).

**Website.** A "Ships" view: a fourth tab on desktop, a section on mobile. Each ship is its picture
(`Boards/Ships/{ship}.webp`) with overlays placed in percentages, as the research board does: shuttles, action
tokens, the tech stack, the federation token, the artifacts. What can be clicked comes from the server's
interaction state, which gets new lists (ships to explore, ship spaces, artifacts). A ship's hex on the map can be
clicked to explore it. The player's panel shows the shuttles left and the exploration board
(`Races/Exploration/{Race}.webp`). The log and the move events (pull request 123) get the new moves.

## Tiles and tokens

Each is a new member appended to its enum, in the Lost Fleet set, with its effect and its picture. Effects are in
LF p.13-15 and on the pictures.

| Kind | New | Pictures |
|---|---|---|
| Round boosters | 4 | `Boards/RoundBoosters/BOOdsp, BOOgfm, BOOgpr, BOOtyp` |
| Round scoring tiles | 3 | `Boards/ScoringTiles/RNDlab, RNDsec, RNDtyp` |
| Final scoring tiles | 3 | `Boards/FinalScoring/FINast, FINdsp, FINdst` |
| Advanced tech tiles | 6 | `Boards/TechTiles/ADVastP, ADVpiaV, ADVdspV, ADVdspP, ADVact, ADVter` |
| Standard tech tiles, on ships | 3 | `Boards/TechTiles/TEClfOreKnw, TEClfTer, TEClfNav` |
| Federation tokens, on ships | 8 | `Boards/Federations/FEDlf*` |
| Artifacts | 13 | `Boards/Artifacts/*` |

The three revised components keep their enum member: the rule is the same and the number of planet kinds grows.
One number differs: the count the final scoring tile gives the neutral player is 5 on the old picture and 6 on the
new one (`PointUtils` holds the 5 today), so an expansion game uses 6. The website picks the picture by the game's
expansion: `TECtyp`, `ADVtyp`, `FINtyp` in a base game, `TECtypLF`, `ADVtypLF`, `FINtypLF` in an expansion game
(owner). The three components that hold those picture names (`StandardTechnologyTile.svelte`,
`AdvancedTechnologyTile.svelte`, `FinalScoringTrack.svelte`) are also drawn in the log and in the move animations:
they read the expansion from the game page's state, not from a property each caller would have to pass.

In an expansion game the general draws are made from the base and the Lost Fleet members together: 6 round tiles,
2 final tiles, players + 3 boosters, 6 advanced tiles on the research board and 1 on the extension. The standard
tech tiles of the research board and the federation tokens of the supply are drawn from the base members only.

## Changes to the 14 base factions

They apply in an expansion game only. Each is a checklist line, read from LF p.8, p.9, p.11, p.16 and the
exploration boards (`Races/Exploration`):

- every faction's cost to explore (above);
- the Gleens' special action: one "build a mine", "start a Gaia project" or "explore a ship" with +2 range, once
  a round;
- the Xenos' free action: 1 ore for 1 power token in area III;
- the Lantids: 1 more power token in area I as income, and with fewer than 4 players the adjusted planetary
  institute tile (`Boards/Overlays/LantidsInstitute2P.webp` for solo and 2 players, `LantidsInstitute3P.webp`);
- the Ivits' starting power and the Bescods' starting knowledge as LF p.8 gives them;
- anything else the slice finds on an exploration board or on LF p.16 that differs from the base faction board.

## The four new factions

| Faction | Colour | Starts on | Starts with |
|---|---|---|---|
| Darkanians | pink | asteroids | 1 mine |
| Tinkeroids | pink | asteroids | the planetary institute |
| Moweyds | turquoise | protoplanet | 1 mine, and a shuttle on T F Mars |
| Space Giants | turquoise | protoplanet | 1 mine |

- **Colours.** One faction per colour in a game: the two pink factions share a board, and so do the two turquoise
  ones. The random pick and the pickers treat them as pairs, and the engine's arithmetic on faction numbers for
  colour pairs becomes a table. (Since pull request 125 the pickers refuse the second faction of a colour: SETUP-16.)
- **Placing the first structures (LF p.8)** becomes an ordered list of steps: the base factions except the Ivits
  as today; then the new factions, in turn order from the first player, each on a free planet of its starting
  kind; then the Ivits.
- **Terraforming.** Darkanians: 1 step for every standard planet. Space Giants: 2 steps. Moweyds and Tinkeroids:
  3 steps for three of the seven standard kinds, 1 step for the other four. Which three is settled at setup by
  the terraforming board (LF p.8): the seven colours are laid in a random row before factions are chosen; after
  the choice, each of these two factions takes the colours of the base factions in the game, then fills up to
  three from the row, in turn order when both are in the game. The Automa's faction counts as a base faction in
  the game. Nobody chooses anything, so this is computed and stored on the player. Gaia planets: 2 Q.I.C. for the Darkanians, the Tinkeroids and the Space Giants.
- **Abilities and planetary institutes (LF p.13).** Darkanians: with the institute, 2 credits and 1 knowledge the
  first time they colonize a planet in each space or deep-space sector. Moweyds: with the institute, once a
  round, an action that puts a power ring on one of their planets without one, raising its power value by 2 (6
  rings). Space Giants: a special action, "build a mine" with 2 free terraforming steps, a third step
  paid in ore when needed (LF p.11); the institute gives one tech tile at once, once. Tinkeroids: at the start of each round they choose one of their tinkering
  tiles (three for rounds 1-3, three for rounds 4-6, each used once), a new decision; with the institute they
  may use its action once a round.
- **Numbers** (starting resources, power, research, incomes, building costs) are read from the faction boards:
  `Races/Boards_original/{Tinkeroids, SpaceGiants, Darkanians, Moweyds}.webp`.
- **Website.** These four boards are the only ones that exist for the new factions, so the player board uses them
  whatever board set the base factions use, with a table of overlay positions per board (today the positions are
  shared, with special cases by faction name). Buildings in pink and turquoise, avatars, headers, tinkering tiles
  and the power ring are in the pictures branch.

## The Automa (LF p.11-12)

- Setup: the solo map above. Twilight and the artifacts are out. The Automa has 3 shuttles. The three Automa
  ship tiles (`Boards/Ships/Automa`) lie where the Q.I.C. actions were, in the order LF p.11 shows; one of them, at
  random, starts on its action side, and the Automa has a shuttle on that ship.
- Its "power / Q.I.C. action" counts as options: the free power actions of the research board, each ship tile on
  its ship side, and each free space of a ship tile on its action side. A ship side makes the Automa explore that
  ship for free and turns the tile; the spaces of that ship already used this round are marked on it at once. A space on an action side is covered, together with its free left neighbour,
  and the matching ship action spaces are taken for the round. A ship action the human uses is marked on the
  Automa's tile too. All marks leave at the end of the round.
- "Build a mine" tiebreak: asteroids count as 2 terraforming steps, protoplanets as 3. The new final scoring tiles
  add their conditions to the tiebreak, and the "longest distance" tile changes the upgrade tiebreaks, as the
  table of LF p.12 says.
- Difficulty: the Automa's starting VP by level, as LF p.12 lists them.
- The Automa's faction list stays the base factions (catalog).

## Where the remaining pieces show on the website

- The scoring board extension (`Boards/Overlays/ScoringBoardExtension.webp`, or the two strips
  `AdvancedTileShuttles.webp` and `AdvancedTileVP.webp`) sits under the scoring board with the extra advanced tile
  on it.
- The terraforming board (`Boards/Overlays/TerraformingBoard.webp`) with its colour row is shown while factions
  are chosen, because players choose with it in view (LF p.8), and stays reachable from the game page.
- The Tinkeroids' choice at the start of a round is a dialog with their remaining tinkering tiles
  (`Races/Tinkering`); the status bar says they are choosing, as for any pending decision.
- A power ring is drawn under the structure on its hex (`Markers/PowerRing.webp`).
- In a solo game the Automa's ship tiles lie on the Q.I.C. spaces and the colonization overlay is shown beside the
  research board (LF p.11).
- Nothing new waits on its own: the Ships view and the new decisions come with the one fetch of the game the page
  already makes.
- **Pictures or drawings.** Every board is shown with the picture the repository has today, small ones included
  (exploration boards, Automa ship tiles). No slice waits for the owner's scans. When a scan replaces a picture
  with another crop, its table of overlay positions is redone; that is expected for the Darkanians and Moweyds
  boards. A board is drawn only if its picture turns out unreadable on screen.

## Tests and the robot

- `CHECKLIST.md` gets a part "The Lost Fleet" with one table per chapter of the expansion's rulebook, ids
  starting with `LF-`. Each slice adds the lines of its rules and their tests; a rule the slice does not
  implement yet is `not-implemented`, never missing.
- The scenario helper gets fixed expansion boards (`Boards.LostFleet(players)`), an expansion option on
  `RuleGame.Start`, and the four new factions in `FactionBoards`.
- Every slice leaves the base rule tests and the replays of `Server.Test` green and unchanged. A slice that must
  touch a recorded snapshot of a base game says why in its pull request.
- Each slice records at least one expansion game with the robot and adds it to `Server.Test`. A later slice
  changes what an expansion game's views hold, so it records the earlier slices' expansion games again in the same
  commit. Recordings of base games are never touched.
- **The robot today** is a two-player walk (`scripts/walk/`) and `scripts/web-play.mjs`: no solo mode, no third or
  fourth seat, the first faction offered, a limit of 40 minutes and 400 turns, and "the game ended" as its only
  check. It gets, as tasks of the slices: an expansion option, and a way to run beside another checkout's apps on other
  ports (slice 1); a solo mode against the Automa (slice
  2); the slice's new moves (slices 3 to 8); a way to ask for a faction per seat (slice 7); 3 and 4 seats, and
  limits that fit them (slice 9).
- **What the robot must show at the end:** whole games solo and with 2, 3 and 4 seats; each of the four new
  factions played to the end at least once, using its ability; each ship explored and each of its three action
  spaces used; mines on asteroids and on a protoplanet. With dictated setups (below) its runs together also
  cover what a game deals at random: each of the 13 artifacts, each of the 8 ship federation tokens and each of
  the 3 ship tech tiles taken once; each new booster held and each new round, final and advanced tile in play
  once; both sides of the extension and of the economy tile; both sides of the Lantids' tile. A run that misses
  its target fails. The robot proves that the website can play these; the rule tests prove the rules.
- The text copy of the expansion's rulebook is made by each plan's first task with `pdftotext -layout` from the
  owner's file into a path git ignores. It is never committed.

## A dictated setup, in development only

Nothing lets a game be created with chosen pieces today: creation takes players and options. The create command
gets an optional setup that dictates any of: the faction of each seat, the round and final scoring tiles, the
boosters, the tech tiles and their places, the pieces on each ship, the artifacts, the sides of the extension, of
the economy tile and of the deep-space tiles, the places of the interspace tiles, the colour row of the
terraforming board. What it does not dictate is drawn as usual, and what it dictates must be legal for the game
(a piece of the game's sets, the right number of each); otherwise creation is refused with a message.

The server accepts it only in its development environment, the way the recorder is enabled only there; anywhere
else a create command that carries one is refused (owner). The website knows nothing of it: when the robot dictates a setup it posts the create command to the server itself,
then plays the game in the browser as usual. A setup the server refuses is answered with a 400 and the reason. It is not stored: the game document holds the board it
produced, as for any game.

Slice 1 brings it for the pieces of the base game, which also serves base games; each later slice adds its own
pieces. The owner can use it by hand to reach a piece on purpose.

## Slices

Each slice is one plan and one draft pull request into `epic/implement-lost-fleet`, built in this order.
"Playable" means on the epic branch.

| # | Slice | Brings | Playable afterwards |
|---|---|---|---|
| 0 | Pictures | `chore/lost-fleet-assets` (done, local) | - |
| 1 | The switch | option, column, views, new-game form, catalog, the dictated setup for base pieces; no rule changes | a "Lost Fleet" game that still plays as a base game |
| 2 | The map | tile kinds, the 2-player and solo layouts, website placing by coordinates, the Automa's centre; the new planets are on the map but cannot be colonized yet and the Automa leaves them out | solo and 2 seats on the new map |
| 3 | New planets | asteroids, protoplanets, retired Gaiaformers, 11 planet kinds, the Automa's step count for them (LF p.12) | mines on the new planets |
| 4 | Ships | shuttles, exploring, ship actions, ship tech tiles and federation tokens, Q.I.C. actions off the research board, overlay, economy tile, extra advanced tile, the Automa's ship tiles; then Twilight and artifacts | a solo game with ships |
| 5 | Tiles | new boosters, round, final and advanced tiles, revised pictures, the asteroid minimum | - |
| 6 | Base factions | the changes to the 14 | - |
| 7 | New factions | the four, the placing order, the terraforming board | a person plays a new faction against the Automa |
| 8 | Automa, the rest | tiebreaks, difficulty | the full solo game |
| 9 | Larger maps | the 3- and 4-player layouts, the robot's full games | everything |

Until slice 9 a Lost Fleet game is created solo or with 2 players only: the server refuses 3 or 4 seats with a
message, and the new-game page says so before the launch (author's call). The tests of a Lost Fleet game get a
known board from a dictated map (slice 2 adds the map to the dictated setup).

Slice 4 is built in parts, each its own plan and branch (author's call): 4a the ships' state, shuttles and the
explore action with the Ships view; 4b the ships' twelve action spaces for the players; 4c the Q.I.C. actions
leaving the research board, the colonization overlay and the Automa's ship tiles (together, so that the Automa
never loses its Q.I.C. options; until then a Lost Fleet game keeps the research board's Q.I.C. actions beside the
ships'); 4d the ships' standard tech tiles and federation tokens; 4e the extra advanced tile, the economy tile and
the scoring board extension; 4f the Twilight's artifacts.

The Automa must not break on the way: slice 2 keeps it starting and playing on the new map, slice 4 gives it its
ship tiles, because that is when the Q.I.C. actions it counts on leave the board.

## Decided by the owner

Asked on 2026-12-02, after the two reviews:

1. **Known bugs of the base game.** The owner fixes them first, separately; the expansion starts only afterwards
   (see "Before the first slice"). Done with pull request 125. The cases the reviews named were: range counted from satellites too
   (ACT-MINE-11), moves not checked against the possible ones (TURN-04 and its family), the level condition of
   an advanced tile never checked (TILE-ADV-02), two factions of one colour (SETUP-16), a neutral player in
   3-player games (SETUP-35).
2. **A dictated setup:** yes, in development only.
3. **The extra advanced tile with 3 or 4 players:** a random side in every game.
4. **"Sectors" on the base-game tiles:** space sectors only.

Earlier in the same conversation: the whole expansion for people and for the solo game; the game is with or
without the expansion and the data says so; the robot supports the expansion; the old picture of a revised tile
in a base game and the new one in an expansion game; approach (b); the order of the slices; pictures from the
randomizer site, the publisher's page and Board Game Arena, with the owner's scans to come.

## What is left to the builder

- The coordinates of the three layouts in `MapData.json` (worked out from LF p.4-5 and checked against the
  pictures there), and the name and shape of the catalog and of the set attribute.
- The names of the new enum members, actions, decisions and view members, within the rules above (appended,
  both sides in one commit, left out for a base game).
- How the ship pictures' overlay positions are stored on the website.
- The wording of each checklist line.

## The author's calls

- One switch, not parts (non-goal 2), with `Expansion` as an enum so a later expansion has a place.
- The column is text, with no index; the option is also in the document.
- New members of the document and of the views are left out for a base game.
- Four sets in the catalog, so that ship-only pieces never enter a general draw.
- The asteroid minimum (tile 16) holds at every player count.
- In a solo game the person has 2 shuttles. Confirmed by the owner, 2026-12-03.
- A player may take several artifacts.
- The Automa's colour counts as a base faction's on the terraforming board.
- Boards are shown with today's pictures; no slice waits for scans.
- The three revised components keep their enum member; only the picture and the count of planet kinds differ.
- Deep-space tiles get a random turn as well as a random side.
- A hex carries its tile kind and its ship; tiles are not a new list beside the hexes.
- The terraforming board's colours are computed at setup, with no decision for the player.
- The new factions always use their original boards on the website.
- One design for the whole expansion, one plan per slice; the Lost Fleet choice is visible on the epic branch from
  slice 1 on, since nothing reaches `main` before the end.
- The other implementation is used to cross-check values only.
- The robot dictates a setup by calling the server itself; the website carries no code for it.
- Lost Fleet games for 3 or 4 seats are refused until their layouts exist (slice 9).
- The website keeps the placing code of the four base map shapes as it is (their tiles have small gaps no formula
  gives) and places the Lost Fleet shapes from the coordinates; inside a tile every hex is placed from its
  coordinates, proven equal to the old placing by `scripts/hex-position-proof.mjs`.
- A map is dictated whole or not at all.
- The Lantids' mine beside another player's on asteroids or a protoplanet is built as on any other planet: the
  mine's cost, no terraforming, no Gaiaformer, no 6 VP, no new planet type (the rulebook is silent). Confirmed by the
  owner, 2026-12-03.
- Retiring a Gaiaformer does not change the cost of a Gaia project, which follows the research level.
- A mine that follows free terraforming steps cannot be an asteroid mine (the Lantids' mine beside another
  player's on asteroids included): asteroids take no terraforming. Nor can it be on a Gaia planet, printed or made by a
  Gaia project, which takes no terraforming either: the engine refuses it, in a base game too (owner ruling,
  2026-12-03; before, the base game only left it out of what the page offered). The rulebook does not say so.
  Confirmed by the owner, 2026-12-03.
- The robot's protoplanet mine waits for the larger maps; slice 3 requires its asteroid mine.
- The layout of the 2-player map follows the picture of LF p.4 (the sectors slid the way it shows); its mirror
  image would be as legal by the text.
- The mine a ship's tech tile or federation token gives is the last thing of the action that gave it and may be given
  up; the two with free terraforming steps cannot go on asteroids or a Gaia planet; the pieces on the ships are
  dictated whole or not at all (slice 4d's plan lists these calls in full).
- The scoring board extension's 25 VP are a threshold, not a cost; the Automa never takes the extension's tile; the
  extension's side is always the 25 VP one until 3 and 4 seats exist (slice 9); the Economy tile covers the income of
  levels 3 and 4 only, and its VP are gained with the income (slice 4e's plan lists these calls in full).
- The 6 power tokens of an artifact are discarded from area I first, then II, then III, the Taklons' brainstone last; the federation artifact is refused to a player without a federation token; the two mine artifacts count wherever a player's mines are counted without their place on the map (slice 4f's plan lists these calls in full).
- The new tiles (slice 5): a Gaiaformer counts for its booster once gained and until used for asteroids; an asteroid is colonized by a structure or the asteroid artifact, not by the Lantids' shared mine; a player without the structures of the distance tile scores nothing on it; a dictated map is never turned for the asteroid minimum (slice 5's plan lists these calls in full).
- The base factions (slice 6): the Gleens' special action is a move of its own that leaves the mine, the Gaia project or the exploration owed, as the range booster does, and does not add to another action's range; the Xenos' new token is power at once; with the solo/2-player tile a Lantids mine beside another player's on a Terra planet gives 2 knowledge once; the tile goes by the number of players with the Automa counted; nothing else of a base faction changes (slice 6's plan lists these calls in full).
