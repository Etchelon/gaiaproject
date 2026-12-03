# The Lost Fleet, slice 2: the map — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A Lost Fleet game, solo or with 2 players, is played on the expansion's map: the space sectors slid by one space, six interspace tiles in the holes (three of them ships), six deep-space tiles on the outer edge. The website draws it, the sector rotation and the Automa work on it, and the robot plays a solo game. The new planets and the ships are on the map but nothing can be done with them yet.

**Architecture:** The map stays a flat list of `Hex` with absolute `Row`/`Column`; a hex gains its tile's kind and, on an interspace tile, its ship. `MapData.json` gains the two new shapes (sector positions, holes, notches) and the sixteen deep-space faces; `MapService` assembles them. The website places every tile and hex from the coordinates the server sends. A dictated setup can fix the whole map, which is how the rule tests get a known board.

**Tech Stack:** C# / .NET 11 (Engine, Server, xunit), SvelteKit 5 (`Frontend/Web`), Playwright scripts (`scripts/walk`).

**Spec:** `docs/superpowers/specs/2026-12-02-lost-fleet-expansion-design.md` — sections "The map", "Constraints", "A dictated setup, in development only", "The Automa" (setup only), "Tests and the robot", row 2 of "Slices".

**Branch:** `feat/lost-fleet-map`, cut from `feat/lost-fleet-switch` (slice 1). Start commit: `94d25ae`. Its pull request will target `epic/implement-lost-fleet`, never `main`; nothing is pushed and no pull request is opened by this plan. The `dev-flow` skill still names `develop/upgrade`: that branch is retired, ignore those lines. The spec asks each plan's first task for a text copy of the expansion's rulebook: Task 1 makes it.

## Global Constraints

- Enums are stored and sent as numbers and `Frontend/Web/src/lib/dto/enums.ts` mirrors them by order: new members are appended, never inserted; a new enum goes at the end of `enums.ts`.
- **Nothing new is written for a base game.** Every member this plan adds to a stored class or to a view model is nullable, or an enum whose base value is 0, and carries `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]` (`WhenWritingDefault` for such an enum). On the website the matching member is optional (`?:`). Each new stored member is copied in its class's `Clone()`. `Backend/Test/Engine.Test/DataAccess/StoredMembers.baseline.txt` is never edited.
- The base rule tests, the base recordings and their snapshots under `Backend/Test/Server.Test` stay green and are not edited. The only recording this plan replaces is `opening-2p-lost-fleet` (and its snapshot folders), in Task 6.
- A task that touches a view model, an enum the website reads or the create command follows the `api-contract` skill: both sides in that task's commit. The website still knows nothing of a dictated setup.
- Every component enum is listed through `GameCatalog` only (a guard test fails otherwise). `PlanetType`, `MapShape`, `TileKind` and `Spaceship` are not component enums of the catalog in this slice.
- **The local database is shared with the owner's other checkout, whose API (port 5080) and website (port 3000) may be running.** Never run `pnpm supabase:reset`, never stop the stack, never kill a process this session did not start. This plan adds no migration.
- A task's own check is the narrow command its steps name. Nobody runs the `local-ci` skill before the last task.
- Every commit is made on `feat/lost-fleet-map`; its message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below). Commits are signed by the repository's configuration: never pass `--no-gpg-sign`.
- The scenario helper `BoardShape` of `Rules.Test` parses sector ids as numbers: never call it on a Lost Fleet map (ids such as `I1` and `13b`).
- Shell commands run from the repository root unless a step says otherwise. C# files use tabs. Comments say why, in plain English.
- Rule tests: one row of `Backend/Test/Rules.Test/CHECKLIST.md` per rule, ids `LF-MAP-NN`, expected values from the rulebook (`LF p.N`) and the pictures (`LF art <path>`), never from the engine; tests in `Backend/Test/Rules.Test/LostFleet/` with `[Trait("Rule", id)]`. A test that is not a rule carries `[Trait("Kind", "Other")]`.

## The map, in the app's coordinates

The app's hexes are flat-topped; a hex is `(row, column)`; its neighbours are `(row ± 2, column)` and `(row ± 1, column ± 1)`. A space sector is 19 hexes; its position is its top-left corner (its middle hex, index 9, is at position + (4, 2)).

The 2-player and the solo layout are the same 157 hexes (rows 0 to 26, columns 0 to 14):

| Piece | Positions |
|---|---|
| Centre sector | (9, 5) |
| Outer sectors, clockwise from the top | (0, 6), (6, 10), (15, 9), (18, 4), (12, 0), (3, 1) |
| Holes (one interspace hex each), clockwise from the top right: H1..H6 | (9, 9), (14, 10), (18, 8), (17, 5), (12, 4), (8, 6) |
| Notches (one deep-space tile each), clockwise from the top right: N1..N6, each with its three hexes in clockwise order | N1 (3,11) (4,12) (5,11) · N2 (15,13) (14,14) (16,14) · N3 (23,9) (24,10) (25,9) · N4 (22,2) (21,3) (23,3) · N5 (10,0) (11,1) (12,0) · N6 (2,4) (1,5) (3,5) |

Checks a test can make without the engine: every outer sector touches the centre sector along exactly 2 of the centre's hexes; neighbouring holes are 3 apart and every second hole is 5 apart; column 0 holds exactly 5 hexes, in rows 10, 12, 14, 16, 18 (the "horizontal line of 5 hex spaces along the top" of LF p.11: the Automa's board order reads columns left to right).

A deep-space tile is three hexes around one corner. Its picture (`Frontend/Web/static/assets/Resources/Sectors/DeepSpace/<face>.webp`) shows one hex on the left (tile hex 0), one top right (1), one bottom right (2). Faces, read from the pictures (P protoplanet, X transdim planet, A asteroids, - empty space):

| Face | 0 | 1 | 2 | | Face | 0 | 1 | 2 |
|---|---|---|---|---|---|---|---|---|
| 11a | P | A | - | | 11b | - | A | - |
| 12a | X | P | - | | 12b | A | - | - |
| 13a | X | - | A | | 13b | - | - | A |
| 14a | P | - | A | | 14b | - | - | A |
| 15a | P | - | - | | 15b | P | - | A |
| 16a | - | - | P | | 16b | A | - | A |
| 17a | X | - | - | | 17b | - | A | - |
| 18a | P | - | - | | 18b | - | A | - |

A tile lies in a notch in one of 3 turns: with turn `t` (0, 1, 2), tile hex `i` lies on the notch's hex number `(i + t) mod 3` of the clockwise list above.

Interspace sets (LF p.4, p.11; pictures under `Sectors/Interspace`): 2 players: Eclipse, T F Mars, Twilight, 2 asteroids, 1 protoplanet. Solo: Eclipse, T F Mars, Rebellion, 2 asteroids, 1 protoplanet. Ships and the other tiles alternate round the ring of holes.

## Review Focus

1. A base game's stored hexes and views are unchanged: no `TileKind`, no `Spaceship` key in a base document or view. Tests in Task 1 (and the replays).
2. The validity repair (`FixInvalidHexes`) never turns a deep-space or interspace tile and always ends: 500 created Lost Fleet maps are all valid. Test in Task 2.
3. A Lost Fleet game with 3 or 4 seats is refused with a message until its layouts exist (slice 9), never created on a wrong map. Test in Task 2; the website says so before the launch (Task 5).
4. A posted move that aims at a ship's hex (satellite of a federation, lost planet, space station, mine) is refused with a message and leaves the game unchanged. Tests in Task 4.
5. The Automa plays a whole solo game on the new map without an exception, although asteroids and protoplanets lie in its range. Test in Task 4 (engine, 20 games to the end of round 1) and the robot in Task 6.

---

### Task 1: Tile kinds, ships and the new planet types in the model and the views

Follow the `api-contract` skill: both sides of the contract in this task's commit.

**Files:**
- Create: `Backend/Libraries/Engine/Enums/TileKind.cs`, `Backend/Libraries/Engine/Enums/Spaceship.cs`
- Modify: `Backend/Libraries/Engine/Enums/PlanetType.cs`, `Backend/Libraries/Engine/Enums/MapShape.cs`
- Modify: `Backend/Libraries/Engine/Model/Board/Hex.cs`
- Modify: `Backend/Libraries/ViewModels/Board/SectorViewModel.cs`, `HexViewModel.cs`; `Backend/Server/Games/Views/BoardViews.cs`
- Modify: `Frontend/Web/src/lib/dto/enums.ts`, `Frontend/Web/src/lib/dto/interfaces.ts`
- Create: `Backend/Test/Engine.Test/DataAccess/HexStoredFormatTests.cs`
- Modify: `Backend/Test/Server.Test/GameViewsTests.cs`

**Interfaces — produces:**

```csharp
public enum TileKind { SpaceSector = 0, DeepSpace = 1, Interspace = 2 }
public enum Spaceship { Twilight = 0, Rebellion = 1, TFMars = 2, Eclipse = 3 }
// PlanetType: Asteroids and Protoplanet appended after LostPlanet (values 10 and 11)
// MapShape: LostFleet1P, LostFleet2P, LostFleet3P, LostFleet4P appended after IntroductoryGame34P (values 7 to 10)

// Hex
[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public TileKind TileKind { get; set; }
[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]    public Spaceship? Spaceship { get; set; }
/// Empty space: no planet and no ship. Computed, never stored.
public bool IsSpace => !PlanetType.HasValue && Spaceship == null;
// Hex.Create gets two optional parameters at the end: TileKind tileKind = TileKind.SpaceSector, Spaceship? spaceship = null; Clone copies both members.

// SectorViewModel: [JsonIgnore(WhenWritingNull)] public TileKind? TileKind  — null for a space sector
// HexViewModel:    [JsonIgnore(WhenWritingNull)] public Spaceship? Spaceship — null without a ship
```

Website: `enum TileKind { SpaceSector, DeepSpace, Interspace }` and `enum Spaceship { Twilight, Rebellion, TFMars, Eclipse }` at the end of `enums.ts`; `PlanetType` gets `Asteroids, Protoplanet` and `MapShape` gets `LostFleet1P, LostFleet2P, LostFleet3P, LostFleet4P`, appended; `SectorDto.tileKind?: TileKind`, `HexDto.spaceship?: Spaceship`.

- [ ] **Step 1: Make the text copy of the rulebook** (used by later tasks to cite pages): `mkdir -p .rulebook && pdftotext -layout ~/Downloads/GP_Exp_Rule_EN_V1_Web.pdf .rulebook/lost-fleet.txt`, and add `/.rulebook/` to `.gitignore`. If the PDF or `pdftotext` is missing, say so in the report and go on: no step of this task reads it.

- [ ] **Step 2: Write the failing tests**

```csharp
// HexStoredFormatTests.cs
[Fact] public void ASpaceSectorHexIsWrittenAsBefore()
// ToJson(Hex.Create("1", 0, 0, 3, 2, 0, PlanetType.Terra)) contains neither "TileKind" nor "Spaceship"
[Fact] public void AnInterspaceHexWithAShipKeepsBoth()
// a hex created with TileKind.Interspace and Spaceship.Twilight: the JSON holds "TileKind":2 and "Spaceship":0,
// it reads back with both, Clone() keeps both, and IsSpace is false
[Fact] public void AHexStoredBeforeTheExpansionReadsAsASpaceSectorHex()
// FromJson<Hex>("{\"SectorId\":\"1\",\"Index\":3,\"Row\":2,\"Column\":0,\"Buildings\":[]}") has TileKind.SpaceSector, no ship, IsSpace true
```

```csharp
// GameViewsTests.cs: one new test on a recorded base game (as the file's other tests load one)
[Fact] public async Task ABaseGamesMapNamesNoTileKindAndNoShip()
// in the game view of opening-2p: no sector object has the key "tileKind", no hex object the key "spaceship"
```

- [ ] **Step 3: Run to see them fail** — `dotnet build ./Backend/Test/Engine.Test/` fails to compile (`TileKind` does not exist).

- [ ] **Step 4: Implement.** In `BoardViews.Map`: `TileKind` is the first hex's kind unless it is `SpaceSector`; in `BoardViews.Hex`: `Spaceship = hex.Spaceship`.

- [ ] **Step 5: Run** `dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `dotnet test ./Backend/Test/Server.Test/`, `cd Frontend/Web && pnpm check`. Expected: PASS (the stored-members baseline tests included), 0 errors, no recording or snapshot changed.

- [ ] **Step 6: Commit**

```bash
git add .gitignore Backend Frontend/Web/src/lib/dto
git commit -m "feat: a hex knows its tile's kind and its ship, and two new planet types exist" -m "Nothing of it is written for a base game." -m "<co-author line>"
```

---

### Task 2: The Lost Fleet map for 2 players and solo

Follow the `api-contract` skill: both sides of the contract in this task's commit. (The create command gains a refusal; the new-game page says it before the launch.)

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/Board/Map/MapData.json`, `Backend/Libraries/Engine/Logic/Board/Map/MapService.cs`
- Create: `Backend/Libraries/Engine/Logic/Board/Map/LostFleetMapBuilder.cs` (the assembly of the new tiles, so that `MapService.cs` does not grow by it)
- Modify: `Backend/Libraries/Engine/Logic/Board/BoardRandomizer.cs` (`RandomizeMap`), `Backend/Libraries/Engine/Logic/GameManager.cs` (`ValidateCreateGameCommand`)
- Modify: `Backend/Libraries/Engine/Logic/Automa/AutomaSetup.cs`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/MapLayoutTests.cs`, `Backend/Test/Rules.Test/LostFleet/DeepSpaceFacesTests.cs`
- Modify: `Backend/Test/Engine.Test/Logic/Automa/SoloCreationTests.cs`
- Modify: `Frontend/Web/src/routes/new-game/+page.svelte`

**Interfaces:**
- Consumes: Task 1's enums and `Hex` members; `GameOptions.Expansion`; `BoardRandomizer(playerIds, options, setup)`.
- Produces:
  - `MapData.json`: two new shapes, `shapeId` 7 (`LostFleet1P`) and 8 (`LostFleet2P`), each with `usedSectors` `["1","2","3","4","5outlined","6outlined","7outlined"]`, `sectorPositions` (the centre first, then the six outer ones, as in the table above), `centreSector: 0`, `centreCandidates: ["1","2","3","4"]`, `holes` (H1..H6), `notches` (N1..N6, three positions each, in the table's order), `deepSpaceTiles: ["11","12","13","14","15","16"]` and `interspace: { "ships": [...], "asteroids": 2, "protoplanets": 1, "empty": 0 }` (ships as the names of the `Spaceship` enum, read as strings and parsed with `Enum.Parse`: the file's reader does not turn names into enums; solo Eclipse, TFMars, Rebellion; 2 players Eclipse, TFMars, Twilight). The shapes 1 and 2 get `centreSector: 3`. A new top-level list `deepSpaceFaces`: sixteen entries `{ "id": "11a", "planets": [ { "hexIndex": 0, "planetType": 11 }, ... ] }` from the faces table (P = 11, X = 8, A = 10).
  - The map of a game: `MapShape.LostFleet1P` for a solo Lost Fleet game, `LostFleet2P` for a 2-player one; base games as before (the seat count). `Map.ActualPlayerCount` as before.
  - Hexes of the new tiles: a deep-space tile in notch `n` (1..6) is a sector with `SectorId` = its face (`"13b"`), `SectorNumber` = 6 + n, `SectorRotation` = its turn, `TileKind.DeepSpace`, three hexes with `Index` 0..2 = the notch's clockwise positions. An interspace tile in hole `h` (1..6) is a sector with `SectorId` `"I<h>"`, `SectorNumber` = 12 + h, `SectorRotation` 0, `TileKind.Interspace`, one hex with `Index` 0 that holds a ship (`Spaceship`), a planet (`PlanetType.Asteroids` / `Protoplanet`) or nothing. Space sectors keep `SectorNumber` 0..6 (0 the centre).
  - `AutomaSetup.CentreHex(Map map)`: the hex with `Index` 9 of the sector whose number is the shape's `centreSector`; for the shapes 1 and 2 that is the hex at (12, 7), as today. `MapService` exposes what it needs: `public static int CentreSectorOf(MapShape shape)` (it throws `InvalidOperationException` for a shape without one).
  - `GameManager.ValidateCreateGameCommand`: a Lost Fleet game with 2 or 3 invited players is refused with `"The Lost Fleet is playable solo or with 2 players for now."`.
  - The new-game page: with "The Lost Fleet" chosen and more than one invited player, the launch button is disabled and the summary shows, in the style of its "Add at least 1 player" note: `The Lost Fleet is playable solo or with 2 players for now`.

How the map is assembled (LF p.4, p.11): one of the `centreCandidates` at random on position 0, the other six at random on positions 1..6, each sector in a random rotation as today. The check that no two neighbouring hexes hold the same standard planet, and its repair by turning sectors, look at `TileKind.SpaceSector` hexes only, on both sides of every pair (face 16b alone puts two asteroids side by side), and turn space sectors only. When the repair gives up and the sectors are dealt again (the `goto CREATION` path of `CreateMap`), the centre is again one of the `centreCandidates`. Then one tile of `deepSpaceTiles` per notch at random, each on a random side (`a` or `b`) and in a random turn; then the interspace tiles: the ships on every second hole (H1, H3, H5 or H2, H4, H6, drawn at random), in a random order, the other tiles at random on the remaining holes. `MapService.RotateSector` keeps working for space sectors on the new shapes and throws `InvalidOperationException("Only space sectors can be rotated.")` for any other tile.

- [ ] **Step 1: Add the checklist table** `### Map` under "## The Lost Fleet":

```markdown
| Id | Rule | Source | Status |
|----|------|--------|--------|
| LF-MAP-01 | With 2 players the board uses sectors 01 to 07, with 05, 06 and 07 on their outlined side, and one of the sectors 01 to 04, drawn at random, lies in the centre | LF p.4 | tested |
| LF-MAP-02 | The six outer sectors are slid one space along the centre sector, so that each borders it along two spaces; this leaves six holes of one space each around the centre sector | LF p.4 | tested |
| LF-MAP-03 | The six interspace tiles of the player count are placed in the holes at random: with 2 players the Eclipse, the T F Mars and the Twilight, two asteroid tiles and one protoplanet tile | LF p.4; LF p.5; LF art Sectors/Interspace | tested |
| LF-MAP-04 | Spaceship tiles alternate with the other interspace tiles, so that each spaceship is 5 spaces away from each other spaceship | LF p.4 | tested |
| LF-MAP-05 | The deep space sector tiles 11 to 16 are placed in the gaps along the outer edge of the board, each with a random side up | LF p.4 | tested |
| LF-MAP-06 | Each side of a deep space sector tile shows its own planets: protoplanets, asteroids and transdim planets on three spaces | LF art Sectors/DeepSpace | tested |
| LF-MAP-07 | On the assembled board two planets of the same standard type are never directly adjacent | RB p.19; LF p.4 | tested |
| LF-MAP-08 | The solo game uses the 2-player layout with the solo interspace tiles: the Eclipse, the T F Mars and the Rebellion, two asteroid tiles and one protoplanet tile; the Twilight is not used | LF p.11 | tested |
| LF-MAP-09 | In the solo game the board lies so that a straight line of 5 spaces runs along its top | LF p.11 | tested |
| LF-MAP-10 | With 3 players the board uses sectors 01 to 10 without 08, eight interspace tiles and eight deep space sector tiles | LF p.4 | not-implemented |
| LF-MAP-11 | With 4 players the board uses all ten sectors with two of the sectors 01 to 04 in the centre, ten interspace tiles and eight deep space sector tiles | LF p.5 | not-implemented |
| LF-MAP-12 | When the final scoring tile for the most asteroids is in play and fewer than 6 asteroids are on the board, deep space sector tile 16 is turned over | LF p.4 | not-implemented |
```

- [ ] **Step 2: Write the failing tests.** Expected values come from the tables of this plan and from the rulebook, never from `MapData.json` or the engine.

```csharp
// MapLayoutTests.cs — each test creates games with RuleGame.Create (2 players: RuleGame.Create(2, options with
// Expansion.LostFleet)); the solo ones through a CreateGameCommand with Options.Automa set. Helpers in the file:
// Neighbours(Hex, Map) by the rule (row ± 2, column) and (row ± 1, column ± 1); Distance(a, b) = max(|dc|, (|dr| + |dc|) / 2).

[Fact][Trait("Rule", "LF-MAP-01")] public void TwoPlayersUseSectorsOneToSevenWithOneOfTheFirstFourInTheCentre()
// 40 games: the space-sector ids are exactly 1,2,3,4,5outlined,6outlined,7outlined; the sector with SectorNumber 0 is
// one of 1..4; over the games at least two different sectors lie in the centre

[Fact][Trait("Rule", "LF-MAP-02")] public void EachOuterSectorBordersTheCentreAlongTwoSpacesAndSixHolesSurroundIt()
// for each outer sector: exactly 2 hexes of the centre sector have a neighbour in it; exactly 6 interspace hexes,
// each a neighbour of a centre-sector hex; the map has 157 hexes: 133 space-sector, 6 interspace, 18 deep-space

[Fact][Trait("Rule", "LF-MAP-03")] public void TheTwoPlayerInterspaceTilesAreThreeShipsTwoAsteroidsAndAProtoplanet()
// 20 games: ships exactly {Eclipse, TFMars, Twilight}; 2 interspace hexes with Asteroids, 1 with Protoplanet;
// over the games the Eclipse lies on at least two different hexes

[Fact][Trait("Rule", "LF-MAP-04")] public void EverySpaceshipIsFiveSpacesFromEveryOther()
// 20 games: Distance between every two ship hexes is 5

[Fact][Trait("Rule", "LF-MAP-05")] public void TheSixDeepSpaceTilesLieOnTheOuterEdgeWithARandomSide()
// 40 games: the deep-space sector ids are 11,12,13,14,15,16 each once with a side a or b; each tile's three hexes are
// mutually adjacent and touch exactly two different outer space sectors and not the centre sector; over the games
// tile 11 shows both sides, and lies in at least two different places

[Fact][Trait("Rule", "LF-MAP-07")] public void NoTwoNeighbouringSpaceSectorHexesHoldTheSameStandardPlanet()
// 500 maps (new MapService(2, MapShape.LostFleet2P).Map): for every space-sector hex with a planet other than Gaia and
// Transdim, no neighbouring space-sector hex holds the same type; no map creation throws

[Fact][Trait("Rule", "LF-MAP-08")] public void TheSoloGameUsesTheSoloInterspaceTiles()
// 20 solo Lost Fleet games: shape LostFleet1P; ships exactly {Eclipse, TFMars, Rebellion}; 2 asteroids, 1 protoplanet;
// the same 157 positions as a 2-player game

[Fact][Trait("Rule", "LF-MAP-09")] public void TheSoloBoardHasALineOfFiveSpacesAlongItsTop()
// a solo Lost Fleet game: the hexes of column 0 are exactly rows 10, 12, 14, 16, 18

[Fact][Trait("Kind", "Other")] public void ALostFleetGameForThreeOrFourSeatsIsRefusedForNow()
// RuleGame.Create(3, ...) and (4, ...) with Expansion.LostFleet throw; the message contains "solo or with 2 players"

[Fact][Trait("Kind", "Other")] public void ABaseGameKeepsItsMap()
// 2 players, Expansion.None: shape Standard2P, 133 hexes, every hex TileKind.SpaceSector and no ship
```

```csharp
// DeepSpaceFacesTests.cs
[Theory][Trait("Rule", "LF-MAP-06")]
[InlineData("11a", "P", "A", "-")] [InlineData("11b", "-", "A", "-")]
[InlineData("12a", "X", "P", "-")] [InlineData("12b", "A", "-", "-")]
[InlineData("13a", "X", "-", "A")] [InlineData("13b", "-", "-", "A")]
[InlineData("14a", "P", "-", "A")] [InlineData("14b", "-", "-", "A")]
[InlineData("15a", "P", "-", "-")] [InlineData("15b", "P", "-", "A")]
[InlineData("16a", "-", "-", "P")] [InlineData("16b", "A", "-", "A")]
public void ADeepSpaceFaceShowsItsPlanets(string face, string hex0, string hex1, string hex2)
// creates 2-player Lost Fleet games until this face is on the board (at most 400 games, then fail); reads the three
// hexes of its sector; with turn t = SectorRotation the planet of tile hex i is on the hex with Index (i + t) % 3;
// P = Protoplanet, X = Transdim, A = Asteroids, - = no planet
```

```csharp
// SoloCreationTests.cs
[Fact] public async Task TheAutomaPlacesNearestTheCentreSectorsMiddleOnBothMaps()
// a base solo game: AutomaSetup.CentreHex(map) is the hex at (12, 7), as before; a Lost Fleet solo game: it is the hex
// at (13, 7) with Index 9 and SectorNumber 0; in 20 Lost Fleet solo games with a named Automa faction and the person's
// faction dealt at random, creation and the Automa's own setup moves never throw
```

- [ ] **Step 3: Run to see them fail** — `dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~LostFleet.MapLayoutTests|FullyQualifiedName~DeepSpaceFacesTests"`: the Lost Fleet games are still created on the base map (133 hexes), so the layout tests fail.

- [ ] **Step 4: Implement** the data, the builder, the shape choice in `BoardRandomizer.RandomizeMap`, the refusal, and the centre hex.

- [ ] **Step 5: Run** `dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `dotnet test ./Backend/Test/Server.Test/`. then `cd Frontend/Web && pnpm check`. Expected: all PASS, 0 errors. (The recording `opening-2p-lost-fleet` of slice 1 still passes: a replay starts from the game document stored in the recording, base map included. Task 6 records it again on the new map.)

- [ ] **Step 6: Commit**

```bash
git add Backend/Libraries/Engine Backend/Test/Rules.Test Backend/Test/Engine.Test Frontend/Web/src/routes/new-game
git commit -m "feat(engine): the Lost Fleet map for 2 players and the solo game" -m "The sectors slid by one space, six interspace tiles in the holes and six deep space tiles on the edge. A Lost Fleet game for 3 or 4 seats is refused until its layouts exist." -m "<co-author line>"
```

---

### Task 3: A dictated map, and a known Lost Fleet board for the rule tests

Follow the `api-contract` skill: both sides of the contract in this task's commit. The website's side is on purpose nothing: it knows nothing of a dictated setup.

**Files:**
- Modify: `Backend/Libraries/Engine/Commands/DictatedSetup.cs`, `DictatedSetupValidator.cs`
- Modify: `Backend/Libraries/Engine/Logic/Board/BoardRandomizer.cs`, `Backend/Libraries/Engine/Logic/Board/Map/MapService.cs`, `LostFleetMapBuilder.cs`
- Modify: `Backend/Test/Rules.Test/Scenario/Boards.cs`, `Backend/Test/Rules.Test/Scenario/RuleGame.cs`
- Modify: `Backend/Test/Rules.Test/Variants/DictatedSetupTests.cs`, `Backend/Test/Rules.Test/Guard/ScenarioSelfTests.cs`
- Create: `scripts/fixtures/setups/lost-fleet-2p.json`

**Interfaces — produces:**

```csharp
public class DictatedSetup
{
	// ... the lists of slice 1 ...
	/// The whole map of a Lost Fleet game: all five lists of it or no map at all. (The design lets any piece be dictated;
	/// a map dictated in part is not needed by the tests or the robot, and is left out on purpose.)
	public DictatedMap Map { get; set; }
}

public class DictatedMap
{
	/// Seven space sector ids: the centre first, then the outer positions clockwise from the top.
	public string[] Sectors { get; set; }
	/// Seven rotations, 0 to 5, one per sector.
	public int[] SectorRotations { get; set; }
	/// Six deep space faces ("11a".."16b"), one per notch N1..N6.
	public string[] DeepSpace { get; set; }
	/// Six turns, 0 to 2, one per notch.
	public int[] DeepSpaceTurns { get; set; }
	/// Six interspace tiles, one per hole H1..H6: "Twilight", "Rebellion", "TFMars", "Eclipse", "Asteroids", "Protoplanet" or "Empty".
	public string[] Interspace { get; set; }
}
```

Legal (the validator answers the message otherwise): the game is a Lost Fleet game (`A dictated map needs a Lost Fleet game.`); every list present with its length (`A dictated map names exactly {n} {what}.`); the sectors are the shape's seven, each once, the first one of 1 to 4 (`The dictated sectors must be {ids}, with one of 1, 2, 3, 4 in the centre.`); rotations 0..5 and turns 0..2 (`{value} is not a rotation of a sector (0 to 5).` / `... a turn of a deep space tile (0 to 2).`); the faces are the tiles 11 to 16 each once with side a or b (`The dictated deep space tiles must be the tiles 11 to 16, each once, with side a or b.`); the interspace tiles are the set of the game (solo or 2 players) with ships on every second hole (`The dictated interspace tiles must be {set}, with a ship on every second hole.`); and the assembled sectors put no two equal standard planets side by side (`The dictated map puts two {type} planets side by side.`): a dictated map is never repaired.

- `Boards.LostFleet(int players)` in the scenario helper: a fixed `DictatedMap` (2 players, or 1 for the solo set), legal by the rules above; its doc comment draws it. **All seven sectors have rotation 0**: the scenario shortcuts (`SkipSetupWithDefaults`, `Boards.DefaultStartingHexes`) place on hex ids that hold the right planet only in an unrotated sector. Use the sectors `1` (centre), then `2`, `3`, `4`, `5outlined`, `6outlined`, `7outlined` if that arrangement is legal, otherwise the first unrotated arrangement that is. `RuleGame.StartLostFleet(params Race[] racesInTurnOrder)`: a 2-player Lost Fleet game created through `GameManager.CreateGame` with `TurnOrderSelectionMode.Assigned`, `RaceSelectionMode.Random`, the dictated factions in seat order and `Boards.LostFleet(2)`; it is in the initial placement, like `RuleGame.Start`. `scripts/fixtures/setups/lost-fleet-2p.json` holds the same map in the camelCase JSON of the create command (`{"map":{"sectors":[...],...}}`), with `"factions":[6,1]`.

- [ ] **Step 1: Write the failing tests**

```csharp
// DictatedSetupTests.cs (Kind=Other)
[Fact] public void ADictatedMapIsBuiltAsNamed()
// Boards.LostFleet(2) through RuleGame.Create: the sector with SectorNumber k (0..6) has the k-th dictated id and
// rotation; notch n holds the n-th face with its turn; hole h holds the h-th interspace tile (ship, planet or nothing);
// the map equals, hex for hex, the map of a second game created with the same setup

[Theory][MemberData(nameof(IllegalMaps))] public void AnIllegalDictatedMapIsRefusedWithItsReason(string name, Action<DictatedMap> spoil, string reason)
// each case spoils a copy of Boards.LostFleet(2): six sectors ("exactly 7"); sector 5outlined first ("in the centre");
// a sector twice; rotation 6 ("0 to 5"); face "17a" ("tiles 11 to 16"); face 11a and 11b together; turn 3 ("0 to 2");
// two ships on neighbouring holes ("every second hole"); "Rebellion" in a 2-player game; five interspace tiles;
// one list missing ("exactly"); a map in a base game ("needs a Lost Fleet game")

[Fact] public void ADictatedMapWithEqualNeighbouringPlanetsIsRefused()
// rotate one sector of Boards.LostFleet(2) until MapService.FindInvalidHexes would fail (try the 6 rotations of each
// outer sector; fail the test if none does): creation throws with "side by side"

// ScenarioSelfTests.cs (Kind=Helper, as the file's other tests)
[Fact] public void StartLostFleetGivesAKnownBoardInTheInitialPlacement()
// RuleGame.StartLostFleet(Race.Terrans, Race.Xenos): Expansion.LostFleet, shape LostFleet2P, the first player to place
// is Terrans, and two calls give maps that are equal hex for hex
[Fact] public void AKnownLostFleetBoardCanSkipItsSetup()
// RuleGame.StartLostFleet(Race.Terrans, Race.Xenos).SkipSetupWithDefaults() reaches round 1 with both players' two mines placed
```

- [ ] **Step 2: Run to see them fail** (compile error: `DictatedMap` does not exist).
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** `dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"` and `dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`: PASS.
- [ ] **Step 5: Commit**

```bash
git add Backend/Libraries/Engine Backend/Test/Rules.Test scripts/fixtures
git commit -m "feat(engine): a dictated setup can fix the Lost Fleet map" -m "The rule tests get a known Lost Fleet board from it." -m "<co-author line>"
```

---

### Task 4: What the new tiles allow and refuse

Follow the `api-contract` skill: both sides of the contract in this task's commit. (The hexes the views offer change; no website type changes with them.)

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/Board/Map/HexesExtensions.cs` (`Space`, `Colonizable`)
- Modify: `Backend/Libraries/Engine/Logic/FederationRules/FederationFinder.cs` (lines 106 and 165), `Backend/Libraries/Engine/Logic/ActionHandlers/Rounds/PlaceLostPlanetActionHandler.cs` (115), `IvitsPlaceSpaceStationActionHandler.cs` (111), `ColonizePlanetActionHandler.cs` (`Validate`), `Backend/Libraries/Engine/Logic/ActionHandlers/Setup/AdjustSectorsActionHandler.cs`
- Modify: `Backend/Libraries/Engine/Logic/Automa/AutomaChoices.cs` (line 58, and its "sectors" preference near line 168), `Backend/Libraries/Engine/Logic/Entities/Effects/HexColonizedEffect.cs` (or the place that calls it, whichever knows the hex)
- Modify: `Backend/Server/Games/Views/ActivePlayerResolver.cs` (line 365)
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/MapSpacesTests.cs`
- Modify: `Backend/Test/Engine.Test/Logic/Automa/SoloCreationTests.cs` (or a new file beside it, in the same collection)

**Interfaces:**
- Consumes: `Hex.IsSpace`, `Hex.Spaceship`, `Hex.TileKind` (Task 1); `RuleGame.StartLostFleet`, `Boards.LostFleet` (Task 3).
- Produces (behaviour):
  - "Empty space" is `Hex.IsSpace` everywhere it is asked: `HexesExtensions.Space()`, the satellites of a federation (`FederationFinder`), the lost planet, the Ivits' space station (handler and the hexes the server offers). A ship's hex is refused with `"A spaceship is on this space."` where the place was refused for holding a planet before. Empty interspace and deep-space hexes are space like any other.
  - **A ship's hex is not a planet either.** `Colonizable()` is written today as "every hex that is not space": once `Space()` means `IsSpace`, a ship's hex would become colonizable. `Colonizable()` must keep asking for a planet (`h.PlanetType.HasValue`), and `ColonizePlanetActionHandler.Validate` refuses, before anything else reads the planet type, a hex with a ship (`"A spaceship is on this space."`) and a hex without a planet (its existing refusal, or `"There is no planet on this space."` if it has none).
  - **Sectors for scoring.** The base game's count of colonized sectors (`ColonizedSectors`, fed by `HexColonizedEffect`, and the Automa's "sectors" preference in `AutomaChoices`) takes space sectors only: a planet colonized on a deep-space tile (a Gaia-formed transdim planet of 12a or 13a) or the lost planet placed on a deep-space or interspace hex adds no sector (owner's ruling; LF p.13).
  - Until slice 3 asteroids and protoplanets cannot be colonized: `Colonizable()` leaves them out (so no view offers them) and `ColonizePlanetActionHandler.Validate` refuses them first with `"Asteroids and protoplanets cannot be colonized yet."`. The Automa's mine candidates (`AutomaChoices.cs:58`) leave them out. Mark the three places with the same comment: `// Until the new planets are playable (the Lost Fleet's planets slice)`.
  - `AdjustSectorsActionHandler`: an adjustment that names a sector whose hexes are not `TileKind.SpaceSector`, or an unknown sector, is refused in `Validate` with `"Only space sectors can be rotated."` — today the rotation runs in `InitializeImpl`, before `Validate`: the check must come before the rotation, and the refusal must be the engine's usual one (handled false, the message), never an exception.

- [ ] **Step 1: Add the checklist rows** to "### Map":

```markdown
| LF-MAP-13 | The last player may rotate the space sector tiles before factions are chosen, but not the deep space sector tiles or the interspace tiles | LF p.4 | tested |
| LF-MAP-14 | A space with a spaceship is not empty space: no satellite, no lost planet and no space station can be placed on it | LF p.10 | tested |
| LF-MAP-15 | The empty spaces of deep space sector tiles are empty space like any other | LF p.10 | tested |
| LF-MAP-16 | A blank interspace tile is empty space like any other | LF p.10 | not-implemented |
| LF-MAP-17 | The base game's tiles that count sectors count space sectors only: a planet on a deep space sector tile or on an interspace tile adds no sector to them | LF p.13; LF p.14 | tested |
```

Check the two page numbers against `.rulebook/lost-fleet.txt` (search "satellite") and correct them if the text is on another page.

- [ ] **Step 2: Write the failing tests** (`MapSpacesTests.cs`; games from `RuleGame.StartLostFleet`, positions arranged with the scenario shortcuts `SkipSetupWithDefaults`, `Edit`, `PlaceBuilding`, as the federation and lost-planet tests of `Rules.Test/Federations` and `Research/LostPlanetTests.cs` arrange theirs):

```csharp
[Fact][Trait("Rule", "LF-MAP-13")] public void TheLastPlayerRotatesSpaceSectorsOnly()
// a 2-player Lost Fleet game with RotateSectorsInSetup (StartWithoutRaces is on the introductory board: create this one
// through RuleGame.Create with Boards.LostFleet(2) and FactionSelectionMode.TurnOrder): an AdjustSectorsAction turning
// an outer space sector by a rotation that keeps the map valid is accepted and the sector's hexes changed; one naming
// a deep-space face, and one naming "I1", are refused cleanly with "Only space sectors"

[Fact][Trait("Rule", "LF-MAP-14")] public void NoSatelliteGoesOnASpaceshipsSpace()
// a federation whose only connection runs over a ship's hex: the FormFederationAction naming that hex as a satellite is
// refused cleanly with "spaceship"

[Fact][Trait("Rule", "LF-MAP-14")] public void TheLostPlanetAndTheSpaceStationDoNotGoOnASpaceshipsSpace()
// a player owed the lost planet, with the ship's hex in range: PlaceLostPlanetAction on it is refused cleanly; the Ivits
// with their institute's action: IvitsPlaceSpaceStationAction on it is refused cleanly; both messages contain "spaceship"

[Fact][Trait("Rule", "LF-MAP-14")] public void NoMineGoesOnASpaceshipsSpace()
// a ColonizePlanetAction on a ship's hex in range: refused cleanly (Refusal.Clean, no exception) with "spaceship";
// new MapService(map).GetHexesColonizableBy(player) holds no hex with a ship

[Fact][Trait("Rule", "LF-MAP-15")] public void AnEmptyDeepSpaceSpaceTakesASatellite()
// a federation connected over an empty deep-space hex is formed

[Fact][Trait("Rule", "LF-MAP-17")] public void APlanetOnADeepSpaceTileAddsNoSector()
// a player's ColonizedSectors before and after colonizing a Gaia-formed transdim planet of a deep-space tile (arrange
// it with Edit/EditGame: the Gaiaformer's planet turned, as Gaia/ tests arrange theirs) are the same list; after
// colonizing a planet of a space sector the player had none in, the list is one longer. The same for the lost planet
// placed on an empty deep-space hex.

[Fact][Trait("Kind", "Other")] public void AsteroidsAndProtoplanetsCannotBeColonizedYet()
// a ColonizePlanetAction on an asteroid hex and on a protoplanet hex in range: refused cleanly with "cannot be colonized yet";
// new MapService(map).GetHexesColonizableBy(player) holds neither
```

```csharp
// Engine.Test, collection SoloCreationCollection
[Fact] public async Task TheAutomaPlaysARoundOnTheLostFleetMap()
// 20 solo Lost Fleet games (each of the 7 Automa factions at least twice, the person's faction dealt at random): the
// person places their mines on the first hexes offered, takes the first booster, then passes every turn until round 2
// begins; no call throws, and no mine of the Automa stands on an Asteroids or Protoplanet hex
// (drive the game as the file's other whole-game tests do; if none does, as AutomaTests of Server.Test drives it)
```

- [ ] **Step 3: Run to see them fail**, then **Step 4: implement**, then **Step 5: run** `dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `dotnet test ./Backend/Test/Server.Test/` (all pass).

- [ ] **Step 6: Commit**

```bash
git add Backend
git commit -m "feat(engine): a spaceship's space is not empty space, and only space sectors turn" -m "Asteroids and protoplanets lie on the map but cannot be colonized until their slice; the Automa leaves them out." -m "<co-author line>"
```

---

### Task 5: The website draws the map from the coordinates

**Files:**
- Modify: `Frontend/Web/src/lib/game-page/game-board/map/Map.svelte`, `Sector.svelte`, `hex/Hex.svelte`, `shape-utils.ts`
- Modify: the workflow that rotates sectors in `Frontend/Web/src/lib/game-page/workflows/` (find it with `rg -l "AdjustSectors" Frontend/Web/src`) and whatever lists the sectors it offers
- Create: `scripts/hex-position-proof.mjs`

**Interfaces:**
- Consumes: `SectorDto.tileKind?`, `HexDto.spaceship?`, `MapShape.LostFleet1P/2P`, `MapDto.rows/columns` (the largest row and column), every hex's `row`/`column`, every sector's `row`/`column` (its smallest) and `rotation`.
- Produces: the picture of every tile at its place for every shape; the rule the robot relies on: every hex of the map is still one `Hex` component with the same clickable polygon and the same `animKey.hex(hex.id)` target.

What to build:

- **A hex's place inside its tile** comes from its coordinates, not from its index: `left = (hex.column − sector.column) × (hexWidth + hexSide) / 2`, `top = (hex.row − sector.row) × hexHeight / 2`. For a 19-hex sector this is exactly what the index table of `Hex.svelte` gives today; the table goes. **Proof, kept in the repository:** `scripts/hex-position-proof.mjs` holds a copy of today's `getRowAndColumn`/`getX`/`getY` (taken from `git show HEAD:Frontend/Web/src/lib/game-page/game-board/map/hex/Hex.svelte`) and the new formula, runs both for the 19 indices of a sector at widths 40, 57.3 and 100 with the sector's hex positions of `MapData.json`, and exits 1 on a difference above 0.001 px; it prints `hex-position-proof: 57 positions equal`.
- **A tile's box** comes from its hexes: width `(maxColumn − minColumn) × (hexWidth + hexSide) / 2 + hexWidth`, height `(maxRow − minRow) × hexHeight / 2 + hexHeight`; for 19 hexes that is today's `tileWidth`/`tileHeight` (the proof script checks these two numbers too).
- **A tile's place on the map.** The base shapes (1 to 4) keep their code exactly as it is: their offsets between tiles and their sizes stay. (A deliberate departure from the design, which wanted one formula for every shape: the base maps have small gaps between their tiles that no formula over the coordinates gives, and keeping their code makes a base page identical by construction.) The shapes `LostFleet1P` and `LostFleet2P`: no gaps between tiles; `top = sector.row × hexHeight / 2`, `left = sector.column × (hexWidth + hexSide) / 2`; the hex height is `mapHeight / ((map.rows + 2) / 2)` and the map's width `map.columns × (hexWidth + hexSide) / 2 + hexWidth`. A shape that is neither throws as today.
- **A tile's picture.** Space sector: as today (`Sectors/{id}.webp`, turned `−rotation × 60°`). Interspace: `Sectors/Interspace/{name}.webp` with name `Twilight`, `Rebellion`, `TFMars`, `Eclipse` for the hex's ship, else `Asteroids` or `Protoplanet` for its planet type, else `Empty`; no rotation. Deep space: `Sectors/DeepSpace/{id}.webp`. The picture shows a tile whose single hex is on the left; a notch has either that form (one hex in its smallest column) or the opposite one (two hexes in its smallest column). The picture is drawn at the size of its own form (width 1.75 × hexWidth, height 2 × hexHeight), placed so that the centre of gravity of its three hexes (at 4/7 of its width, half its height) lies on the centre of gravity of the notch's three hex centres, and turned clockwise about that point by `rotation × 120°`, plus `60°` when the notch has the opposite form. The tile's box does not clip it (`overflow: visible` for this kind).
- **Rotating sectors** (the setup step of the last player): only sectors without a `tileKind` (space sectors) are offered and sent.

- [ ] **Step 1:** Write `scripts/hex-position-proof.mjs` against today's code first (old formula against itself must print the line), then against the new formula once written.
- [ ] **Step 2:** Implement the points above.
- [ ] **Step 3:** Run `node scripts/hex-position-proof.mjs` (prints `hex-position-proof: 57 positions equal`, exit 0) and `cd Frontend/Web && pnpm check && pnpm build` (0 errors).
- [ ] **Step 4:** Look at it. Start this checkout's API and website on the second pair of ports as `.claude/skills/local-dev/SKILL.md` ("Recordings and the walk") describes, create a 2-player Lost Fleet game with the robot (`WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-2p.json STEPS=2 pnpm walk` with the two port variables; it may stop later at its live checks, which fail on `main` too), take a screenshot of the game page with Playwright at 1600×1000 into `.walk/lost-fleet-map.png` and read it: the 7 sectors, the 6 single tiles and the 6 three-hex tiles are all there, nothing overlaps, every deep-space picture's planets lie on the hexes the faces table gives for the fixture's faces and turns, and the ships are on every second hole. Do the same for a base game (`STEPS=2 pnpm walk`) into `.walk/base-map.png`: it looks as before. Stop what you started. If the apps cannot be started, say exactly what was not looked at.
- [ ] **Step 5: Commit**

```bash
git add Frontend/Web/src scripts/hex-position-proof.mjs
git commit -m "feat(web): the map is drawn from the coordinates, with deep space and interspace tiles" -m "Base maps are placed by the same numbers as before: scripts/hex-position-proof.mjs compares the old and the new placing of a sector's hexes." -m "<co-author line>"
```

---

### Task 6: The robot plays a solo game, and the Lost Fleet games are recorded on the new map

**Files:**
- Create: `scripts/walk/solo.mjs`; Modify: `package.json` (script `walk:solo`), `scripts/walk/common.mjs` only if a helper must be shared
- Modify: `.claude/skills/local-dev/SKILL.md` ("Recordings and the walk")
- Replace: `Backend/Test/Server.Test/Recordings/opening-2p-lost-fleet.jsonl.gz` and its folders under `Backend/Test/Server.Test/Snapshots/GameListsTests/`
- Create: `Backend/Test/Server.Test/Recordings/opening-solo-lost-fleet.jsonl.gz` and its snapshot folders

**Interfaces:**
- Consumes: the new-game page (checkbox "Play solo against the Automa", radio "The Lost Fleet", radio "Random" for the faction), the walk's helpers (`01-signin.mjs`, `02-profile.mjs`, `common.mjs`; `06-round.mjs` shows how a turn is read from the status bar and played).
- Produces: `pnpm walk:solo` (`node scripts/walk/solo.mjs`): signs one player in, creates a solo game on the form (Automa faction Random, difficulty as preset, factions Random, "The Lost Fleet" when `WALK_EXPANSION=lost-fleet`), then plays the person's turns: the setup (mines, booster) and `STEPS` turns of the rounds (default 8), choosing as `06-round.mjs` chooses; after each of its moves it waits until the status bar gives the turn back to the person or the game has ended (the server plays the Automa). It checks: the game read back from the API has the Automa as second player, `expansion === 1` and map shape 7 when asked for the expansion (shape 2 and no `expansion` otherwise); no page error. It prints `walk:solo: <n> steps` and `walk:solo: game <id>`, writes the id to `.walk/game-id.txt`, obeys `WALK_API_URL`/`WALK_APP_URL` and the walk's time limit, and exits 1 on a failure. With `WALK_FULL=1` it plays on until the game is over (at most 400 turns) and prints `walk:solo: ENDED` with the scores.

- [ ] **Step 1:** Write `solo.mjs` and the `package.json` script; document both runs in `local-dev`.
- [ ] **Step 2:** Start this checkout's apps on the second pair of ports (`local-dev`, "Recordings and the walk"; never touch the other checkout's apps or the shared database).
- [ ] **Step 3:** Run, each with the two port variables in front:

```bash
pnpm walk:solo                                   # a base solo game: must print walk:solo: 8 steps
WALK_EXPANSION=lost-fleet pnpm walk:solo          # prints walk:solo: 8 steps and the game id A
WALK_EXPANSION=lost-fleet WALK_FULL=1 pnpm walk:solo   # a whole solo Lost Fleet game: prints walk:solo: ENDED
WALK_EXPANSION=lost-fleet pnpm walk               # the 2-player opening; its 12 steps must pass; game id B from .walk/game-id.txt
```

The 2-player walk's live checks fail on `main` too (known, reported to the owner): its 12 steps of the opening are what counts here. A failure anywhere else is a finding: fix it when it is in the robot's scripts, report it when it is in the website or the server.

- [ ] **Step 4:** Replace and add the recordings: delete `Backend/Test/Server.Test/Recordings/opening-2p-lost-fleet.jsonl.gz` and the folders `Backend/Test/Server.Test/Snapshots/GameListsTests/opening-2p-lost-fleet line */`; `pnpm recording:add <B> opening-2p-lost-fleet`; `pnpm recording:add <A> opening-solo-lost-fleet`; write the snapshots of the two (`UPDATE_SNAPSHOTS=1 dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~GameListsTests"`, which ends in a failure by design), then `git status --short Backend/Test/Server.Test`: only files of these two recordings may be listed. Then `dotnet test ./Backend/Test/Server.Test/`: every case passes.
- [ ] **Step 5:** Stop what you started; ports free.
- [ ] **Step 6: Commit**

```bash
git add scripts package.json .claude/skills/local-dev/SKILL.md Backend/Test/Server.Test
git commit -m "test: the browser robot plays a solo game, and the Lost Fleet games are recorded on the new map" -m "<co-author line>"
```

If the apps cannot be started: commit Step 1 only, and report that the recordings are owed (the old `opening-2p-lost-fleet` then stays, on the base map).

---

### Task 7: The checks CI runs

- [ ] **Step 1:** `pnpm rules:coverage`: it exits 1 as before this plan; compare its uncovered members with a run on an export of the start commit `94d25ae` (`git archive` into a scratch folder, as Task 10 of slice 1 did). No member of `Logic/Board/Map/`, `Logic/Automa/AutomaSetup.cs` or `Commands/` may be new in the list. A new one gets a rule test, or a row in `COVERAGE-EXCEPTIONS.md` (`not a rule` or `dead`) with its reason; commit that before the next step.
- [ ] **Step 2:** With a clean tree, run the `local-ci` skill on the sides the diff selects, with base `94d25ae` (backend and frontend; no `supabase/**` change). It is the last thing run.
- [ ] **Step 3:** Report the `local-ci` table, the coverage comparison, what the robot ran and what it did not.
