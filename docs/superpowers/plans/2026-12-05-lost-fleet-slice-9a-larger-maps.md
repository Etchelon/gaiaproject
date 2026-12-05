# The Lost Fleet, slice 9a: the 3- and 4-player boards, and 3 and 4 seats on the website — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A Lost Fleet game is created and played with 3 or 4 seats, on the expansion's boards for those counts.
- **The 3-player board (LF p.4):** sectors 01 to 10 without 08, with 05, 06 and 07 on their outlined side. One of 01 to 04 lies in the centre, six sectors are slid round it, and two more are slid onto the ring. That leaves 8 holes and 8 notches. Two deep space tiles lie side by side in the larger gap.
- **The 4-player board (LF p.5):** all ten sectors, with 05, 06 and 07 on their solid side. Two of 01 to 04 lie next to each other in the centre, with eight sectors slid round them. That leaves 10 holes and 8 notches.
- **Each board's pieces:**
  - its interspace set: the four ships, the asteroids, the protoplanet and the blank tile;
  - no ship tile within 3 spaces of another;
  - the eight deep space tiles 11 to 18;
  - the asteroid minimum.
- **The ship pieces at these counts:**
  - all four spaceship boards;
  - 3 shuttles a player;
  - the three kinds of ship tech tiles;
  - four ship federation tokens;
  - 3 or 4 artifacts;
  - the scoring board extension on a random side in every game (owner ruling, 2026-12-02);
  - the Lantids' 3-player tile.
- **The server stops refusing** 3 or 4 seats, and the new-game page stops saying so.
- **The website** draws the two new boards from their coordinates. Base 3- and 4-player games are drawn exactly as today.
- **The robot** seats 3 or 4 players. It plays the opening of a dictated 3-player game and of a dictated 4-player game, and both are recorded.

**The split: slice 9 is built in two parts, each its own plan, branch and squash-merge (author's call).**
- **9a (this plan, 7 tasks):** the two boards in the engine, the dictated setup and the rule tests' boards for them, the seat refusal lifted on both sides, the website drawing, the pieces at 3 and 4 players with their rule tests, and the robot's 3 and 4 seats for an opening, recorded.
- **9b (scope note at the end):** the robot's whole games with 2, 3 and 4 seats and solo, with limits that fit them, and the spec's end-of-epic list "What the robot must show at the end … A run that misses its target fails". That list is a ledger of about 50 targets over many dictated runs, plus a checker that fails on a miss.
- **Why this split:**
  - Slice 9 as one plan would be about 14 tasks. Its two halves have different risks (geometry and contract against long robot runs) and different reviewers' questions.
  - The robot's seats are **in 9a**, not 9b. The spec asks every slice (and every part of slice 4) to record at least one expansion game with the robot. It is also the only browser proof that the website draws the two new boards. Seating 3 or 4 players for an opening is one task of script changes: sign-in, profile and the round script already work per seat tag. Whole games with 4 browsers, and the limits they need, are the risky half, and they go to 9b.

**Architecture:**
- **Stored and view members:** none, and no route, no migration, no enum member. `MapShape.LostFleet3P` (9) and `LostFleet4P` (10) already exist on both sides (slice 2). `ExtensionSide` already exists in the stored model, the view model and `enums.ts` (slice 4e). The website already draws both sides of the extension (`ScoringBoardExtension.svelte`).
- **Map data** (`MapData.json`): two new shapes, laid out on the same slid lattice as the 2-player board (see "The boards, in the app's coordinates"). `MapShapeData` gains two members:
  - `CentreSectorCount` (default 1; 2 for the 4-player board);
  - `MinimumShipDistance` (5 for the 2-player and solo boards, LF p.4 "each spaceship is 5 spaces away from each of the other spaceships"; 4 for 3 and 4 players, LF p.4-5 "a spaceship tile should not be within 3 spaces of another").
- **Ships on holes, the same way for every Lost Fleet shape:** list every set of holes whose pairwise distance reaches the minimum, draw one set at random, shuffle the ships onto it and the other tiles onto the rest. This is bounded by construction, with no retry loop. On the 6-hole ring only the two alternations qualify, so the 2-player draw keeps the same possible outcomes.
- **The dictated setup** is judged against the shape of its seat count. It gains `ExtensionSide?`. The website knows nothing of a dictated setup; the robot is the only caller.
- **What reads "the centre":**
  - `AutomaSetup.CentreHex` (solo only, so always the solo board);
  - `MapService.PutACandidateInTheCentre`, which places `CentreSectorCount` candidates on positions 0 and 1;
  - `DictatedSetupValidator.ValidateSectors`, where the first `CentreSectorCount` named sectors must be different candidates.
  - Nothing else in the Engine, the Server or the website reads it (searched: `CentreSector`, `CentreHex`, `SectorNumber`, `centreSector`).

**Tech Stack:** C# / .NET 11 (Engine, Server, xunit), SvelteKit 5 (`Frontend/Web`), Playwright scripts (`scripts/walk`).

**Spec:** `docs/superpowers/specs/2026-12-02-lost-fleet-expansion-design.md`, these sections:
- "The map": the tables per player count, the interspace sets, the layout rules, the model;
- "Setup (LF p.5-6)": 3 and 4 players get all 4 ships, 3 shuttles a player, as many artifacts as players;
- "The extra advanced tile": "with 3 or 4 players the side is drawn at random in every game (owner)";
- "Changes to the 14 base factions": the Lantids' 3-player tile;
- "Constraints": nothing new written for a base game, enums appended, the contract kept by hand, refusals the engine's way;
- "Tests and the robot": "3 and 4 seats, and limits that fit them (slice 9)", and "What the robot must show at the end", which goes to 9b;
- "Slices": row 9, and "Until slice 9 a Lost Fleet game is created solo or with 2 players only: the server refuses 3 or 4 seats with a message, and the new-game page says so before the launch";
- the author's calls: "the extension's side is always the 25 VP one until 3 and 4 seats exist (slice 9)" and "The asteroid minimum (tile 16) holds at every player count".

**Rulebook text.** `.rulebook/lost-fleet.txt` holds the expansion's rulebook: LF p.2 at about lines 30-80, LF p.3-4 at about lines 115-175, LF p.5 at about lines 176-232, LF p.6 at about lines 233-275. It is git-ignored. When it is missing, run `pdftotext -layout ~/Downloads/GP_Exp_Rule_EN_V1_Web.pdf .rulebook/lost-fleet.txt`. **The pictures of LF p.4-5 are not in the text copy**, but the rulebook PDF is on this machine: `C:/Users/andre/Downloads/GaiaProject_LostFleet_Rulebook.pdf`. The Gate 2 reviewer rendered LF p.4-5 (crops in the scratchpad's `lfpdf/`: `two.png`, `three.png`, `four.png`, `p4.png`, `p5.png`) and recomputed every table independently (scratchpad `geo/geo.py`). The pictures agree with the plan:
- the 3-player extras X = C+v0+v1 and Y = C+v1+v2;
- the side-by-side deep space pair bordering sectors {2, 7, 8};
- the notches N1-N8;
- the 4-player centres along v1;
- the hole and notch counts;
- the sectors' sides;
- the interspace sets;
- the 5 and 21 legal ship sets. The pictures' own ship placements are among them.

Two things are still unverified: the slide direction (open question 2) and the board's look on screen (Task 6's screenshots). The tests assert structure, plus a copy of the plan's tables.

**Branch:** `feat/lost-fleet-larger-maps-a`, cut from `epic/implement-lost-fleet` where slice 8 is squash-merged. Start commit: `c246d21a` ("feat: the Automa's last tiebreaks and its difficulty in the Lost Fleet (slice 8)").
- The controller makes the branch; no task creates or switches a branch.
- When the part is done, the controller squash-merges it into `epic/implement-lost-fleet` on this machine.
- Nothing is pushed, this plan opens no pull request, and nothing ever touches `main`.
- The `dev-flow` skill still names `develop/upgrade`: that branch is retired, so ignore those lines.

**Owed to 9b, to be said in the report of the last task:**
- (a) The robot's whole games at 3 and 4 seats, and its limits for them.
- (b) The spec's end-of-epic robot list, with its ledger and its failing checker.
- (c) The known red: the two-seat walk's live check 2, which fails as on `main`.
- (d) The robot's protoplanet mine (spec: "The robot's protoplanet mine waits for the larger maps").
- (e) The Lantids' 3-player tile and the extension's Shuttles side shown in a whole game.

**What slices 1 to 8 leave, which this plan builds on.** Read the code, it is the authority. This plan was written on 2026-12-05 against `feat/lost-fleet-automa` at `af3205d5`, slice 8 in its final review, and revised after Gate 2 against `epic/implement-lost-fleet` at `c246d21a`, the start commit, with slice 8 merged. Where a name or a line below differs from the code at the start commit, follow the code and say so in the report.

**Engine:**
- `Enums/MapShape.cs`: `Custom, Standard1P … Standard4P, IntroductoryGame2P, IntroductoryGame34P, LostFleet1P (7), LostFleet2P (8), LostFleet3P (9), LostFleet4P (10)`. Mirrored in `enums.ts`.
- `Logic/Board/Map/MapData.json`:
  - `hexPositions`: the 19 offsets of a sector from its top-left corner;
  - `sectors`: `1` … `10`, plus `5outlined`, `6outlined`, `7outlined`;
  - `mapShapes`: shapes 1 to 8;
  - `deepSpaceFaces`: `11a` … `18b`, all sixteen, already there.
  - Shapes 7 and 8 have `usedSectors`, `sectorPositions` (the centre first), `centreSector: 0`, `centreCandidates: ["1","2","3","4"]`, `holes`, `notches`, `deepSpaceTiles: ["11".."16"]` and `interspace`. Shapes 1 and 2 have `centreSector: 3`. Shapes 3 and 4 (base 3P, 4P) have no centre and no holes.
- `Logic/Board/Map/MapService.cs`:
  - `MapShapeData` (about line 49);
  - `CentreSectorOf(shape)` (about line 111);
  - `CreateMap` (about line 173): shuffle, `PutACandidateInTheCentre`, `AssembleSectors`, then the repair loop with `goto CREATION`, then `LostFleetMapBuilder.CreateHexes` when the shape has notches;
  - `PutACandidateInTheCentre` (about line 251): inserts **one** candidate at `CentreSector`;
  - `FindInvalidHexes` and `FixInvalidHexes` work on space-sector hexes only;
  - `RotateSector` throws for a tile that is not a space sector;
  - `Distance(Hex, Hex)` (about line 493).
- `Logic/Board/Map/LostFleetMapBuilder.cs`:
  - `DrawDeepSpace`: tiles of `shape.DeepSpaceTiles`, shuffled, one per notch, each with a random side and turn;
  - `DrawInterspace` (line 103): **ships on every second hole by parity**, which is only right on a 6-hole ring;
  - `EnsureTheSetFillsTheHoles`;
  - `DeepSpaceHexes`, numbered `SectorPositions.Count - 1 + notch`, and `InterspaceHexes` (`I<h>`), numbered after the notches;
  - the asteroid minimum: tile 16 turned when `atLeastSixAsteroids` and fewer than 6.
- `Logic/Board/BoardRandomizer.cs`:
  - `_nPlayers` counts the seats, the Automa's included (a solo game has 2);
  - `MapShapeOfTheGame` (about line 152) throws `"The Lost Fleet has no board for {n} seats yet."` for 3 and 4;
  - `LayExtensionAndEconomyTile` (about line 75) always sets `Side = ExtensionSide.VictoryPoints`, with the comment "slice 9 adds the draw of the side for 3 and 4 players";
  - `RandomizeShips` deals by the ships on the map: tech tiles to ships with a place (`LostFleetRules.HasATechTilePlace`), one token per ship, `_nPlayers` artifacts on the Twilight. All of this already follows the player count.
- `Logic/GameManager.cs`, `ValidateCreateGameCommand` (about line 209): `if (command.Options?.Expansion == Expansion.LostFleet && playerNo is 2 or 3)` refuses with `"The Lost Fleet is playable solo or with 2 players for now."` (`playerNo` counts the invited players).
- `Commands/DictatedSetupValidator.cs`:
  - `LostFleetShape(options)` (about line 130) returns `LostFleet1P` or `LostFleet2P` only;
  - `ValidateSectors` reads `shape.CentreSector!.Value`, one centre;
  - `ValidateInterspace` (about line 323) checks the ship parity and answers `"… with a ship on every second hole."`;
  - `ValidateShips` and `ValidateArtifacts` read the shape's ships.
- `Commands/DictatedSetup.cs`: no `ExtensionSide` member.
- `Logic/LostFleet/LostFleetRules.cs:36`: `Shuttles` is 3, or 2 for a person when `game.Players.Count == 2`.
- `Logic/LostFleet/BaseFactionChanges.cs:56`: `LantidsInstituteTile(expansion, players)` gives `SoloAndTwoPlayers` up to 2, `ThreePlayers` at 3, null at 4.
- `Logic/Automa/AutomaSetup.cs:21`: `CentreHex(map)`, used by the solo game only.

**Rule tests:**
- `Scenario/Boards.cs:167`: `LostFleet(int players)` and `LostFleetShips(int players)` throw for anything but 1 and 2. `LostFleetArtifacts` = `{ Immediate3Credits3Ores, AsteroidMine }`; `LostFleetBoosters` holds 5.
- `Scenario/RuleGame.cs:110`: `StartLostFleet(Action<DictatedSetup>, params Race[])` throws unless exactly 2 races. `Create(int players, GameOptions)` (line 230).
- `LostFleet/MapLayoutTests.cs`: helpers `Neighbours`, `Distance`, `SectorOffsets`, `InSpaceSector`, `Ships`, `InterspaceWith`; `ALostFleetGameForThreeOrFourSeatsIsRefusedForNow` (line 239) is replaced in Task 3.
- `LostFleet/DeepSpaceFacesTests.cs`: a theory over faces `11a` to `16b` that creates 2-player games, which never hold tiles 17 and 18.
- `LostFleet/AsteroidMinimumTests.cs`: a table of the asteroids on faces 11a to 16b.
- `LostFleet/BoardsSetupTests.cs`: LF-BOARD-02.
- `LostFleet/ShipsSetupTests.cs`: LF-SHIP-01, -02.
- `LostFleet/ShipPiecesSetupTests.cs`: LF-SHIP-38, -39.
- `LostFleet/ArtifactsSetupTests.cs`: LF-SHIP-55.
- `LostFleet/LantidsInstituteTileTests.cs`: LF-BASE-08.
- `LostFleet/MapSpacesTests.cs:122`: LF-MAP-15, the model for LF-MAP-16.
- `Variants/DictatedSetupTests.cs:382`: an `InlineData` that expects `"with a ship on every second hole"`.
- `CHECKLIST.md`: the `not-implemented` rows this plan turns `tested` are **LF-MAP-10, LF-MAP-11, LF-MAP-16, LF-BOARD-03**. No other `LF-` row is `not-implemented`. The highest map id is LF-MAP-17.

**Server:** nothing reads the seat count of a Lost Fleet game, beyond the engine's refusal. `BoardViews.Map` sends `Rows`, `Columns` (both maxima), `Shape`, and per sector `TileKind`, `Number`, `Row`, `Column`, `Hexes`. Unchanged.

**Website:**
- `src/lib/game-page/game-board/map/Map.svelte`:
  - `isDrawnFromCoordinates` (line 95) is true for `LostFleet1P` and `LostFleet2P` only;
  - `getSectorXOffset` and `getSectorYOffset` return 0 for those two and throw `Shape … not handled` for any other shape they do not list;
  - `calculateDimensionsFromCoordinates` assumes the smallest row and column are 0.
- `Sector.svelte`: places every tile kind from coordinates. The deep space picture's turn comes from the tile's turn and from the notch's form (one hex on the left, or two). That is generic.
- `src/routes/new-game/+page.svelte`:
  - `tooManyForLostFleet` (line 131) blocks `canStart` (line 132);
  - its note (line 399): `The Lost Fleet is playable solo or with 2 players for now`.
- `workflows/setup-phase/adjust-sectors.workflow.ts:34` already offers space sectors only.

**Robot:**
- `scripts/walk/walk.mjs` signs in and names `p1` and `p2` (lines 90-93), creates the game (`03-create.mjs` with the other player's name), then runs `06-round.mjs`, `07-list` per player, `09-rollback`, `10-rename`, `13-refused` (its own 2-player game), and `12-live` and `06-round` with `LIVE=1` (two-player live checks).
- `01-signin.mjs` and `02-profile.mjs` work for any tag.
- `06-round.mjs` hard-codes `['p1','p2']`: browsers, counters, "the other page" after a move, and the `artifacts: p1 <n>, p2 <m>` line, which `walk.mjs` parses with `/^artifacts: (p1 \d+, p2 \d+)/`.
- `08-reject.mjs` picks the idle one of p1 and p2.
- In `common.mjs`:
  - `checkBoardPieces` (line 193) requires `extension.side === 0`;
  - `checkFactions` requires the Lantids' tile to be `SoloAndTwoPlayers`;
  - `checkArtifacts` already counts the seats.
- Fixture `scripts/fixtures/setups/lost-fleet-2p.json`: factions `[6,1]` (Xenos, Terrans), the 2-player dictated map, ships `[{0,fed 48},{2,tile 10,fed 50},{3,tile 11,fed 49}]`, `economyTile` 0, `extraAdvancedTile` 3, `artifacts` `[1,4]`.
- The last game letters used are AI to AL (slice 8). This plan uses AM to AR.

## The boards, in the app's coordinates

How they were built, so that a reviewer can redo it:
- **The grid.** The app's hexes are flat-topped; a hex is `(row, column)`, and its neighbours are `(row ± 2, column)` and `(row ± 1, column ± 1)`. A space sector's position is its top-left corner, and its middle hex (index 9) is at position + (4, 2).
- **The lattice.** The 2-player board puts the six outer sectors at these offsets from the centre, clockwise from the top: `v0 (-9, 1)`, `v1 (-3, 5)`, `v2 (6, 4)`, `v3 (9, -1)`, `v4 (3, -5)`, `v5 (-6, -4)`. These are the slid lattice: two touching sectors border each other along 2 spaces, and every three mutually touching sectors leave one hole between them.
- **The 3-player board:** the centre C, the ring C + v0 … C + v5, then **X = C + v0 + v1** and **Y = C + v1 + v2**, which is placed last. Each touches two ring sectors, which gives 6 + 2 = 8 holes. X, the ring sector C + v1 and Y surround the empty lattice place C + 2·v1, whose concavity holds two notches side by side: the larger gap, by Y.
- **The 4-player board:** the centres A and **B = A + v1** (side by side), then the eight lattice places that touch A or B. That gives 10 holes.
- **A hole** is an uncovered hex whose six neighbours are all covered. **A notch**, for two touching sectors and an absent lattice place touching both, is the hole that place would close plus the 2 hexes of that place next to it.
- **The order of the lists.**
  - Notch hexes are listed by the notch's form, as on the 2-player board. With one hex in its leftmost column: that hex, the top right one, the bottom right one. With two: the top left one, the right one, the bottom left one.
  - Holes and notches are listed clockwise round the board's centre of gravity, starting from the top.
  - Every coordinate is shifted so that the smallest row and column are 0.
- **The check.** This procedure, run on the 2-player lattice, gives exactly the sector positions, holes and notches of shape 8 in `MapData.json`, in their order (checked while writing this plan). The 3- and 4-player tables below come from the same procedure.

**3 players** (`LostFleet3P`, 203 hexes: 171 in space sectors, 8 interspace, 24 deep space; rows 0 to 29, columns 0 to 18):

| Piece | Positions |
|---|---|
| Space sectors, number 0 to 8 | 0 centre (12, 5); ring, clockwise from the top: 1 (3, 6), 2 (9, 10), 3 (18, 9), 4 (21, 4), 5 (15, 0), 6 (6, 1); 7 = X (0, 11); 8 = Y, placed last (15, 14) |
| Holes H1..H8 | (12, 9), (8, 11), (18, 13), (17, 10), (21, 8), (20, 5), (15, 4), (11, 6) |
| Notches N1..N8 | N1 (2,9) (1,10) (3,10) · N2 (9,14) (8,15) (10,15) · N3 (12,15) (13,16) (14,15) · N4 (23,14) (24,15) (25,14) · N5 (26,9) (27,10) (28,9) · N6 (25,2) (24,3) (26,3) · N7 (13,0) (14,1) (15,0) · N8 (5,4) (4,5) (6,5) |

- Each hole lies between three sectors: H1 {0,1,2}, H2 {1,2,7}, H3 {2,3,8}, H4 {0,2,3}, H5 {0,3,4}, H6 {0,4,5}, H7 {0,5,6}, H8 {0,1,6}.
- The notches touch the sectors N1 {1,7}, N2 {2,7}, N3 {2,8}, N4 {3,8}, N5 {3,4}, N6 {4,5}, N7 {5,6}, N8 {1,6}.
- N2 and N3 are the only two notches with neighbouring hexes: the larger gap, between X, sector 2 and Y.
- Hole distances: neighbouring holes round each sector are 3 apart, and no two holes are 4 apart.
- The ship sets with every two ships at least 4 apart are exactly five: {H1,H3,H5,H7}, {H2,H3,H5,H7}, {H2,H3,H5,H8}, {H2,H3,H6,H8}, {H2,H4,H6,H8}.

**4 players** (`LostFleet4P`, 224 hexes: 190 in space sectors, 10 interspace, 24 deep space; rows 0 to 29, columns 0 to 19):

| Piece | Positions |
|---|---|
| Space sectors, number 0 to 9 | centres 0 = A (12, 5) and 1 = B (9, 10); outer, clockwise: 2 (0, 11), 3 (6, 15), 4 (15, 14), 5 (18, 9), 6 (21, 4), 7 (15, 0), 8 (6, 1), 9 (3, 6) |
| Holes H1..H10 | (8, 11), (9, 14), (14, 15), (18, 13), (17, 10), (21, 8), (20, 5), (15, 4), (11, 6), (12, 9) |
| Notches N1..N8 | N1 (2,9) (1,10) (3,10) · N2 (3,16) (4,17) (5,16) · N3 (15,18) (14,19) (16,19) · N4 (23,14) (24,15) (25,14) · N5 (26,9) (27,10) (28,9) · N6 (25,2) (24,3) (26,3) · N7 (13,0) (14,1) (15,0) · N8 (5,4) (4,5) (6,5) |

- Each hole lies between three sectors, and each touches a centre: H1 {1,2,9}, H2 {1,2,3}, H3 {1,3,4}, H4 {1,4,5}, H5 {0,1,5}, H6 {0,5,6}, H7 {0,6,7}, H8 {0,7,8}, H9 {0,8,9}, H10 {0,1,9}.
- The notches touch N1 {2,9}, N2 {2,3}, N3 {3,4}, N4 {4,5}, N5 {5,6}, N6 {6,7}, N7 {7,8}, N8 {8,9}. No two notches have neighbouring hexes.
- The ship sets with every two ships at least 4 apart are exactly 21: {1,3,5,7}, {1,3,5,8}, {1,3,5,9}, {1,3,6,8}, {1,3,6,9}, {1,3,7,9}, {1,4,6,8}, {1,4,6,9}, {1,4,7,9}, {1,5,7,9}, {2,4,6,8}, {2,4,6,9}, {2,4,6,10}, {2,4,7,9}, {2,4,7,10}, {2,4,8,10}, {2,5,7,9}, {2,6,8,10}, {3,5,7,9}, {3,6,8,10}, {4,6,8,10} (hole numbers).

**On both boards every two touching space sectors border each other along exactly 2 spaces** (16 touching pairs at 3 players, 19 at 4). This is the test-side reading of "each outer sector only borders the inner sector along two spaces" and of "shifting them one space in the same way".

**The pieces, from the rulebook and the pictures:**

| | 3 players | 4 players | Source |
|---|---|---|---|
| Sectors | `1 2 3 4 5outlined 6outlined 7outlined 9 10` | `1 2 3 4 5 6 7 8 9 10` | LF p.4; LF p.5 |
| Centre | one of 1-4 | two of 1-4, on numbers 0 and 1 | LF p.4; LF p.5 |
| Deep space tiles | `11` … `18` | `11` … `18` | LF p.4-5 ("the 8 Deep Space Sector tiles"); LF p.2 (8 tiles) |
| Interspace set | Twilight, Rebellion, TFMars, Eclipse, 2 Asteroids, 1 Protoplanet, 1 Empty | the four ships, 4 Asteroids, 1 Protoplanet, 1 Empty | LF p.2 (30 tiles in 4 sets: 6 + 6 + 8 + 10); the spec's table; LF art `Sectors/Interspace` |
| `minimumShipDistance` | 4 | 4 | LF p.4-5 "not within 3 spaces" |
| `centreSectorCount` | 1 | 2 | LF p.4; LF p.5 |
| `centreSector` (where the solo Automa measures from; unused at 3 and 4) | 0 | 0 | — |

The faces of tiles 17 and 18, from slice 2's table, read from `LF art Sectors/DeepSpace/17a.webp` … `18b.webp` (P protoplanet, X transdim, A asteroids, - empty; tile hexes 0, 1, 2): `17a X - -`, `17b - A -`, `18a P - -`, `18b - A -`.

**The asteroid minimum at every count**, from the faces table (asteroids per face):

| Face | 11a 1 · 11b 1 · 12a 0 · 12b 1 · 13a 1 · 13b 1 · 14a 1 · 14b 1 · 15a 0 · 15b 1 · 16a 0 · 16b 2 · 17a 0 · 17b 1 · 18a 0 · 18b 1 |
|---|---|

- **3 players:** at least 3 asteroids on the eight tiles, plus 2 interspace asteroids, makes 5. So a board can fall short, and turning 16a to 16b adds 2, which always reaches 6.
- **4 players:** at least 3 + 4 = 7, so the board is never short.

**The rule tests' boards** (`Boards.LostFleet(3)`, `Boards.LostFleet(4)`). Every sector is at rotation 0, and the sectors are in this order. They were checked while writing this plan: no two neighbouring space-sector hexes hold the same standard planet.
- **3 players:**
  - sectors `["1","2","3","4","5outlined","6outlined","7outlined","9","10"]`;
  - deep space `["11a","12b","13a","14b","15a","16b","17a","18b"]`, turns `[0,1,2,0,1,2,0,1]`;
  - interspace (ships on H1, H3, H5, H7) `["Twilight","Asteroids","Rebellion","Protoplanet","TFMars","Asteroids","Eclipse","Empty"]`;
  - 9 asteroids in all.
- **4 players:**
  - sectors `["1","2","3","4","5","6","7","8","9","10"]` (centres 1 and 2);
  - the same eight faces and turns;
  - interspace (ships on H1, H3, H5, H7) `["Twilight","Asteroids","Rebellion","Asteroids","TFMars","Asteroids","Eclipse","Asteroids","Protoplanet","Empty"]`;
  - 11 asteroids in all.

## Global Constraints

- **Enums are appended, never inserted.** This plan adds no enum member and no enum. `enums.ts` keeps its mirror unchanged.
- **Nothing new is written for a base game, nor any new member for any game.**
  - This plan adds no stored member and no view member. `StoredMembers.baseline.txt` is never edited.
  - `DictatedSetup.ExtensionSide` is not stored: the dictated setup never is.
  - The two new `MapShapeData` members live in `MapData.json` only.
- **A base game changes in nothing.**
  - Base 3- and 4-player boards (`Standard3P`, `Standard4P`) are made by the same code path as today. They have no `CentreCandidates`, no holes and no notches, so the new branches never run for them. A test proves it (Task 1).
  - On the website the base shapes' arms of `Map.svelte` are not edited. `git diff c246d21a -- Frontend/Web/src/lib/game-page/game-board/map/` shows only added lines naming `LostFleet3P` and `LostFleet4P`. `node scripts/hex-position-proof.mjs` still prints `57 positions equal`. The robot's base 3- and 4-seat games pass the map check of Task 5 (Task 6).
  - The rule tests of the earlier slices pass unchanged through every task, with **one** assertion changed on purpose, in Task 2: `Variants/DictatedSetupTests.cs:382` expects the new wording of the interspace refusal. It measured the very message this plan generalizes.
  - The test `ALostFleetGameForThreeOrFourSeatsIsRefusedForNow` is replaced in Task 3: it measured the refusal this plan lifts.
  - Any other test that fails is a defect of this plan's code, to be fixed there.
- **The recordings.**
  - **No existing recording changes, and none is recorded again.** A replay loads the game document stored at creation (`ReplayTests.cs:45`), so the map code of creation never runs in a replay. No view member changes. No move handler changes.
  - Task 4 changes the extension's side only for games created with 3 or 4 seats, and no recording has one.
  - **Two new recordings**, of dictated games (Task 6): `opening-3p-lost-fleet` and `opening-4p-lost-fleet`. They are the first recordings with 3 or 4 seats, of any kind.
- **The two sides of the contract.**
  - **Task 3** is a contract task: the create command stops being refused, and the page stops saying it, in the same commit. The map of shapes 9 and 10 is drawn by the same commit.
  - **Task 4** adds `ExtensionSide` to the create command's `setup`. The website sends no `setup` (`interfaces.ts` has none), so its side is the robot (`scripts/walk`, fixtures), changed in Task 5. Task 4 reads both sides as the `api-contract` skill says, and states this in its report.
- **A move or a creation that is not allowed is refused the engine's usual way.** The validator answers a reason (`string`), and `CreateGame` throws as today. The map builder throws `InvalidOperationException` only for a shape whose data allow no ship set: a data defect, never a player's input.
- **The local database and the machine are shared.**
  - Never reset the database, never stop the Supabase stack, never kill a process this session did not start.
  - Ports 5080 and 3000 belong to the owner's other checkout: never touch them.
  - Robot runs use this checkout's apps on ports 5090 and 3010 (the `local-dev` skill, "Recordings and the walk"), with `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.
  - This plan adds no migration.
- **No robot run may hang the work** (owner, 2026-12-03).
  - **How a robot command starts.** Every robot command is started as `<variables> timeout <limit> node <script>`. That covers `scripts/walk/walk.mjs`, `scripts/walk/solo.mjs`, `scripts/web-play.mjs`, `scripts/web-smoke.mjs` and a throwaway Playwright script of this plan. Start the script itself, not `pnpm walk`, `pnpm walk:full` or `pnpm walk:solo`, so that the kill reaches it. Start it as a background task (`run_in_background`) whose output goes to a file under the scratchpad, never as a foreground command.
  - **The limits.** `timeout 15m` for a walk of some steps. This plan runs no whole game. The walks stop themselves at 12 and 40 minutes: `WALK_TIMEOUT_MIN` is never raised.
  - **One walk at a time.**
  - **Retries.** A walk that fails or is stopped is run again at most twice (three runs in all). Make at most one fix in between, and only in a script this plan changes. After that, report its proof as owed with the last 30 lines of its output, and go on to the task's next step.
  - **Waiting for the apps.** Waiting for the API or the website to answer is an until-loop that gives up after 3 minutes.
  - **Tests.** Every `dotnet test` run is started with `timeout 30m` in front.
  - **Cleaning up.** Whatever a task starts, it stops. Leave ports 5090 and 3010 free. A `chrome-headless-shell` process left behind is named in the report, not hunted.
  - **No foreground wait** (learned in slice 6). The agent that runs a walk never waits for it in the foreground: no `sleep`, no `wait`, no `tail -f`, no polling loop in a foreground command. Start each walk with `run_in_background` and wait for its completion notification before reading its output.
  - **Four browsers.** A 4-seat walk opens four Playwright contexts in one browser. If a 4-seat walk passes its own 12-minute limit, lower its `STEPS` (that is the one fix), never the limit.
- **A task's own check is the commands its steps name.**
  - Each task names a narrow command first, for the tests it adds.
  - Tasks 1 to 4 change the engine, so their check ends with the whole Rules, Engine and Server suites, each with `timeout 30m` in front and slice 6's filters:
    - `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`;
    - `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`;
    - `timeout 30m dotnet test ./Backend/Test/Server.Test/`.
  - The website side's check is `cd Frontend/Web && pnpm check && pnpm build`.
  - Nobody runs the `local-ci` skill before the last task.
- **Every commit is made on `feat/lost-fleet-larger-maps-a`.** Its message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below; today it is `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`). Never pass `--no-gpg-sign` or `--no-verify`.
- **Rule tests and the checklist.**
  - In `Backend/Test/Rules.Test/CHECKLIST.md`, part "The Lost Fleet", table `### Map`:
    - LF-MAP-10 and LF-MAP-11 are reworded and become `tested` (Task 1);
    - LF-MAP-16 becomes `tested` (Task 4);
    - five new rows, LF-MAP-18 to LF-MAP-22, are appended after LF-MAP-17 (Task 1).
  - In the table `### Boards`, LF-BOARD-03 becomes `tested` (Task 4).
  - LF-SHIP-01 is reworded to name 3 and 4 players (Task 4).
  - Before adding, `grep -n "LF-MAP-1[89]\|LF-MAP-2[0-9]" Backend/Test/Rules.Test/CHECKLIST.md` must find nothing. If it finds a row, stop and report it.
  - **Expected values** come from the rulebook (`LF p.N`), the pictures (`LF art <path>`) and this plan's coordinate tables, which were built from the rule text and checked against slice 2's board. They never come from `MapData.json` or the engine. A test that compares positions holds its own copy of the plan's table, as `MapLayoutTests` does.
  - Every random property is asserted over many boards, and every "random" claim is asserted to vary: at least two outcomes seen, or the full set of legal outcomes where the plan lists it.
  - Tests go in `Backend/Test/Rules.Test/` with `[Trait("Rule", id)]`; a test that is not a rule carries `[Trait("Kind", "Other")]`.
  - Never call `BoardShape` on a Lost Fleet map.
- **Shell and code style.** Shell commands run from the repository root unless a step says otherwise. C# files use tabs. Comments say why, in plain English.
- **What the robot runs of slices 4e to 8 taught:**
  - A walk empties `.walk/` when it starts: copy its game id and any screenshot to the scratchpad before the next walk.
  - `UPDATE_SNAPSHOTS=1` churns the line endings of every other recording's snapshots. Restore those with `git checkout -- <those files>` only after `git diff --ignore-cr-at-eol --stat` shows they changed only in line endings. Never touch a file of a recording this task made.
  - `pnpm rules:coverage` on Windows compares backslash paths with the rows' forward slashes, so it lists every member as unlisted: compare member lists by hand, as 4e to 8 did.
  - **Zero is a value** (7d's Gate 2, minor 4). `ExtensionSide.VictoryPoints`, `LantidsInstituteSide.SoloAndTwoPlayers`, `Spaceship.Twilight` and hole parity 0 are all 0. Test with `in`, `!== undefined` or `===`, never by truthiness.
  - **Every new robot wait is bounded** (`until(..., 10000)`), and every robot check fails without its feature (7d's Gate 2, minors 7 and 8).
  - **Two known bugs lie outside this slice** (slice 5's whole-game runs). Neither is reached by an opening.

## The rules of this part (LF p.2, p.4, p.5, p.6, p.8)

- **LF p.2:** "8 Deep Space Sector tiles (double-sided)"; "30 Interspace tiles in 4 sets, for 1-4 players (single-hex Spaceship tiles, Planet tiles; and blank tiles)". So 6 (solo) + 6 (2 players) + 8 (3 players) + 10 (4 players) = 30.
- **LF p.3:** "Sort the Interspace tiles into sets, based on the player count."
- **LF p.4, setup for 3 players:**
  - "Take the Space Sector tiles 01-10, apart from 08 … Flip Sectors 05, 06, and 07 so that the sides with the black numbers outlined in white are face up. Randomly choose one of the Sectors 01-04 and place it in the center of the table. Arrange 6 random other around them … slide them all one space to the left or the right, so that each outer sector only borders the inner sector along two spaces. This will create 6 holes around the inner sector … Then place the two remaining sectors, shifting them one space in the same way (see image)."
  - "Take the 8 Interspace tiles for your player count and place them in the holes at random. Make sure that no two spaceship tiles are next to each other, i.e. a spaceship tile should not be within 3 spaces of another spaceship tile."
  - "Take the 8 Deep Space Sector tiles and place them with a random side up in the gaps along the outside edge of the gameboard. Place 2 Deep Space Sector tiles next to each other in the larger gap by the sector you placed last (see image)."
- **LF p.5, setup for 4 players:**
  - "Take all 10 Space Sector tiles, using the side with the white numbers for Sectors 05, 06 and 07. Randomly choose two of the Sectors 01-04 and place them next to each other in the center of the table. Arrange the other 8 Space Sectors around them at random … slide them all one space … so that each outer sector only borders an inner sector along two spaces. This will create 10 holes around the inner sectors."
  - "Take the 10 Interspace tiles … place them in the 10 holes at random. Make sure that no two spaceship tiles are next to each other, i.e. a spaceship tile should not be within 3 spaces of another spaceship tile."
  - "Take the 8 Deep Space Sector tiles and place them with a random side up in the gaps along the outside edge."
- **LF p.4, 2 players** (already built): "each spaceship is 5 spaces away from each of the other spaceships". "Special note: If you are using the Final Scoring tile 'Most asteroids colonized,' then you must have at least 6 asteroids in play. If this is not the case, flip Deep Space Sector tile 16." The spec's author's call applies it at every count.
- **LF p.3:** "the final player in player order may freely rotate the Space Sector tiles (but not the Deep Space sectors)".
- **LF p.5, the scoring board extension:** "For 2 players, always use the side showing 25 victory points. For 3 or 4 players, use the side showing 3 Exploration Shuttles. In later games, you can decide at random which side to use." The owner ruled (2026-12-02): with 3 or 4 players, a random side in every game.
- **LF p.6, 3-4 players:** "Place all 4 spaceships near the gameboard." The three new standard tech tiles go "onto the corresponding 2 or 3 spots on the spaceships": 3 spots with the Rebellion. "Take as many Artifact tokens at random as there are players." "Take 4 of the new Federation tokens and distribute them on the 4 spaceships at random."
- **LF p.8:** a player has 3 Exploration Shuttles, 2 in a 2-player game. The adjusted Lantids planetary institute tile is "for 1-3 players"; with 3 players its 3-player side.
- **LF p.10:** a blank interspace tile is empty space ("Empty interspace and deep-space hexes are space like any other", spec).

## Author's calls (the rulebook is silent, or its pictures leave a choice). For the owner to confirm:

1. **The split into 9a and 9b, with the robot's seats for an opening in 9a.** Whole games and the end-of-epic ledger are 9b. Reasons in the header.
2. **The 3-player board puts the two extra sectors on the two edge places that share the ring sector C + v1** (X = C + v0 + v1, Y = C + v1 + v2), so that the larger gap lies between them.
   - This is the only placement of two extra sectors that gives the text's 8 holes and 8 notches with **one pair of notches side by side** whose gap borders both extras. Placing Y beyond X (on C + 2·v1) also gives 8 and 8, but its larger gap borders Y and two ring sectors.
   - The text says "by the sector you placed last". Both readings fit it; the chosen one matches the other implementation's layout (`boardgamers/gaia-project`, `engine/src/lost-fleet-map.ts`, used as a cross-check only, no code copied).
   - The extras are on the right of the board, so the board is about as wide as it is tall (rows 0-29, columns 0-18) and fits the landscape game page.
   - **Confirmed by the picture of LF p.4** (Gate 2, the PDF rendered, `lfpdf/three.png`): the side-by-side pair borders sectors {2, 7, 8}.
3. **The 4-player centres lie along v1** (B = A + v1, the most horizontal of the six directions, about 19° off level), for the landscape page. **Confirmed by the picture of LF p.5** (Gate 2, `lfpdf/four.png`).
4. **Both new boards use the 2-player board's slide direction (its chirality).** Slice 2 chose it from the picture of LF p.4, and LF p.4-5 ask for the same slide at every count. The mirror image would be as legal by the text.
5. **"Not within 3 spaces" is a distance of at least 4**, `MapService.Distance`. On these boards no two holes are exactly 4 apart, so it equals "never in two holes 3 apart", the text's "no two spaceship tiles are next to each other".
6. **One ship-placing rule for every Lost Fleet shape:** draw uniformly one legal set of holes, with `minimumShipDistance` 5 for 1 and 2 players (LF p.4) and 4 for 3 and 4 (LF p.4-5).
   - On the 6-hole ring the legal sets are exactly the two alternations, so the 2-player outcomes are unchanged, and LF-MAP-04's test still holds.
   - The dictated-map refusal's wording becomes one sentence for every shape: `"…, with every two ships at least <n> spaces apart."`
7. **The legal sets are listed, then one is drawn.** A uniform draw over the legal sets gives the same outcomes as a uniform placement redrawn until legal. Listing is chosen because it is bounded by construction (at most C(10,4) = 210 sets are listed) and needs no retry cap. A shape whose data allow no set throws at creation, a data defect a test would catch.
8. **The 3-player board's sectors are numbered as placed:** 0 the centre, 1-6 the ring clockwise from the top, 7 and 8 the extras, 8 placed last. The 4-player centres are numbers 0 and 1. A log line names a space sector by `SectorNumber + 1` as today (`Hex.TileWords`).
9. **`centreSector` stays one number**, where the solo Automa measures from (0 on the new shapes, read by nobody). `centreSectorCount` says how many candidates lie in the centre, on positions 0 and 1. The 4-player centres are adjacent by the positions themselves, so nothing else checks it.
10. **The asteroid minimum at 3 and 4 players** follows the spec's call (tile 16 at every count). At 3 players turning 16 always reaches 6; at 4 players a board always holds at least 7.
11. **The extension's side** is drawn at random for 3 or 4 seats and is always the 25 VP side for 2 seats and solo (`_nPlayers >= 3 && !solo`). A dictated setup may name it (`extensionSide`), and the Shuttles side is refused for 2 seats and solo (LF p.5, LF-BOARD-02).
12. **The robot's checks at 3 and 4 seats:**
    - The live checks (`LIVE=1` and `12-live.mjs`) stay two-seat only: they test the live updates of a page, not the seat count, and run in every two-seat walk.
    - After a move, every other seat's page is checked to show it without a reload: its page did not navigate (`navs` unchanged), and within 20 s its status changed or its game requests grew. 06-round's step loop makes the check (Task 5).
    - `13-refused.mjs` is skipped with 3 or 4 seats, as the live checks are. It tests the page after a refused move in a two-player game of its own, not the seat count. It also needs `npx supabase status`, which answers "Local Supabase is not running" on this machine (the 7d plan, about line 289), so in a two-seat walk its stop is environment-class.
13. **The website's proof of the new boards is the robot's map check** (Task 5) on 3- and 4-seat games, Lost Fleet and base, plus `pnpm check && pnpm build`. Base pixels are proven by the untouched base arms, the hex-position proof and the map check on base 3- and 4-seat games. No pixel-by-pixel screenshot comparison is made: base boards are random and cannot be dictated.
14. **The 3- and 4-player interspace sets** are the spec's table. The pictures of LF p.4-5 confirm them (Gate 2). It agrees with LF p.2's count of 30 tiles and with the other implementation's ledger, which its owner confirmed from the tiles. The pictures under `Sectors/Interspace` show no player count.

## Open questions for the owner (a fallback is in the plan)

1. ~~The 3-player board's two extra sectors~~ **Closed at Gate 2:** the picture of LF p.4, rendered from `C:/Users/andre/Downloads/GaiaProject_LostFleet_Rulebook.pdf`, matches call 2.
2. **The boards' slide direction (call 4)**, still unverified. Compare game AM's and game AN's screenshots (Task 6) with the pictures of LF p.4-5 (`lfpdf/`) and look at the slide. Fallback: the plan's, the 2-player board's. A mirrored picture would change the `sectorPositions`, `holes` and `notches` of shapes 9 and 10 and the tests' copy of the tables, not the code. The 4-player centres' direction (call 3) is closed: LF p.5 matches.
3. ~~The interspace sets for 3 and 4 players~~ **Closed at Gate 2:** LF p.4-5 and the rendered pictures match the spec's table (call 14).
4. **The hexes are about 10% smaller at 3 and 4 players than at 2** (the board is 30 rows tall against 27). Acceptable, or should the 3/4-player page give the map more height? Fallback: as drawn.
5. ~~Is a uniform draw over legal ship sets right?~~ **Mostly moot at Gate 2:** a uniform draw over the legal sets equals a uniform placement redrawn until legal (call 7). It stays listed only in case the owner wants the table's own way of laying tiles one by one. Fallback: uniform.
6. **For 9b:** whole 4-seat games will not fit the walk's 40-minute limit with four browsers. May 9b set per-seat defaults in the script (for instance 40 minutes for 2 seats, 60 for 3, 80 for 4, each under an outer `timeout` 10 minutes longer)? The rule that `WALK_TIMEOUT_MIN` is never raised by hand would stay. Fallback: 9b asks before its first whole 4-seat game.

## Review Focus

1. **The geometry is the rule's, not the engine's.** The tests assert structure:
   - two touching space sectors border each other along 2 spaces;
   - each hole lies between 3 sectors;
   - the counts, 203 and 224 hexes, 8 and 10 holes, 8 notches;
   - one adjacent notch pair at 3 players, bordered by sectors 2, 7 and 8, and none at 2 or 4;
   - the 4-player centres are two of 01-04 and touch.

   They also assert the plan's positions, so that a silent change of `MapData.json` fails. The reviewer can redo the tables from "The boards, in the app's coordinates" (Task 1).
2. **The ship rule.**
   - Every board drawn keeps every two ships at least 4 apart at 3 and 4 players, and 5 apart at 2.
   - Over many boards the draw reaches every legal set the plan lists: all 5 at 3 players, all 21 at 4.
   - The 2-player outcomes stay the two alternations.
   - The dictated validator refuses a set that breaks the rule (Tasks 1 and 2).
3. **A base game and every stored game unchanged.** Base 3P/4P boards are made as before (Task 1's guard). The base arms of `Map.svelte` are untouched, and the hex-position proof passes (Task 3). No recording changes (Global Constraints).
4. **The seat refusal is lifted on both sides in one commit.** The new-game page no longer blocks 3 or 4 seats, and the server creates those games on the right shape (Task 3).
5. **The pieces at 3 and 4 players.**
   - All four ships, the three tech tile kinds, four tokens, 3 or 4 artifacts, 3 shuttles a player.
   - The extension's side random at 3 and 4 (both seen), always VP at 2 and solo, dictated when named.
   - The Lantids' 3-player tile at 3, none at 4.
   - The blank interspace tile is space (Task 4).
6. **The robot cannot pass without the feature.**
   - The map check counts the hexes the API sends and finds no two hex centres closer than half a hex width. It fails on an unhandled shape (`Map.svelte` throws) or an overlap.
   - The seats check requires 3 or 4 players in the game read back.
   - The extension check requires the dictated side 1 in game AN (Tasks 5 and 6).

---

### Task 1: The 3- and 4-player boards in the engine

**Commit rule:** commit on `feat/lost-fleet-larger-maps-a` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/Board/Map/MapData.json`, `Backend/Libraries/Engine/Logic/Board/Map/MapService.cs`, `Backend/Libraries/Engine/Logic/Board/Map/LostFleetMapBuilder.cs`, `Backend/Libraries/Engine/Logic/Board/BoardRandomizer.cs`.
- Create: `Backend/Test/Rules.Test/LostFleet/LargerMapLayoutTests.cs`, `Backend/Test/Rules.Test/Scenario/RandomBoards.cs`.
- Modify: `Backend/Test/Rules.Test/LostFleet/DeepSpaceFacesTests.cs`, `Backend/Test/Rules.Test/LostFleet/AsteroidMinimumTests.cs`, the test of LF-MAP-13 (find it with `grep -rn "LF-MAP-13" Backend/Test/Rules.Test`), and `Backend/Test/Rules.Test/CHECKLIST.md`.

**Interfaces — produces:**

```csharp
// MapService.MapShapeData
/// <summary>How many of the CentreCandidates lie in the centre, on the positions 0 and 1 (2 with 4 players, LF p.5).</summary>
public int CentreSectorCount { get; set; } = 1;
/// <summary>The smallest distance between two spaceship tiles: 5 with 1 or 2 players (LF p.4), 4 with 3 or 4 ("not within 3 spaces", LF p.4-5).</summary>
public int MinimumShipDistance { get; set; }

// LostFleetMapBuilder
/// <summary>Every set of hole indexes (from 0, ascending) that can hold the shape's ships: as many holes as ships, every two
/// at least MinimumShipDistance apart.</summary>
internal static IReadOnlyList<int[]> ShipHoleSets(MapService.MapShapeData shape)
/// <summary>True when these hole indexes keep every two ships at least the shape's distance apart.</summary>
internal static bool ShipsAreSpaced(MapService.MapShapeData shape, IReadOnlyCollection<int> shipHoles)
```

**`MapData.json`:**
- Shapes 7 and 8 get `"minimumShipDistance": 5`.
- New shape 9 (`LostFleet3P`):
  - `usedSectors` `["1","2","3","4","5outlined","6outlined","7outlined","9","10"]`;
  - `sectorPositions` from the 3-player table, in number order;
  - `centreSector: 0`, `centreSectorCount: 1`, `centreCandidates: ["1","2","3","4"]`;
  - `holes` H1..H8 and `notches` N1..N8 from the table, each notch's hexes in the table's order;
  - `deepSpaceTiles` `["11","12","13","14","15","16","17","18"]`;
  - `interspace: { "ships": ["Twilight","Rebellion","TFMars","Eclipse"], "asteroids": 2, "protoplanets": 1, "empty": 1 }`;
  - `minimumShipDistance: 4`.
- New shape 10 (`LostFleet4P`):
  - `usedSectors` `["1","2","3","4","5","6","7","8","9","10"]`;
  - the 4-player table's positions;
  - `centreSector: 0`, `centreSectorCount: 2`, the same candidates;
  - holes H1..H10, notches N1..N8;
  - the same eight tiles;
  - `interspace` with the four ships, `"asteroids": 4, "protoplanets": 1, "empty": 1`;
  - `minimumShipDistance: 4`.

**Code:**
- `PutACandidateInTheCentre`:
  - takes the first `CentreSectorCount` candidates of the shuffled list (the list is shuffled already, so they are a random choice in a random order);
  - removes them, and inserts them at positions 0 to count − 1;
  - is used again after a `goto CREATION`.
- `LostFleetMapBuilder.DrawInterspace`:
  - picks one of `ShipHoleSets(shape)` with `ThreadSafeRandom`;
  - puts the shuffled ships on it in ascending hole order, and the shuffled other tiles on the other holes in order;
  - throws `InvalidOperationException($"The map shape {shape.ShapeId} has no holes that keep its ships {shape.MinimumShipDistance} spaces apart.")` when the list is empty.
- The distance of two `ElementPosition`s is `MapService.Distance`'s formula. Add `public static int Distance(int rowA, int columnA, int rowB, int columnB)` to `MapService`, and make `Distance(Hex, Hex)` call it.
- The parity code goes. `EnsureTheSetFillsTheHoles` stays. Its comment "The number of ships is not checked: the 3- and 4-player sets place ships differently" becomes true of the new rule.
- `BoardRandomizer.MapShapeOfTheGame`: solo → `LostFleet1P`; 2 → `LostFleet2P`; 3 → `LostFleet3P`; 4 → `LostFleet4P`; any other count throws `InvalidOperationException` as today. `GameManager` still refuses 3 and 4 seats until Task 3, so the tests of this task build boards with `new BoardRandomizer(ids, options).Randomize()` and with `new MapService(n, shape)`.

- [ ] **Step 0:** `.rulebook/lost-fleet.txt` exists, or make it with `pdftotext` (header). `grep -n "LF-MAP-1[89]\|LF-MAP-2[0-9]" Backend/Test/Rules.Test/CHECKLIST.md` finds nothing.
- [ ] **Step 1: The checklist rows.** Reword LF-MAP-10 and LF-MAP-11, still `not-implemented` until Step 5, and append the new ones after LF-MAP-17:

```markdown
| LF-MAP-10 | With 3 players the board uses sectors 01 to 10 without 08, with 05, 06 and 07 on their outlined side and one of the sectors 01 to 04, drawn at random, in the centre; eight interspace tiles; and the eight deep space sector tiles 11 to 18, each with a random side up | LF p.2; LF p.4 | tested |
| LF-MAP-11 | With 4 players the board uses all ten sectors, with 05, 06 and 07 on their solid side and two of the sectors 01 to 04, drawn at random, next to each other in the centre; ten interspace tiles; and the eight deep space sector tiles 11 to 18, each with a random side up | LF p.2; LF p.5 | tested |
| LF-MAP-18 | With 3 and 4 players every sector is slid one space along its neighbours, so that two touching sectors border each other along two spaces, and each hole of one space lies between three sectors: 8 holes with 3 players, 10 with 4, every one of them beside a centre sector with 4 | LF p.4; LF p.5 | tested |
| LF-MAP-19 | With 3 players the interspace tiles are the four spaceships, two asteroid tiles, one protoplanet tile and one blank tile | LF p.2; LF p.4; LF art Sectors/Interspace | tested |
| LF-MAP-20 | With 4 players the interspace tiles are the four spaceships, four asteroid tiles, one protoplanet tile and one blank tile | LF p.2; LF p.5; LF art Sectors/Interspace | tested |
| LF-MAP-21 | With 3 and 4 players no spaceship tile lies within 3 spaces of another; the interspace tiles are otherwise placed at random | LF p.4; LF p.5 | tested |
| LF-MAP-22 | With 3 players two deep space sector tiles lie next to each other in the larger gap, by the sector placed last | LF p.4 | tested |
```

- [ ] **Step 2: Write the failing tests.**
  - Helpers in `LargerMapLayoutTests`:
    - **a shared helper**, `Backend/Test/Rules.Test/Scenario/RandomBoards.cs`: `internal static class RandomBoards` with `internal static Map LostFleet(int seats)`. It builds a board with `new BoardRandomizer(Ids(seats), new GameOptions { GameName = "Lost Fleet", Expansion = Expansion.LostFleet }).Randomize()` and returns `.Board.Map`. `LargerMapLayoutTests` and `DeepSpaceFacesTests` both call it; written `Board(seats)` below;
    - `Neighbours`, `Distance` and `SectorOffsets` are copied from `MapLayoutTests` (the tests' own rule of the grid);
    - the plan's two tables are copied as constants.
  - Expected values come from the tables and the rulebook, never from `MapData.json`.

```csharp
[Fact][Trait("Rule", "LF-MAP-10")] public void ThreePlayersUseNineSectorsWithoutEightAndOneOfTheFirstFourInTheCentre()
// 40 boards: shape LostFleet3P; the space-sector ids are exactly 1,2,3,4,5outlined,6outlined,7outlined,9,10; the sector
// numbered 0 is one of 1..4, and over the boards at least two different ones; 8 interspace hexes; the deep space sector
// ids are the tiles 11..18 each once, each ending in a or b; 203 hexes: 171 space-sector, 8 interspace, 24 deep space;
// the positions are exactly the plan's 3-player table (sectors by number, holes, notches)

[Fact][Trait("Rule", "LF-MAP-11")] public void FourPlayersUseAllTenSectorsWithTwoOfTheFirstFourSideBySideInTheCentre()
// 40 boards: shape LostFleet4P; ids exactly 1..10 (the solid 5, 6 and 7: no "outlined" id); the sectors numbered 0 and 1
// are two different ones of 1..4, and some hex of one is a neighbour of a hex of the other; over the boards at least three
// different pairs; 10 interspace, deep space 11..18 each once; 224 hexes: 190, 10, 24; positions as the 4-player table

[Fact][Trait("Rule", "LF-MAP-10")] public void TheEightDeepSpaceTilesShowEitherSideInAnyTurn()
// 60 boards of 3 players and 60 of 4: over them tile 17 and tile 18 each show both sides and all three turns
// (SectorRotation 0, 1, 2), and lie in at least two different notches

[Theory][Trait("Rule", "LF-MAP-18")][InlineData(3)][InlineData(4)]
public void TouchingSectorsBorderEachOtherAlongTwoSpacesAndEachHoleLiesBetweenThree(int seats)
// 20 boards: for every two space sectors that touch, exactly 2 hexes of each have a neighbour in the other; the number of
// touching pairs is 16 (3 players) or 19 (4); every interspace hex has its 6 neighbours on the map, all in space sectors,
// in exactly 3 different sectors; with 4 players each hole touches the sector numbered 0 or 1; with 3 players exactly 6
// holes touch the sector numbered 0

[Fact][Trait("Rule", "LF-MAP-19")] public void TheThreePlayerInterspaceTilesAreTheFourShipsTwoAsteroidsAProtoplanetAndABlank()
// 20 boards: ships exactly {Twilight, Rebellion, TFMars, Eclipse}; 2 interspace hexes with Asteroids, 1 with Protoplanet,
// 1 with neither a planet nor a ship; over the boards the blank lies on at least two different holes

[Fact][Trait("Rule", "LF-MAP-20")] public void TheFourPlayerInterspaceTilesAreTheFourShipsFourAsteroidsAProtoplanetAndABlank()
// the same with 4 asteroids

[Theory][Trait("Rule", "LF-MAP-21")][InlineData(3, 5)][InlineData(4, 21)]
public void NoSpaceshipTileLiesWithinThreeSpacesOfAnother(int seats, int legalSets)
// 600 boards: every two ship hexes are at Distance >= 4; the set of holes (H numbers, by the plan's table of positions)
// holding ships is one of the plan's legal sets, and over the 600 boards every one of the plan's legalSets sets is seen
// (5 at 3 players, 21 at 4: the chance that a uniform draw misses one is at most 21·(20/21)^600, about 4e-12); each ship lies on at least three
// different holes

[Fact][Trait("Rule", "LF-MAP-04")] public void TheTwoPlayerShipsStillAlternate()
// 200 boards of 2 players: the ships lie on H1, H3, H5 or on H2, H4, H6 (slice 2's table), both seen

[Theory][Trait("Rule", "LF-MAP-22")][InlineData(2, false)][InlineData(3, true)][InlineData(4, false)]
public void TwoDeepSpaceTilesLieSideBySideOnlyInTheThreePlayerLargerGap(int seats, bool hasPair)
// 10 boards: the pairs of deep space tiles with a hex of one a neighbour of a hex of the other: none at 2 and 4 players;
// at 3 exactly one, whose 6 hexes touch exactly the space sectors numbered 2, 7 and 8 (8: the sector placed last)

[Theory][Trait("Rule", "LF-MAP-07")][InlineData(MapShape.LostFleet3P, 3)][InlineData(MapShape.LostFleet4P, 4)]
public void NoTwoNeighbouringSpaceSectorHexesHoldTheSameStandardPlanetOnTheLargerBoards(MapShape shape, int players)
// 500 maps (new MapService(players, shape).Map), as slice 2's 2-player test; no creation throws

[Theory][Trait("Kind", "Other")][InlineData(3, MapShape.Standard3P, 152)][InlineData(4, MapShape.Standard4P, 190)]
public void ABaseBoardOfThreeOrFourSeatsIsMadeAsBefore(int seats, MapShape shape, int hexes)
// BoardRandomizer with Expansion.None: that shape, that many hexes, every hex TileKind.SpaceSector, no ship, no "I" or
// deep space sector id; the sectors' positions equal those of shapes 3 and 4 in MapData.json as committed at the start
// commit (copied into the test: the base data is the reference here, since this test guards that it did not move)
```

  - `DeepSpaceFacesTests`: a new theory `ADeepSpaceFaceOfTheLargerBoardsShowsItsPlanets`, `[Trait("Rule", "LF-MAP-06")]`, with rows `("17a","X","-","-")`, `("17b","-","A","-")`, `("18a","P","-","-")`, `("18b","-","A","-")`. It draws 3-player boards with `RandomBoards.LostFleet(3)` until the face lies on the board (at most 400, then fail), and reads its hexes as the existing theory does (tile hex i on `Index (i + SectorRotation) % 3`).
  - `AsteroidMinimumTests`, `[Trait("Rule", "LF-MAP-12")]`:
    - `OnEveryThreePlayerBoardTurningTile16ReachesSix`: from the test's own faces table, extended with `17a 0, 17b 1, 18a 0, 18b 1`, every one of the 2^8 side combinations of tiles 11-18 plus 2 interspace asteroids, with 16 on its b side when short, holds at least 6;
    - `EveryFourPlayerBoardHoldsSixWithoutATurn`: every combination plus 4 interspace asteroids holds at least 7;
    - `AThreePlayerBoardWithTheAsteroidTileHoldsSix`: 100 boards from `BoardRandomizer` with `DictatedSetup { FinalScoringTiles = [Asteroids, Satellites] }` and no map each hold at least 6 asteroids; over them both sides of 16 occur, and every board with 16a holds at least 6 without it.
  - The LF-MAP-13 test: on a 3-player and a 4-player map, `MapService.RotateSector` turns a space sector (its hexes keep their positions' set), and throws `InvalidOperationException` for `"17a"`-style deep space ids and for `"I1"`.

- [ ] **Step 3: Run to see them fail.** `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~LargerMapLayoutTests"` fails: `MapShapes.First` finds no shape 9 (InvalidOperationException), or `MapShapeOfTheGame` throws "no board for 3 seats yet". The report lists which Facts failed and which (the base guard, the 2-player alternation) passed before the change, as expected.
- [ ] **Step 4: Implement** as above.
- [ ] **Step 5: Run**
  - `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~LargerMapLayoutTests|FullyQualifiedName~MapLayoutTests|FullyQualifiedName~DeepSpaceFacesTests|FullyQualifiedName~AsteroidMinimumTests"`;
  - then the three full suites.

  Expected: PASS; LF-MAP-10 and LF-MAP-11 now `tested`; no recording or snapshot changed (`git status --short Backend/Test/Server.Test` is empty).
- [ ] **Step 6: Commit**

```bash
git add Backend
git commit -m "feat: the Lost Fleet boards for 3 and 4 players in the engine" -m "Ships are placed on a legal set of holes for every shape; base boards are made as before." -m "<co-author line>"
```

---

### Task 2: Dictated maps and the rule tests' boards for 3 and 4 players

**Commit rule:** commit on `feat/lost-fleet-larger-maps-a` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Files:**
- Modify: `Backend/Libraries/Engine/Commands/DictatedSetupValidator.cs`, `Backend/Libraries/Engine/Logic/Board/BoardRandomizer.cs` (`DrawFinalScoringTiles` reads the shape of the seats).
- Modify: `Backend/Test/Rules.Test/Scenario/Boards.cs`, `Backend/Test/Rules.Test/Guard/ScenarioSelfTests.cs`, `Backend/Test/Rules.Test/Variants/DictatedSetupTests.cs`.

**Interfaces — produces:**
- `DictatedSetupValidator`:
  - `private static MapShape LostFleetShape(GameOptions options, int seats)`: solo → `LostFleet1P`; else `seats` 2, 3, 4 → `LostFleet2P`, `3P`, `4P`. Here `seats` is `1 + PlayerIds.Length`, as `Validate` computes it; the Automa is not a seat here, and the solo case is caught first. Every caller passes `seats`: `ValidateMap`, `ValidateAsteroidMinimum`, `ValidateShips`, `ValidateArtifacts`.
  - `ValidateSectors`: the named list equals `usedSectors` as a multiset, **and** its first `CentreSectorCount` entries are different members of `CentreCandidates`. The reason: `"The dictated sectors must be {used}, with {one of | two of} {candidates} in the centre."`.
  - `ValidateInterspace`: the multiset as today, and `LostFleetMapBuilder.ShipsAreSpaced(shape, shipHoles)`. The reason: `"The dictated interspace tiles must be {expected}, with every two ships at least {shape.MinimumShipDistance} spaces apart."`.
- `BoardRandomizer.DrawFinalScoringTiles` asks `MapService.AsteroidsOf(MapShapeOfTheGame(), map)`, which already follows the seats after Task 1. Check that, and leave it if so.
- `Boards`:
  - `LostFleet(int players)` for 1 to 4: the 3- and 4-player maps of "The rule tests' boards" above, with the summary's comment updated. It throws `ArgumentException` for other counts.
  - `LostFleetShips(int players)` for 1 to 4. At 3 and 4 the four ships:
    - Twilight `{ FederationToken = ShipTechnologyTile }`;
    - Rebellion `{ TechTile = Immediate1Ore3Knowledge, FederationToken = ShipPowerTokens }`;
    - TFMars `{ ImmediateMineWith2Steps, ShipMineWith3Steps }`;
    - Eclipse `{ PassiveRange1, ShipMineAnyRange }`.

    These are the pieces of the existing 1- and 2-player helpers, merged.
  - `public static ArtifactType[] LostFleetArtifactsFor(int players)`: `LostFleetArtifacts`, followed by the other members of `ArtifactType` in enum order, up to `players` entries, all different. With 2 it equals `LostFleetArtifacts`.
  - `public static RoundBoosterType[] LostFleetBoostersFor(int players)`: `LostFleetBoosters` plus base boosters not already in it, in enum order, to `players + 3` entries.

- [ ] **Step 1: Write the failing tests.**

```csharp
// ScenarioSelfTests.cs ([Trait("Kind", "Other")])
[Theory][InlineData(3)][InlineData(4)] public void TheLostFleetBoardsOfTheRuleTestsAreLegalForThreeAndFourSeats(int players)
// a CreateGameCommand with players - 1 invited ids, Expansion.LostFleet, FactionSelectionMode Random, and a setup of
// Boards.LostFleet(players), LostFleetShips(players), LostFleetArtifactsFor(players), LostFleetBoostersFor(players):
// DictatedSetupValidator.Validate returns null; the map has 9 or 10 sectors, 8 deep space faces, 8 or 10 interspace tiles;
// the ships on its holes are 4 or more apart (by the plan's tables)

// DictatedSetupTests.cs (Variants, [Trait("Kind", "Other")]): each refused with the reason's words named
[Theory] ... public void AThreeOrFourPlayerDictatedMapIsRefusedWhenItBreaksTheLayout(...)
// 3 players: sector "8" in place of "10" -> "The dictated sectors must be"; "5" in place of "5outlined" -> same;
//   six deep space faces -> "names exactly 8 deep space tiles"; ships on H1 and H2 (swap tiles 1 and 2) -> "at least 4 spaces apart";
//   two "Empty" and one "Protoplanet" fewer -> "The dictated interspace tiles must be"
// 4 players: centres "1" and "5" (swap "2" and "5") -> "two of 1, 2, 3, 4 in the centre"; "5outlined" -> sectors reason;
//   ten interspace tiles with a ship on H1 and H10 (3 apart) -> "at least 4 spaces apart"
// 2 players (unchanged board): the existing "ships on neighbouring holes" row now expects "at least 5 spaces apart"
```

  - The 3- and 4-player cases build their command as the self test does, and call `DictatedSetupValidator.Validate` directly: `GameManager` still refuses 3 and 4 seats until Task 3.

- [ ] **Step 2: Run to see them fail.** `timeout 30m dotnet build ./Backend/Test/Rules.Test/` **fails to compile**: `Boards.LostFleetArtifactsFor` and `Boards.LostFleetBoostersFor` do not exist yet. That compile failure is this task's red. Once Step 3 has added the two helpers, and before the validator changes, the narrow command `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~ScenarioSelfTests|FullyQualifiedName~DictatedSetupTests"` shows the behavioural red: `Boards.LostFleet(3)` throws `ArgumentException`, and the 2-player wording row fails on the old text. Report both.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** the narrow command, then the three full suites. Expected: PASS. The one changed assertion (`DictatedSetupTests.cs:382`) is named in the report as the Global Constraints say.
- [ ] **Step 5: Commit**

```bash
git add Backend
git commit -m "feat: dictated Lost Fleet maps for 3 and 4 players, and the rule tests' boards for them" -m "<co-author line>"
```

---

### Task 3: Lift the refusal of 3 and 4 seats; the website draws the new boards

Follow the `api-contract` skill: both sides of the contract in this task's commit. The create command is no longer refused for 3 or 4 seats in a Lost Fleet game; the new-game page stops blocking and stops saying so; the game page draws `MapShape` 9 and 10, which the server now sends.

**Commit rule:** commit on `feat/lost-fleet-larger-maps-a` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/GameManager.cs` (the refusal block and its comment go).
- Modify: `Frontend/Web/src/routes/new-game/+page.svelte`: `tooManyForLostFleet`, its use in `canStart`, and its note go.
- Modify: `Frontend/Web/src/lib/game-page/game-board/map/Map.svelte`:
  - `isDrawnFromCoordinates` also returns true for `MapShape.LostFleet3P` and `MapShape.LostFleet4P`;
  - `getSectorXOffset` and `getSectorYOffset` list them beside `LostFleet1P` and `LostFleet2P` (return 0).

  No other line of the file changes.
- Modify: `Backend/Test/Rules.Test/Scenario/RuleGame.cs`: `StartLostFleet(Action<DictatedSetup>, params Race[])` takes 2 to 4 races. It sends `PlayerIds = SeatId(2..n)` and the setup of `Boards.LostFleet(n)`, `LostFleetShips(n)`, `LostFleetArtifactsFor(n)` and `LostFleetBoostersFor(n)`, with the other members as today. Its summary says so.
- Modify: `Backend/Test/Rules.Test/LostFleet/MapLayoutTests.cs`: replace `ALostFleetGameForThreeOrFourSeatsIsRefusedForNow`.
- Modify: one Server test file that creates games through the server (find the model with `grep -rln "CreateGame" Backend/Test/Server.Test/*.cs`; `DictatedSetupTests.cs` or `GamesTests.cs`).

- [ ] **Step 1: Write the failing tests.**

```csharp
// MapLayoutTests.cs ([Trait("Kind", "Other")])
[Theory][InlineData(3, MapShape.LostFleet3P, 203)][InlineData(4, MapShape.LostFleet4P, 224)]
public void ALostFleetGameIsCreatedForThreeAndFourSeats(int players, MapShape shape, int hexes)
// RuleGame.Create(players, new GameOptions { GameName = "Lost Fleet", Expansion = Expansion.LostFleet }) (RuleGame.cs:230)
// does not throw; its map has that shape and that many hexes

[Fact] public void TheRuleTestsStartALostFleetGameOfThreeAndOfFourPlayers()
// RuleGame.StartLostFleet(Xenos, Terrans, Bescods) and (Xenos, Terrans, Bescods, HadschHallas): the players' races in that
// order; the map's sector ids, deep space faces and interspace tiles are those of Boards.LostFleet(3) and (4)

// Server.Test ([Trait] as the file's tests carry): a Lost Fleet create command of 4 seats through the server (the
// file's way of signing in and posting) answers 200; the game view's map has "shape": 10, 10 + 8 + 10 sectors, of which 8
// carry "tileKind": 1 and 10 "tileKind": 2; a 3-seat one has "shape": 9
```

- [ ] **Step 2: Run to see them fail:** `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~MapLayoutTests"` fails ("playable solo or with 2 players"); the Server test fails the same way.
- [ ] **Step 3: Implement.** Read the two sides next to each other (`api-contract`): `games.remote.ts` already accepts up to the page's limit of players with any expansion; `interfaces.ts` and `enums.ts` need no change (`MapShape` 9 and 10 exist). Say so in the report.
- [ ] **Step 4: Run**
  - the narrow commands;
  - the three full suites;
  - `cd Frontend/Web && pnpm check && pnpm build`;
  - `node scripts/hex-position-proof.mjs`, which prints `hex-position-proof: 57 positions equal`;
  - `git diff c246d21a -- Frontend/Web/src/lib/game-page/game-board/map/`: only added lines that name `LostFleet3P` or `LostFleet4P`. Paste it in the report.

  This task runs no browser: the robot's map check on these boards is Task 6's. Until then the website's proof is `pnpm check && pnpm build` and the diff.
- [ ] **Step 5: Commit**

```bash
git add Backend Frontend/Web/src
git commit -m "feat: a Lost Fleet game for 3 or 4 seats is created, and the website draws its board" -m "The server no longer refuses them and the new-game page no longer says so." -m "<co-author line>"
```

---

### Task 4: The pieces at 3 and 4 players: the extension's side drawn, the ships, shuttles, artifacts, the Lantids' tile, the blank tile

Follow the `api-contract` skill: the create command's `setup` gains `extensionSide`. The website sends no `setup` (`interfaces.ts` has none). Its caller is the robot, changed in Task 5. Read both sides and say so in the report.

**Commit rule:** commit on `feat/lost-fleet-larger-maps-a` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Files:**
- Modify: `Backend/Libraries/Engine/Commands/DictatedSetup.cs`, `Backend/Libraries/Engine/Commands/DictatedSetupValidator.cs`, `Backend/Libraries/Engine/Logic/Board/BoardRandomizer.cs` (`LayExtensionAndEconomyTile`).
- Modify tests: `LostFleet/BoardsSetupTests.cs`, `LostFleet/ShipsSetupTests.cs`, `LostFleet/ShipPiecesSetupTests.cs`, `LostFleet/ArtifactsSetupTests.cs`, `LostFleet/LantidsInstituteTileTests.cs`, `LostFleet/MapSpacesTests.cs`, `Variants/DictatedSetupTests.cs`, `CHECKLIST.md`.
- Modify: `Backend/Test/Server.Test/ExtensionAndEconomyTileTests.cs`.

**Interfaces — produces:**

```csharp
// DictatedSetup
/// <summary>The side of the scoring board extension (LF p.5): the Shuttles side only with 3 or 4 seats. Null: drawn.</summary>
public ExtensionSide? ExtensionSide { get; set; }
```

- `DictatedSetupValidator.ValidateExtensionSide(side, seats, options)`, placed after `ValidateEconomyTile`. It answers:
  - `"A dictated extension side needs a Lost Fleet game."` outside the expansion;
  - `"{value} is not a side of the scoring board extension."` for an undefined value;
  - `"The extension shows its 25 VP side with 2 players and in the solo game."` for `Shuttles` with the Automa or with 2 seats.
- `BoardRandomizer.LayExtensionAndEconomyTile`: `Side = _setup?.ExtensionSide ?? (_nPlayers >= 3 && !_soloAgainstAutoma ? drawn : ExtensionSide.VictoryPoints)`, where `drawn` is one of `Enum.GetValues<ExtensionSide>()` by `ThreadSafeRandom`. The comment about slice 9 goes.
- Checklist:
  - LF-BOARD-03 becomes `tested`;
  - LF-MAP-16 becomes `tested`;
  - LF-SHIP-01 is reworded: `A game uses the spaceship boards of its spaceship tiles: with 2 players the Eclipse, the T F Mars and the Twilight; in the solo game the Eclipse, the T F Mars and the Rebellion; with 3 or 4 players all four` (sources `LF p.6; LF p.11`).

- [ ] **Step 1: Write the failing tests.** Games come from `RuleGame.Create(n, new GameOptions { GameName = "Lost Fleet", Expansion = Expansion.LostFleet })` (random; the signature is `Create(int, GameOptions)`, `RuleGame.cs:230`) or from `RuleGame.StartLostFleet(...)` with 3 or 4 races (dictated).

```csharp
[Theory][Trait("Rule", "LF-BOARD-03")][InlineData(3)][InlineData(4)]
public void WithThreeOrFourPlayersTheExtensionsSideIsDrawnInEveryGame(int players)
// 200 games: each side at least 40 times (a fair draw falls below that with a chance under 1e-15)
[Fact][Trait("Rule", "LF-BOARD-03")] public void ADictatedExtensionSideIsLaid()
// StartLostFleet(setup => setup.ExtensionSide = Shuttles, Xenos, Terrans, Bescods): the board's side is Shuttles; with
// VictoryPoints, VictoryPoints
[Fact][Trait("Rule", "LF-BOARD-02")] public void WithTwoPlayersAndSoloTheSideIsAlwaysTheVictoryPoints()
// keep or extend the existing LF-BOARD-02 test to 100 games of each, so that the new draw cannot leak to them
// DictatedSetupTests ([Trait("Kind","Other")]): Shuttles with 2 seats and in a solo Lost Fleet game, an extension side in
// a base game, and (ExtensionSide)7, each refused with its reason

[Theory][Trait("Rule", "LF-SHIP-01")][InlineData(3)][InlineData(4)]
public void WithThreeOrFourPlayersAllFourSpaceshipsAreInPlay(int players)
// 20 games: board ships exactly {Twilight, Rebellion, TFMars, Eclipse}, the same four as on the map's interspace hexes

[Theory][Trait("Rule", "LF-SHIP-02")][InlineData(3)][InlineData(4)]
public void WithThreeOrFourPlayersEachPlayerHasThreeShuttles(int players)
// a created game: LostFleetRules.Shuttles is 3 for each player, and ShuttlesLeft is 3 before any move (the Moweyds are
// not dealt: use StartLostFleet with base factions)

[Theory][Trait("Rule", "LF-SHIP-38")][InlineData(3)][InlineData(4)]
public void WithThreeOrFourPlayersTheThreeShipsWithAPlaceHoldTheThreeKinds(int players)
// 20 games: the Rebellion, the T F Mars and the Eclipse each hold a stack of 4, and the three kinds are exactly the three
// new standard tech tiles (LF p.2: TEClfOreKnw, TEClfTer, TEClfNav); the Twilight holds none; over the games the Rebellion
// holds at least two different kinds

[Theory][Trait("Rule", "LF-SHIP-39")][InlineData(3)][InlineData(4)]
public void WithThreeOrFourPlayersEachOfTheFourShipsHoldsADifferentToken(int players)
// 20 games: four tokens, all different, each one of the 8 new ones

[Theory][Trait("Rule", "LF-SHIP-55")][InlineData(3)][InlineData(4)]
public void TheTwilightHoldsAsManyArtifactsAsPlayers(int players)
// 20 games: players artifacts, all different, each one of the 13

[Fact][Trait("Rule", "LF-BASE-08")] public void TheLantidsUseTheirThreePlayerTileWithThreePlayersAndNoneWithFour()
// StartLostFleet(Lantids, Xenos, Bescods): the Lantids' state holds LantidsInstituteSide.ThreePlayers;
// StartLostFleet(Lantids, Xenos, Bescods, HadschHallas): no tile (null)

[Fact][Trait("Rule", "LF-MAP-16")] public void ABlankInterspaceTileIsEmptySpaceLikeAnyOther()
// on Boards.LostFleet(3), hex "I8-0" (the blank, at (11, 6), between the sectors "1" (the centre), "2" and "7outlined",
// the space sectors numbered 0, 1 and 6): it holds no planet and no ship, and IsSpace is true. Then a move that needs
// empty space succeeds there. LF-MAP-15's arrangement uses 2-player hex ids and cannot be copied; use the simpler proof,
// an Ivits space station: StartLostFleet(Ivits, Xenos, Bescods) (the Ivits' starting placement as the scenario allows),
// EditGame gives the Ivits their planetary institute and Q.I.C., and PlaceBuilding puts an Ivits structure on a planet hex
// of sector "1" whose Distance to I8-0 the test asserts (at most their range); the space station posted on I8-0 is
// accepted. Control: the same move on "I1-0" (the Twilight's hex) is refused, as LF-MAP-14 says. If the scenario makes the
// space station awkward, a satellite of a federation through I8-0 is the alternative; the report says which
```

  - `ExtensionAndEconomyTileTests` (Server): a dictated 3-seat game with `extensionSide: 1` shows `"extension": { "side": 1, ... }` in the game view.
- [ ] **Step 2: Run to see them fail:** `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~BoardsSetupTests|FullyQualifiedName~ShipsSetupTests|FullyQualifiedName~ShipPiecesSetupTests|FullyQualifiedName~ArtifactsSetupTests|FullyQualifiedName~LantidsInstituteTileTests|FullyQualifiedName~MapSpacesTests|FullyQualifiedName~DictatedSetupTests"`.
  - **Two passes, because `DictatedSetup.ExtensionSide` does not exist yet** (Gate 2):
    - first write and run only the ship, shuttle, artifact, Lantids and blank-tile tests (LF-SHIP-01, -02, -38, -39, -55, LF-BASE-08, LF-MAP-16). They may already pass, since that code follows the count; the report names which did. They prove the 3- and 4-player behaviour that slices 4 to 6 wrote but could never reach;
    - then write the extension-side tests (LF-BOARD-03, the dictated side, its refusals, the Server test). They fail to compile: that is their red.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** the narrow command, then the three full suites. Expected: PASS.
- [ ] **Step 5: Commit**

```bash
git add Backend
git commit -m "feat: with 3 or 4 players the scoring board extension shows a random side; the pieces at 3 and 4 players tested" -m "<co-author line>"
```

---

### Task 5: The robot seats 3 or 4 players and checks the board on the page

**Commit rule:** commit on `feat/lost-fleet-larger-maps-a` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Files:**
- Modify: `scripts/walk/walk.mjs`, `scripts/walk/03-create.mjs`, `scripts/walk/06-round.mjs`, `scripts/walk/08-reject.mjs`, `scripts/walk/common.mjs`.
- Create: `scripts/fixtures/setups/lost-fleet-3p.json`, `scripts/fixtures/setups/lost-fleet-4p.json`.

**`WALK_SEATS=<2|3|4>`** (default 2, documented in `walk.mjs`'s header). It is parsed with `Number` and `Number.isInteger`; another value exits 2 with a message, as `WALK_PREFER` does. `TAGS = ['p1','p2','p3','p4'].slice(0, SEATS)` is exported from `common.mjs` (computed from the variable).
- **`walk.mjs`:**
  - signs in and names each tag (`walk<n>-<ts>@example.com`; `alice`, `bob`, `carol`, `dave` + ts);
  - passes every other player's name to `03-create.mjs`;
  - **prints `walk: game <id>` right after `03-create.mjs`** (read from `.walk/game-id.txt`), not only at the end (`walk.mjs:132` today), so that a walk stopped later still names its game. The last line stays;
  - runs `07-list.mjs` for each tag;
  - with `SEATS > 2` it skips the `LIVE=1` round, `12-live.mjs` and `13-refused.mjs` (call 12), and logs `walk: live checks and the refused move run with 2 seats only`;
  - parses the artifacts line with `/^artifacts: (.*?)\r?$/m`.
- **`03-create.mjs`:**
  - `byForm` searches and adds each other player in turn;
  - `byApi` sends `playerIds` of `p2..pN`;
  - the game read back must have `SEATS` players, else an ERROR. With `setup.factions`, each seat's race is checked as today, over all seats.
- **`06-round.mjs`:**
  - every `['p1','p2']` becomes `TAGS`, and the counters (`gameLoads`, `navs`, `remoteCalls`) become objects built from `TAGS`;
  - "nobody can act" lists every seat's status;
  - after a move, each other seat's page goes through the checks that today look at the one other page, each with its own `before` snapshot. **The check is explicit** (Gate 2, minor 1): for each other seat, `navs[other] === before.navs` (no reload or navigation), and within `until(..., 20000)` its status differs from `before.st` or `gameLoads[other] > before.loads`. A miss is an ERROR line naming the seat and the step;
  - the line becomes `artifacts: p1 <n>, p2 <m>[, p3 <k>[, p4 <l>]]`;
  - screenshots of an error are taken for every tag;
  - `LIVE=1` with `SEATS > 2` exits 2 with a message (the walk never asks for it).
- **`08-reject.mjs`:** the idle tag is the first of `TAGS` that is not the active player.
- **`common.mjs`:**
  - `checkBoardPieces`: with a setup naming `extensionSide`, the side must equal it. Otherwise it must be 0 with 2 seats or solo, and 0 or 1 with 3 or 4 (`Number.isInteger`, never truthiness). The log names the side.
  - `checkFactions`: the Lantids' tile is `SoloAndTwoPlayers` (0) with 2 seats or solo, `ThreePlayers` (1) with 3, and absent (`!('lantidsInstituteTile' in st)`) with 4. The seats are `game.players.length`, the Automa counted, as `BaseFactionChanges.LantidsInstituteTile(game)` counts them.
  - **`checkFactionsOnPage`** (`common.mjs:541-582`; Gate 2, major 1). Today it expects exactly one drawn `[data-lantids-institute="0"]` in any Lost Fleet game (`LANTIDS_SOLO_AND_TWO_PLAYERS = 0`, line 371). Without this change game AN fails, and game AO fails whenever the Lantids are dealt. With the same seat rule as `checkFactions`, the Lantids' player area holds:
    - exactly one drawn `[data-lantids-institute="0"]` with 2 seats or solo;
    - exactly one `[data-lantids-institute="1"]` with 3;
    - no `[data-lantids-institute]` at all with 4.

    A base game holds none, as today. One shared function gives the expected side for both checks (for example `lantidsSide(game)`, returning 0, 1 or `null`). The comments at lines 368-369 ("the walks' games, which have 2 players …") and 541-543 are rewritten to say the seat rule. Compare with `null` by `===`: side 0 is a value.
  - **`checkBoardPiecesOnPage`** (Gate 2, minor 6): the tab "Scoring Board" holds exactly one `[data-scoring-extension][data-side="<the API's side>"]` (`ScoringBoardExtension.svelte:22` writes `data-side`), so that game AN proves the Shuttles side on the page. A miss is an ERROR line.
  - **New `checkMapOnPage(p, game)`**, on the tab "Map", once per walk, right after `03-create`'s page checks, for every game, base or Lost Fleet. Find the hex element's selector in `hex/Hex.svelte` (the walk already clicks `polygon.clickable`; the local-dev skill names `data-hex-id`). **Every selector is scoped to the main map** (the `.map` element that `Map.svelte` draws in the main view: `MainView.svelte` on desktop), never the minimaps the page also draws (the colonization overlay's minimap of the board, for one). If the main map has no distinguishing attribute, scope by the tab panel that holds it.
    - the number of hex elements equals the number of hexes in `game.boardState.map.sectors[].hexes`;
    - every hex id of the API is on the page once;
    - every hex's bounding box lies inside the `.map` element's box, with 1 pixel of tolerance;
    - no two hex centres are closer than 0.5 × the smallest hex width (neighbouring centres are 0.866 × the width apart). Tiles that overlap or are stacked at 0,0 fail here;
    - every `img` inside a `.sector` has loaded (`naturalWidth > 0`), and none has `undefined` in its address;
    - in a Lost Fleet game the `img` addresses hold `Sectors/DeepSpace/` exactly 8 times (6 on 1- and 2-player boards) and `Sectors/Interspace/` once per interspace sector;
    - a page error (such as `Shape 9 not handled`) already fails the script through `finish`;
    - it waits for the hexes with `until(..., 10000)`; a miss is an ERROR line naming the first bad hex;
    - it logs `map: <n> hexes, <s> tiles checked`;
    - it takes `p1-11-map.png`.
- **Fixtures** (from "The rule tests' boards" above; the numbers are the enums'):
  - `lost-fleet-3p.json`:
    - `"factions":[6,2,9]` (Xenos, Lantids, Bescods: the Lantids show the 3-player tile);
    - the 3-player map (sectors, `sectorRotations` nine zeros, faces, turns, interspace as in the plan);
    - `"ships":[{"ship":0,"federationToken":48},{"ship":1,"techTile":9,"federationToken":46},{"ship":2,"techTile":10,"federationToken":50},{"ship":3,"techTile":11,"federationToken":49}]`;
    - `"economyTile":0`, `"extraAdvancedTile":3`, `"extensionSide":1`, `"artifacts":[1,4,0]`.
  - `lost-fleet-4p.json`:
    - `"factions":[6,1,9,8]` (Xenos, Terrans, Bescods, Hadsch Hallas);
    - the 4-player map;
    - the same ships;
    - `"economyTile":1`, `"extraAdvancedTile":3`, `"extensionSide":0`, `"artifacts":[1,4,0,2]`.
  - The ships' pieces equal `Boards.LostFleetShips(3)` and `(4)` of Task 2, number for number: the Rebellion's token is 46 (`ShipPowerTokens`), as in `Boards`, not 43 (`ShipCredits`) (Gate 2, minor 5). The Twilight's 48, the T F Mars' 50 and the Eclipse's 49 are those of `lost-fleet-2p.json`. Check that file's tiles and tokens against `Boards.LostFleetShips(2)`; if they differ, follow `Boards` in the new fixtures and say so.
  - Check each number against the enums before writing: `Race`, `StandardTechnologyTileType` 9-11, `FederationTokenType` 43-50, `ArtifactType`.

- [ ] **Step 1:** Change the scripts and add the fixtures.
  - `node --check` each changed script.
  - Check each fixture with `node -e "JSON.parse(require('fs').readFileSync(process.argv[1],'utf8'))" <file>`.
  - The fixtures' legality is proven by the server: Task 6's first walk of each fixture gets a 400 with the reason for an illegal setup. Fixing the fixture then is that walk's one fix. Their maps equal `Boards.LostFleet(3)` and `(4)`, which Task 2's self test already proves legal.
- [ ] **Step 2: Commit**

```bash
git add scripts
git commit -m "test: the robot seats 3 or 4 players and checks the board drawn on the page" -m "<co-author line>"
```

---

### Task 6: Openings of 3 and 4 seats in the browser; two games recorded

**Commit rule:** commit on `feat/lost-fleet-larger-maps-a` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

**Files:**
- Modify: `.claude/skills/local-dev/SKILL.md` ("Recordings and the walk"). It documents:
  - `WALK_SEATS`;
  - the map check;
  - the two fixtures;
  - the side and Lantids rules of the checks;
  - the commands of games AM to AR;
  - the two recordings;
  - that live checks run with 2 seats only.
- Create: `Backend/Test/Server.Test/Recordings/opening-3p-lost-fleet.jsonl.gz`, `opening-4p-lost-fleet.jsonl.gz`, and their snapshots (by the tools).

- [ ] **Step 1:** `timeout 30m dotnet test ./Backend/Test/Server.Test/`: every case passes before anything is recorded.
- [ ] **Step 2: Run the walks.** This checkout's apps on ports 5090 and 3010. Run them one at a time, each as the Global Constraints say, with `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010` in front:

```bash
WALK_SEATS=4 WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-4p.json STEPS=16 timeout 15m node scripts/walk/walk.mjs   # game AM: 4 seats, the dictated 4-player board; recorded
WALK_SEATS=3 WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-3p.json STEPS=14 timeout 15m node scripts/walk/walk.mjs   # game AN: 3 seats, the dictated 3-player board, the extension's Shuttles side, the Lantids' 3-player tile; recorded
WALK_SEATS=4 WALK_EXPANSION=lost-fleet STEPS=4 timeout 15m node scripts/walk/walk.mjs   # game AO: 4 seats by the form, a random board and side; not recorded
WALK_SEATS=3 STEPS=4 timeout 15m node scripts/walk/walk.mjs   # game AP: a base game of 3 seats by the form: the base board drawn as before; not recorded
WALK_SEATS=4 STEPS=4 timeout 15m node scripts/walk/walk.mjs   # game AQ: a base game of 4 seats by the form; not recorded
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-2p.json STEPS=12 timeout 15m node scripts/walk/walk.mjs   # game AR: the two-seat walk unchanged; not recorded
```

  - **How the games are judged.**
    - Each must print `walk: <STEPS> steps` and `walk: game <id>` (now printed right after 03-create, Task 5), and its log must hold `map: … checked` and `boards read back:` with the side.
    - AM and AN run 3 and 4 seats, so `walk.mjs` skips the live checks and `13-refused.mjs` (call 12). They end with exit 0.
    - AN's side is 1, and its `factions:` line has the Lantids with tile 1.
    - AM's and AN's seats are 4 and 3.
    - AP and AQ show base shapes 3 and 4 with 152 and 190 hexes.
    - AR is the regression of the two-seat path (Gate 2, major 2):
      - its walk **ends with exit 1 at live check 2**, as on `main` (the known red, owed to 9b). That check is in `06-round.mjs` with `LIVE=1` (`walk.mjs:113`, `06-round.mjs:104-128`), so AR stops before `07-list`, `09-rollback`, `10-rename`, `13-refused` and `12-live`. That is expected;
      - AR is judged by `walk: 12 steps` (`walk.mjs:107`) and `walk: game <id>`, both printed before the live checks once Task 5 prints the id after 03-create, plus `map: … checked` and the replay-reload round's pass;
      - the stop at live check 2 is exempt from the retry rules: it is not a miss, and no run is repeated for it;
      - if any two-seat walk does reach `13-refused.mjs`, its "Local Supabase is not running" stop is environment-class (call 12).
      - Any other stop of AR is a miss under the retry rules.
  - **The retry rules meet a fix** as in slice 8's Task 4:
    - a fix in a script of Task 5 or a fixture is the one fix, and the next run counts;
    - a fix in the engine or the website is allowed only for a defect of Tasks 1 to 4, committed by itself before this task's commit, with its test; the narrow commands and the three full suites (and `pnpm check && pnpm build`) run again before the walk's next run;
    - a defect outside this slice is not fixed here: report it and the walk's proof as owed, with the log's last lines.
  - **Note the game ids and copy the map screenshots** (`.walk/p1-11-map.png`) of AM, AN, AP and AQ to the scratchpad before the next walk. Look at them:
    - the slid sectors without gaps or overlaps;
    - the deep space pictures turned into their notches;
    - the two side-by-side tiles of AN's larger gap;
    - AM's centres side by side;
    - the base boards as on `main`.

    The report attaches their paths for open questions 1 and 2.
- [ ] **Step 3: Add the recordings.**
  - Run `pnpm recording:add <game AM's id> opening-4p-lost-fleet` and `pnpm recording:add <game AN's id> opening-3p-lost-fleet`.
  - Both games went through `09-rollback.mjs` (`walk.mjs:127`) before the recording is taken, so each recording holds its rollback line. That is expected: the replay test replays the game's actions as stored after the rollback. The report says so, and does not trim the recordings.
  - Then write their snapshots as slice 8's Task 4 did: `UPDATE_SNAPSHOTS=1 timeout 30m dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~GameListsTests"`. If the snapshot folders of the two recordings are still missing afterwards, run the same with `FullyQualifiedName~SnapshotTests`, and say which filter wrote them.
  - Restore the line-ending churn as the Global Constraints say, never touching a file of a new recording.
  - In the end, `git status --short Backend/Test/Server.Test` lists only files of the two new recordings, and of the game list's snapshot if it lists recordings.
  - Then run `timeout 30m dotnet test ./Backend/Test/Server.Test/`: every case passes.
  - The report says that the first view of `opening-3p-lost-fleet` holds map shape 9, 8 deep space and 8 interspace sectors, and the extension's side 1. For `opening-4p-lost-fleet`: shape 10, 8 and 10, side 0.
- [ ] **Step 4:** Stop what you started; ports 5090 and 3010 free.
- [ ] **Step 5: Commit.**

```bash
git add .claude/skills/local-dev/SKILL.md Backend/Test/Server.Test
git commit -m "test: openings of 3 and 4 seats on the Lost Fleet boards in the browser; two games recorded" -m "<co-author line>"
```

If the apps cannot be started: commit the skill text only, and report that the walks and the recordings are owed.

---

### Task 7: The checks CI runs

**Commit rule:** commit on `feat/lost-fleet-larger-maps-a` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

- [ ] **Step 1: Compare the coverage.**
  - Run `pnpm rules:coverage`: it exits 1 as before this plan. Compare its uncovered members with a run on an export of the start commit (`git archive` into a scratch folder), by hand (Windows paths, as slices 4e to 8 did).
  - **No new member may be uncovered without a truthful row** in `COVERAGE-EXCEPTIONS.md`. That covers every member of:
    - `Logic/Board/Map/MapService.cs`: `PutACandidateInTheCentre`, `Distance(int, int, int, int)`, `CreateMap`'s changed lines;
    - `Logic/Board/Map/LostFleetMapBuilder.cs`: `DrawInterspace`, `ShipHoleSets`, `ShipsAreSpaced`, and the throw for a shape without a legal set;
    - `Logic/Board/BoardRandomizer.cs`: `MapShapeOfTheGame`, `LayExtensionAndEconomyTile`;
    - `Commands/DictatedSetupValidator.cs`: `LostFleetShape`, `ValidateSectors`, `ValidateInterspace`, `ValidateExtensionSide`;
    - `Logic/GameManager.cs`: `ValidateCreateGameCommand`'s removed branch.

    Prefer a rule test. The throw for a shape without a legal set is reached by no shape the game has: if it is listed, its row says so ("a defect of `MapData.json` only; every shape has legal sets, `LargerMapLayoutTests` LF-MAP-21").
  - **Covered members.** A listed member that this plan made fully covered is removed from the table (the script fails on it).
  - **Committing.** When this step changed a file, commit before the next step:

```bash
git add Backend/Test/Rules.Test
git commit -m "test: the larger boards' code is covered or listed with a true reason" -m "<co-author line>"
```

  With nothing to commit, say so in the report.
- [ ] **Step 2: Run `local-ci`.** With a clean tree, run the `local-ci` skill on the sides the diff selects (backend and frontend), with the start commit the controller wrote in the header as base. It is the last thing run.
- [ ] **Step 3: Report.** The report gives:
  - the `local-ci` table;
  - the coverage comparison;
  - the checklist rows:
    - LF-MAP-10, -11, -16 and LF-BOARD-03 now `tested`;
    - LF-MAP-18 to -22 new;
    - LF-SHIP-01 reworded;
    - the rows with new tests (LF-MAP-04, -06, -07, -12, -13, LF-BOARD-02, LF-SHIP-02, -38, -39, -55, LF-BASE-08);
  - the one changed assertion (`DictatedSetupTests.cs:382`) and the replaced refusal test, and why;
  - the tests of Task 4 that passed before the change (the 3- and 4-player code slices 4 to 6 wrote);
  - what the robot ran and saw:
    - games AM to AR;
    - the paths of the four map screenshots;
    - the two recordings and their first views;
  - that no existing recording changed, and why (the Global Constraints);
  - the `Map.svelte` diff and the hex-position proof;
  - what is owed (the header's list, items a to e);
  - any robot stop counted as environment-class, with its log lines;
  - the fourteen author's calls and the six open questions, as still open for the owner;
  - this line, as written: "the epic must not reach `main` before part 9b is done and the owner answers slice 9a's open question 2, with the open questions of the earlier slices".

---

## Lessons of the earlier Gate 2 reviews, applied from the start

- **Slice 8, M1** (a control that cannot give the other answer): every "random" test asserts the variety of its outcomes: centres, sides, turns, legal sets. The 2-player alternation test pins the old outcomes, so the new rule cannot widen them unnoticed.
- **Slice 8, minor 7; 7d, minor 7** (a check that fails without the feature):
  - the map check fails on `Map.svelte`'s "Shape not handled" and on overlapping tiles;
  - the seats check fails on a 2-seat game read back;
  - the side check fails on side 0 in game AN.
- **7d, minor 4; slice 8, minor 4** (zero is falsy): side 0, tile 0, ship 0 and hole index 0 are tested with `===` or `in`.
- **7d, minor 8** (every new robot wait is bounded): the map check's wait is `until(..., 10000)`.
- **Slice 8, minor 11** (the rulebook text first): Task 1 Step 0.
- **Slice 8, minor 8** (say which tests fail before the change): Tasks 1, 2 and 4 name what fails and what already passes.

## Risks

1. **The slide direction differs from the pictures** (call 4). Gate 2 checked calls 2 and 3 against the rendered LF p.4-5. The tests assert structure first. A mirrored picture changes the data and the tests' copy of the tables, not the code (open question 2).
2. **The repair loop at 4 players.** More sectors make twin planets likelier, and `FixInvalidHexes` turns only space sectors (`Debug.Assert` 2 or 3 sectors). The 500-map tests of LF-MAP-07 at 3 and 4 players prove it ends. If a run is slow, measure it; the base 4-player board already lives with 10 sectors.
3. **The website's map at 4 players** (smaller than first stated, Gate 2).
   - The board is wider (columns 0-19) and its hexes about 10% smaller than at 2 players.
   - At the same height it needs about 1.14 times the height in width. The base 4-player board already needs about 1.30 times, and fits.
   - `MainView.svelte` and `MobileView.svelte` give the map a height, and the width follows. A layout that clips the map's right side shows in AM's screenshot; the map check's "inside the `.map` box" does not see a clip by a parent.
   - The report states what the screenshot shows. A clip is fixed in this plan only if it is a one-line style change in the map's parent; otherwise it is owed with open question 4.
4. **Deep space pictures in the new notches.** `Sector.svelte` turns a picture by the tile's turn and by the notch's form (one or two hexes in its leftmost column). The new notches have only those two forms, by the hex grid. Their hexes are listed by form exactly as on the 2-player board ("The order of the lists"). AN's screenshot is the check.
5. **The robot with four browsers.**
   - Steps are slower, and the 12-minute walk limit may stop AM. The one fix is a lower `STEPS`.
   - The screenshot cap (`WALK_MAX_SCREENSHOTS`, 120) is shared by four seats.
   - Game AO's random factions can deal the Ivits, whose placement comes last; that is the base game's order, which the walk already plays at 2 seats.
6. **`06-round.mjs`'s "other page" checks** were written for one other page. Checking each other page multiplies the waits. If the step loop gets too slow, check the next seat in turn order only, and say so (a fix of Task 5's script, counted as the one fix).
7. **Line numbers** are from `af3205d5` (slice 8 in review), checked again at `c246d21a`; follow the code at the start commit.
8. **The other implementation's layout** was read as a cross-check of call 2 only. Its code carries no licence, and none is copied; the plan's coordinates come from its own construction, which reproduces slice 2's board exactly.

---

## Part 9b, scope note (its own plan later; not part of this plan's tasks)

**Branch:** `feat/lost-fleet-larger-maps-b`, cut from the epic once 9a is merged. About 6 to 8 tasks.

1. **Limits that fit 3 and 4 seats** (open question 6). Whole-game defaults per seat count in `walk.mjs` (`LIMIT_MIN`, `FULL_MAX_STEPS`), each under an outer `timeout` 10 minutes longer, agreed with the owner first. The walk's no-progress guard stays.
2. **Whole games in the browser:** solo, and 2, 3 and 4 seats (`WALK_FULL=1`), Lost Fleet. None is recorded unless small.
3. **The end-of-epic ledger.** A file under `scripts/fixtures/` that lists each target of the spec's "What the robot must show at the end":
   - each of the four new factions played to the end using its ability;
   - each ship explored, and each of its three action spaces used (12);
   - mines on asteroids and on a protoplanet;
   - each of the 13 artifacts, the 8 ship federation tokens and the 3 ship tech tiles taken once;
   - each new booster held;
   - each new round, final and advanced tile in play;
   - both sides of the extension, of the economy tile and of the Lantids' tile.

   Each target names the dictated fixture and the walk that reaches it.
4. **A checker** (`scripts/walk/coverage.mjs`). It reads the listed games from the API (their states and logs) and exits 1 on any target missed: "A run that misses its target fails". The walks get the preferences they need to aim at a target, as `WALK_PREFER=artifacts` does today.
5. **Fixtures that deal the rest:** artifacts four at a time over 4-seat games, tokens and tiles across ships, the Lantids' 3-player side, the Shuttles side.
6. **The known red:** the two-seat walk's live check 2. Diagnose it, then fix it or document it with the owner, before the epic reaches `main`.
7. **The protoplanet mine** the robot owes since slice 3.
8. **`coverage plus local-ci`**, and the epic's own final review before the pull request to `main` (dev-flow Stage 4), which the owner opens and merges.

## Gate 2 review (2026-12-05)

Verdict REVISE: 2 major findings and 9 minor. Each was checked against the code at `c246d21a` and the rendered PDF before it was folded in. All were valid.

**Context**
- The start commit is `c246d21a` on `epic/implement-lost-fleet`, with slice 8 merged (header, "What slices 1 to 8 leave", Risk 7).
- The reviewer rendered LF p.4-5 from `C:/Users/andre/Downloads/GaiaProject_LostFleet_Rulebook.pdf` (crops in `lfpdf/`) and recomputed the tables (`geo/geo.py`). The pictures confirm:
  - the 3-player extras, and the pair bordering {2, 7, 8};
  - N1-N8;
  - the 4-player centres along v1;
  - the hole and notch counts, the sides and the interspace sets;
  - the 5 and 21 legal sets.
- Open questions 1 and 3 are closed, and so is the centres' half of 2. Only the slide direction (call 4) and the look on screen stay open. Calls 2, 3 and 14, the rulebook note, Risk 1 and the 9b note's epic line are updated.

**Major 1: `checkFactionsOnPage`** (Task 5). It expected `[data-lantids-institute="0"]` in every Lost Fleet game, so AN, and AO with the Lantids, would have failed. It now follows the seat rule:
- 0 with 2 seats or solo;
- 1 with 3;
- none with 4.

A shared `lantidsSide(game)` serves both checks, and the comments at `common.mjs:368-369` and 541-543 are rewritten.

**Major 2: the walk's ending** (Tasks 5 and 6).
- `walk.mjs` prints `walk: game <id>` right after 03-create.
- `13-refused.mjs` is skipped with 3 or 4 seats (call 12). In a two-seat walk its "Local Supabase is not running" stop is environment-class.
- AR is expected to exit 1 at live check 2 (`06-round.mjs` with `LIVE=1`, `walk.mjs:113`). It is judged by `walk: 12 steps`, the game id and the map line, and that stop is exempt from retries.
- The AM and AN recordings hold 09-rollback's rollback line.

**Minors**
1. The no-reload check of the other seats is now explicit (06-round): `navs` unchanged, and within 20 s a status change or more game loads.
2. LF-MAP-21 uses 600 boards. The miss chance at 4 players is about 4e-12; the old "below 1e-8" at 400 boards was wrong (about 7e-8).
3. Call 7 is reworded: a rejection draw is also uniform, and listing is chosen for its bound. Open question 5 is mostly moot.
4. "See them fail" is corrected:
   - Task 2's red is a compile failure, then the behavioural red once the helpers exist.
   - Task 4 runs the ship, shuttle, artifact, Lantids and blank-tile tests first, then the extension-side tests, whose red is a compile failure.
5. The 3-player fixture's Rebellion token is 46 (`ShipPowerTokens`), as in `Boards.LostFleetShips`, and both fixtures are checked against `Boards`.
6. `checkBoardPiecesOnPage` checks `[data-scoring-extension][data-side="<API side>"]` (`ScoringBoardExtension.svelte:22`).
7. The map check's spacing threshold is 0.5 × the hex width, and its selectors are scoped to the main map.
8. LF-MAP-16 proves I8-0 at (11, 6) with an Ivits space station (or a federation's satellite) and a control on `I1-0`, not with LF-MAP-15's 2-player ids.
9. Wording:
   - `RuleGame.Create(n, new GameOptions { …, Expansion = Expansion.LostFleet })` (`RuleGame.cs:230`) in Tasks 3 and 4;
   - the board helper moves to the shared `internal static class RandomBoards` (`Scenario/RandomBoards.cs`), used by `LargerMapLayoutTests` and `DeepSpaceFacesTests`.

**Risk 3** is restated as smaller: the 4-player board needs about 1.14 times its height in width, against about 1.30 for the base 4-player board, which already fits.
