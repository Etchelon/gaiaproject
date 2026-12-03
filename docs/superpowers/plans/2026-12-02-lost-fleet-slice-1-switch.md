# The Lost Fleet, slice 1: the switch — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A game can be created as a base game or as a Lost Fleet game; the choice is stored, shown and offered on the website, every draw of a component goes through one catalog, and a development server accepts a dictated setup. No rule changes: a Lost Fleet game still plays as a base game.

**Architecture:** `GameOptions.Expansion` is the switch (enum, 0 for a base game, left out of a base game's document). `GameCatalog` answers "which members of this component enum are in play" from an attribute on the enum members, and replaces every `Enum.GetValues` on a component enum in the Engine and the Server. `CreateGameCommand.Setup` carries a dictated setup that the randomizer follows; the server accepts it in Development only.

**Tech Stack:** C# / .NET 11 (Engine, Server, xunit), Supabase (one migration), SvelteKit 5 + valibot (`Frontend/Web`), Playwright scripts (`scripts/walk`, `scripts/web-play.mjs`).

**Spec:** `docs/superpowers/specs/2026-12-02-lost-fleet-expansion-design.md` — sections "The switch", "Constraints", "A dictated setup, in development only", "Tests and the robot", row 1 of "Slices".

**Branch:** `feat/lost-fleet-switch`, cut from `docs/lost-fleet-design` (which holds the design and, under it, the pictures). Start commit: `68ea243`. Its pull request will target `epic/implement-lost-fleet`, never `main`. The `dev-flow` skill still names `develop/upgrade`: that branch is retired, ignore those lines. Nothing is pushed and no pull request is opened by this plan: the owner asks for that. The spec asks each plan's first task for a text copy of the expansion's rulebook: this slice cites no page of it, so no task makes one.

## Global Constraints

- Enums are stored and sent as numbers and `Frontend/Web/src/lib/dto/enums.ts` mirrors them by order: new members are appended, never inserted; a new enum goes at the end of `enums.ts`.
- **Nothing new is written for a base game.** Every member this plan adds to a stored class or to a view model is nullable, or an enum whose base value is 0, and carries `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]` (`WhenWritingDefault` for such an enum). On the website the matching member is optional (`?:`). Each new stored member is copied in its class's `Clone()`.
- The base rule tests (`Backend/Test/Rules.Test`), the recordings and the snapshots of `Backend/Test/Server.Test` stay green and are not edited. A task that finds it must touch one stops and reports.
- No new route. A new view member is assigned in `Backend/Server/Games/Views`.
- A task that touches a view model, an enum the website reads, a C# model mapped to a table or the Supabase schema follows the `api-contract` skill: both sides in that task's commit.
- **The local database is shared with the owner's other checkout, whose API (port 5080) and website (port 3000) are running.** Never run `pnpm supabase:reset` or `supabase db reset`, never stop the stack, never kill a process this session did not start. A migration is applied with `pnpm exec supabase migration up` only.
- A task's own check is the narrow command its steps name. Nobody runs the `local-ci` skill before the last task.
- Every commit is made on `feat/lost-fleet-switch`, and its message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (the commit commands below write it as `<co-author line>`); with no such notice, `Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>`. Commits are signed by the repository's configuration: never pass `--no-gpg-sign`.
- Shell commands run from the repository root unless a step says otherwise; each `cd` is written in the command.
- C# files use tabs, file-scoped or block namespaces as the neighbouring files do. Comments say why, in plain English, like the code around them.

## Review Focus

1. A game stored before this change (its `Options` has no `Expansion`) reads as a base game and is written back without the member. Test in Task 2.
2. A create command whose `expansion` is not a number of the enum (7, or the text "lost") creates no game. Tests in Tasks 2 and 5.
3. A dictated list of the right length that names a number outside the enum (99) or the same piece twice is refused with a message, never an index or cast error from the randomizer. Test in Task 7.
4. A create command that carries any `setup` object, even an empty one, is refused outside Development, and the same command without it is accepted there. Test in Task 8.
5. A row of `games` saved for a game whose document has no `Options` gets `'none'` in the new column instead of a null-reference error. Test in Task 4.

---

### Task 1: The baseline of the stored document

Written before anything else changes, so that the list is what `main` writes today.

**Files:**
- Modify: `Backend/Test/Engine.Test/DataAccess/StoredFormatGraphTests.cs` (make `StoredTypes` and the member type it yields `internal`; no other change)
- Create: `Backend/Test/Engine.Test/DataAccess/StoredMembersBaselineTests.cs`
- Create: `Backend/Test/Engine.Test/DataAccess/StoredMembers.baseline.txt`
- Modify: `Backend/Test/Engine.Test/Engine.Test.csproj` (copy the baseline to the output directory, as `Rules.Test.csproj` copies `CHECKLIST.md`)

**Interfaces:**
- Consumes: `StoredFormatGraphTests.StoredTypes.All` and `.Members(Type)` (every class a game document stores, and its stored members); `SoloStore` (`Backend/Test/Engine.Test/Logic/Automa/SoloStore.cs`).
- Produces: the baseline file, one line per stored member, `<type full name>.<member name>`, sorted with `StringComparer.Ordinal`; a member counts unless it carries a `[JsonIgnore]` whose condition is `Always`. Later tasks and later slices never add a line to it.

- [ ] **Step 1: Write the three tests**

```csharp
// StoredMembersBaselineTests.cs — class StoredMembersBaselineTests, in the collection SoloCreationCollection.Name
// (it creates a game, like SoloCreationTests, and silences the console the same way)

[Fact]
public void AMemberAddedSinceTheBaselineIsLeftOutWhenEmpty()
{
	// every current "<type>.<member>" that is not a baseline line must carry
	// [JsonIgnore(Condition = WhenWritingNull)] or [JsonIgnore(Condition = WhenWritingDefault)]
	Assert.True(offenders.Count == 0, "written for every game, so for base games too: " + string.Join(", ", offenders));
}

[Fact]
public void NoBaselineMemberIsGone()
{
	// every baseline line is still a stored member
	Assert.True(gone.Count == 0, "no longer stored: " + string.Join(", ", gone));
}

[Fact]
public async Task ABaseGameWritesOnlyBaselineMembers()
{
	// a solo base game: SoloStore.Solo(null, AutomaDifficulty.Automa, RaceSelectionMode.Random), created with
	// store.Manager.CreateGame(command, SoloStore.PersonId); its text is store.StoredJson(game.Id)
	// every object key found anywhere in that JSON is "$type" or the member name of a baseline line
	Assert.True(unknown.Count == 0, "keys a base game writes that the baseline does not know: " + string.Join(", ", unknown));
}
```

With the environment variable `UPDATE_STORED_MEMBERS=1` the first test writes the current list to the source file (its path from `[CallerFilePath]`) and then fails with "the baseline was written, nothing was checked", the way `UPDATE_SNAPSHOTS` works in `Server.Test/SnapshotTests.cs`.

- [ ] **Step 2: Write the baseline and read it**

Run: `UPDATE_STORED_MEMBERS=1 dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~AMemberAddedSinceTheBaselineIsLeftOutWhenEmpty"`
Expected: one failure saying the baseline was written. The file holds lines such as `GaiaProject.Engine.Model.GameOptions.GameName`; it holds `GaiaProject.Engine.Model.GameOptions.Automa` and no line ending in `.Expansion`.

- [ ] **Step 3: Run the tests**

Run: `dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~StoredMembersBaselineTests|FullyQualifiedName~StoredFormatGraphTests"`
Expected: PASS.

- [ ] **Step 4: Prove the guard bites**

Add `public int Probe { get; set; }` to `Backend/Libraries/Engine/Model/GameOptions.cs`, run Step 3's command, see `AMemberAddedSinceTheBaselineIsLeftOutWhenEmpty` fail naming `GameOptions.Probe`, remove the line, run again, see PASS. `git diff --stat Backend/Libraries` prints nothing.

- [ ] **Step 5: Commit**

```bash
git add Backend/Test/Engine.Test
git commit -m "test(engine): a baseline of the members a game document stores" -m "A member added later must be left out of the document when empty, so that a base game is stored as it is today." -m "<co-author line>"
```

---

### Task 2: The switch in the engine

Follow the `api-contract` skill: both sides of the contract in this task's commit. (The option is part of the body of `POST api/GaiaProject/CreateGame`.)

**Files:**
- Create: `Backend/Libraries/Engine/Enums/Expansion.cs`
- Modify: `Backend/Libraries/Engine/Model/GameOptions.cs`
- Modify: `Backend/Libraries/Engine/Logic/GameManager.cs` (`ValidateCreateGameCommand`, line 167)
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md` (new part at the end)
- Create: `Backend/Test/Rules.Test/LostFleet/GameOptionTests.cs`
- Create: `Backend/Test/Engine.Test/DataAccess/GameOptionsStoredFormatTests.cs`
- Modify: `Frontend/Web/src/lib/dto/enums.ts` (new enum at the end), `Frontend/Web/src/lib/dto/interfaces.ts` (`GameOptions`)

**Interfaces:**
- Produces: `enum GaiaProject.Engine.Enums.Expansion { None = 0, LostFleet = 1 }`; `GameOptions.Expansion` (`Expansion`, default `None`, `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]`, copied in `Clone()`). `CreateGame` throws for a value that is not a member, with the message part "Unknown expansion.". On the website: `export enum Expansion { None, LostFleet }` at the end of `enums.ts`, and `expansion?: Expansion` on the `GameOptions` interface (the one `CreateGameCommand` uses).

- [ ] **Step 1: Add the checklist part**

At the end of `CHECKLIST.md`:

```markdown
## The Lost Fleet

Sources: `LF p.N` is the rulebook of the expansion (English, v1.0, 2024); `LF art <path>` is the picture of a component, under `Frontend/Web/static/assets/Resources`. The rest is as above.

### Game option

| Id | Rule | Source | Status |
|----|------|--------|--------|
| LF-OPT-01 | A game is created either as a base game or with The Lost Fleet; a game that says nothing is a base game, and the choice stays with the game | game option | tested |
```

- [ ] **Step 2: Write the failing tests**

```csharp
// Rules.Test/LostFleet/GameOptionTests.cs, namespace Rules.Test.LostFleet
[Fact]
[Trait("Rule", "LF-OPT-01")]
public void AGameIsABaseGameUnlessTheLostFleetIsChosen()
{
	// game option: created with nothing said, a game is a base game
	var said = RuleGame.Create(2, new GameOptions { GameName = "Lost Fleet", Expansion = Expansion.LostFleet });
	var unsaid = RuleGame.Create(2, new GameOptions { GameName = "Base" });

	said.Expect("expansion of the game created with it", Expansion.LostFleet, said.Game.Options.Expansion);
	unsaid.Expect("expansion of the game created without it", Expansion.None, unsaid.Game.Options.Expansion);
}

[Fact]
[Trait("Rule", "LF-OPT-01")]
public void TheChoiceStaysWithTheGameAfterAMove()
{
	// StartWithoutRaces(2, options with Expansion.LostFleet, FactionSelectionMode TurnOrder); the first player picks
	// Terrans with a SelectRaceAction (as Variants/RaceSelectionTests.cs does)
	g.Expect("expansion after a move", Expansion.LostFleet, g.Game.Options.Expansion);
}

[Fact]
[Trait("Rule", "LF-OPT-01")]
public void AnUnknownExpansionCannotBeCreated()
{
	var ex = Assert.ThrowsAny<Exception>(() => RuleGame.Create(2, new GameOptions { GameName = "x", Expansion = (Expansion)7 }));
	Assert.Contains("Unknown expansion.", ex.Message);
}
```

```csharp
// Engine.Test/DataAccess/GameOptionsStoredFormatTests.cs
[Fact] public void ABaseGamesOptionsAreWrittenWithoutTheExpansion()
// GameDocumentSerializer.ToJson(new GameOptions { GameName = "g" }) does not contain "Expansion"
[Fact] public void ALostFleetGamesOptionsAreWrittenWithIt()
// ... { Expansion = Expansion.LostFleet } contains "\"Expansion\":1" and reads back as Expansion.LostFleet
[Fact] public void OptionsStoredBeforeTheSwitchReadAsABaseGame()
// FromJson<GameOptions>(ToJson(base options)) has Expansion.None, and writing that again gives the same text
```

- [ ] **Step 3: Run them to see them fail**

Run: `dotnet build ./Backend/Test/Rules.Test/`
Expected: FAIL to compile, `Expansion` does not exist.

- [ ] **Step 4: Implement** the enum (in the style of `Enums/MapShape.cs`, without a `ToDescription`), the option member with its attribute and its line in `Clone()`, and in `ValidateCreateGameCommand`: `command.Options` not null and `!Enum.IsDefined(command.Options.Expansion)` gives `valid = false`, `errorMessage = "Unknown expansion."`.

- [ ] **Step 5: Run the tests**

Run: `cd Frontend/Web && pnpm check` (0 errors), `dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~LostFleet|FullyQualifiedName~Guard"` and `dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~GameOptionsStoredFormatTests|FullyQualifiedName~StoredMembersBaselineTests|FullyQualifiedName~StoredFormatGraphTests"`
Expected: PASS (the guard `ChecklistAndTestsAgree` included; the baseline tests pass because the new member is left out when 0).

- [ ] **Step 6: Commit**

```bash
git add Backend/Libraries/Engine Backend/Test/Rules.Test Backend/Test/Engine.Test Frontend/Web/src/lib/dto
git commit -m "feat(engine): a game is a base game or a Lost Fleet game" -m "GameOptions.Expansion, 0 for a base game and then left out of the stored document." -m "<co-author line>"
```

---

### Task 3: The catalog, and every draw through it

**Files:**
- Create: `Backend/Libraries/Engine/Logic/Catalog/ComponentSet.cs` (the enum and `ComponentSetAttribute`)
- Create: `Backend/Libraries/Engine/Logic/Catalog/GameCatalog.cs`
- Modify: `Backend/Libraries/Engine/Logic/Board/BoardRandomizer.cs`
- Modify: `Backend/Libraries/Engine/Logic/Utils/RaceUtils.cs:20` (`RandomizeRaces`)
- Modify: `Backend/Libraries/Engine/Logic/Utils/Factory.cs:43`
- Modify: `Backend/Libraries/Engine/Logic/GameManager.cs` (lines 260, 272, 276, 319)
- Modify: `Backend/Libraries/Engine/Logic/ActionHandlers/Setup/SelectRaceActionHandler.cs` (`Validate`)
- Modify: `Backend/Server/Games/Views/ActivePlayerResolver.cs` (lines 474 and 643)
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md` (one row)
- Create: `Backend/Test/Rules.Test/Guard/CatalogGuardTests.cs`
- Create: `Backend/Test/Rules.Test/LostFleet/CatalogTests.cs`
- Modify: `Backend/Test/Engine.Test/Logic/Utils/RaceUtilsTests.cs`

**Interfaces:**
- Consumes: `Expansion`, `GameOptions.Expansion` (Task 2).
- Produces, namespace `GaiaProject.Engine.Logic.Catalog`:

```csharp
public enum ComponentSet { Base, BaseOnly, LostFleet, LostFleetShips }

[AttributeUsage(AttributeTargets.Field)]
public sealed class ComponentSetAttribute : Attribute
{
	public ComponentSet Set { get; }
	public ComponentSetAttribute(ComponentSet set)
}

public static class GameCatalog
{
	/// The members a general draw is made from, in the order of the enum. A member without the attribute is Base.
	/// A base game: Base and BaseOnly. A Lost Fleet game: Base and LostFleet. LostFleetShips is never in a general draw.
	public static IReadOnlyList<T> InPlay<T>(Expansion expansion) where T : struct, Enum
	public static bool IsInPlay<T>(Expansion expansion, T member) where T : struct, Enum
	/// InPlay<Race> without Race.None
	public static IReadOnlyList<Race> Factions(Expansion expansion)
}
```

- `BoardRandomizer(IEnumerable<string> playerIds, GameOptions options)` replaces the old constructor: the game is solo when `options.Automa != null`; the parameter `useCustomMap` goes (nothing passes it). **The map shape still comes from the number of seats, the Automa included (`(MapShape)` of that count), exactly as today: `options.MapShape` stays unread**, because the website sends a value there that the engine has always ignored.
- `RaceUtils.RandomizeRaces(int nPlayers, Expansion expansion)`: one faction per colour, the colours and the faction of each drawn at random among `GameCatalog.Factions(expansion)` grouped by `RaceUtils.GetColor`.

The nine component enums: `Race`, `RoundScoringTileType`, `FinalScoringTileType`, `StandardTechnologyTileType`, `AdvancedTechnologyTileType`, `RoundBoosterType`, `FederationTokenType`, `PowerActionType`, `QicActionType`. In this task none of their members gets the attribute. `ResearchTrackType` is not a component: its `Enum.GetValues` stay. `AutomaFactions.All` is a hand-written list of seven cards and stays as it is. `BidForRaceActionHandler` needs no change: it already refuses a faction that is not among the auction's factions, and those now come from the catalog.

- [ ] **Step 1: Add the checklist row** under "### Game option":

```markdown
| LF-OPT-02 | A base game is set up from the components of the base game only, and a faction that is not in the game's set cannot be chosen | game option | tested |
```

- [ ] **Step 2: Write the failing tests**

```csharp
// Rules.Test/LostFleet/CatalogTests.cs
[Theory]
[Trait("Rule", "LF-OPT-02")]
[InlineData(typeof(Race), 15)]                        // 14 factions and None (RB p.2)
[InlineData(typeof(RoundScoringTileType), 10)]        // RB p.5
[InlineData(typeof(FinalScoringTileType), 6)]         // RB p.5
[InlineData(typeof(StandardTechnologyTileType), 9)]   // RB p.4
[InlineData(typeof(AdvancedTechnologyTileType), 15)]  // RB p.4
[InlineData(typeof(RoundBoosterType), 10)]            // RB p.5
[InlineData(typeof(FederationTokenType), 7)]          // six types and the Gleens' one (RB p.2)
[InlineData(typeof(PowerActionType), 7)]              // research board
[InlineData(typeof(QicActionType), 3)]                // research board
public void ABaseGameIsSetUpFromTheBaseComponents(Type component, int expected)
// the count of GameCatalog.InPlay<component>(Expansion.None), called through reflection (MakeGenericMethod)

[Fact]
[Trait("Rule", "LF-OPT-02")]
public void ABaseGameOffersTheFourteenFactions()
// GameCatalog.Factions(Expansion.None): 14 members, no Race.None, 7 colours by RaceUtils.GetColor, 2 factions each

[Fact]
[Trait("Rule", "LF-OPT-02")]
public void AFactionOutsideTheGamesSetCannotBeChosen()
// StartWithoutRaces(2, TurnOrder options); g.RefusesAs("P1", new SelectRaceAction { Race = (Race)99 }, "not part of this game")
// and the same for Race.None; Refusal.Clean is true for both
```

```csharp
// Rules.Test/Guard/CatalogGuardTests.cs
private enum Sample
{
	Plain,
	[ComponentSet(ComponentSet.BaseOnly)] OnlyBase,
	[ComponentSet(ComponentSet.LostFleet)] Fleet,
	[ComponentSet(ComponentSet.LostFleetShips)] Ships,
}

[Fact]
[Trait("Kind", "Guard")]
public void TheCatalogSortsMembersIntoTheirSets()
{
	Assert.Equal(new[] { Sample.Plain, Sample.OnlyBase }, GameCatalog.InPlay<Sample>(Expansion.None));
	Assert.Equal(new[] { Sample.Plain, Sample.Fleet }, GameCatalog.InPlay<Sample>(Expansion.LostFleet));
	Assert.False(GameCatalog.IsInPlay(Expansion.None, Sample.Fleet));
	Assert.False(GameCatalog.IsInPlay(Expansion.LostFleet, Sample.OnlyBase));
	Assert.False(GameCatalog.IsInPlay(Expansion.LostFleet, Sample.Ships));
	Assert.False(GameCatalog.IsInPlay(Expansion.None, (Sample)99));
}

[Fact]
[Trait("Kind", "Guard")]
public void NoComponentEnumIsListedOutsideTheCatalog()
{
	// every *.cs under Backend/Libraries/Engine and Backend/Server (found by walking up from AppContext.BaseDirectory
	// to the folder that holds Backend/Backend.sln), without /bin/, /obj/ and Logic/Catalog/, has no match of
	//   Enum\.GetValues\s*(<|\(\s*typeof\s*\(\s*)(Race|RoundScoringTileType|FinalScoringTileType|StandardTechnologyTileType|AdvancedTechnologyTileType|RoundBoosterType|FederationTokenType|PowerActionType|QicActionType)\b
	Assert.True(found.Count == 0, "ask GameCatalog instead of listing the enum: " + string.Join(", ", found)); // "<file>:<line>"
}
```

```csharp
// Engine.Test/Logic/Utils/RaceUtilsTests.cs
[Fact]
public void RandomFactionsAreOnePerColourAndReachEveryFaction()
// 300 draws of RaceUtils.RandomizeRaces(4, Expansion.None): each has 4 factions of 4 different colours, none is Race.None,
// and together the draws hold all 14 factions
```

- [ ] **Step 3: Run them to see them fail**

Run: `dotnet build ./Backend/Test/Rules.Test/`
Expected: FAIL to compile, `GameCatalog` does not exist. (Once it compiles, before the call sites are changed, `NoComponentEnumIsListedOutsideTheCatalog` fails naming `BoardRandomizer.cs`, `GameManager.cs` and `ActivePlayerResolver.cs`: that is the list to work through.)

- [ ] **Step 4: Implement the catalog.** Read the attribute by reflection once per enum type and keep the answer per expansion.

- [ ] **Step 5: Move the call sites**

- `BoardRandomizer`: the new constructor; each shuffled list starts from `GameCatalog.InPlay<…>(options.Expansion)` instead of `Enum.GetValues`; the power and Q.I.C. action spaces are made from `InPlay` too; the federation supply still leaves out `FederationTokenType.Gleens`. The numbers drawn (6 round tiles, 2 final tiles, players + 3 boosters, 6 + 3 standard tiles, 6 advanced tiles) do not change.
- `GameManager.CreateGame`: `new BoardRandomizer(players.Select(p => p.Id).ToArray(), command.Options)`; the solo person's random faction is drawn from `GameCatalog.Factions(command.Options.Expansion)` without the Automa's colour; `RandomizeRaces` passes the expansion on.
- `Factory.InitialSetupPhase`: `RaceUtils.RandomizeRaces(nPlayers, options.Expansion)`.
- `ActivePlayerResolver`: the factions on offer start from `GameCatalog.Factions(game.Options.Expansion)`; the standard tiles on offer from `GameCatalog.InPlay<StandardTechnologyTileType>(game.Options.Expansion)`.
- `SelectRaceActionHandler.Validate`, first check: a faction that is not in `GameCatalog.Factions(game.Options.Expansion)` is refused with `"This faction is not part of this game."`.

- [ ] **Step 6: Run the tests**

Run: `dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"` and `dotnet test ./Backend/Test/Server.Test/`
Expected: PASS, all three. No file under `Backend/Test/Server.Test/Recordings` or `Snapshots` is changed (`git status --short` shows none).

- [ ] **Step 7: Commit**

```bash
git add Backend/Libraries/Engine Backend/Server Backend/Test
git commit -m "refactor(engine): every draw of a component asks the catalog" -m "GameCatalog answers which members of a component enum are in play for a game's expansion; a guard test fails when Engine or Server code lists such an enum itself. Every member is a base component for now, so base games draw as before." -m "<co-author line>"
```

---

### Task 4: The column of `games`

Follow the `api-contract` skill: both sides of the contract in this task's commit.

**Files:**
- Create: `supabase/migrations/<timestamp>_game_expansion.sql` (made by `pnpm exec supabase migration new game_expansion`)
- Create: `Backend/Libraries/Engine/DataAccess/Rows/ExpansionColumn.cs`
- Modify: `Backend/Libraries/Engine/DataAccess/Rows/GameRow.cs`
- Modify: `Backend/Libraries/Engine/DataAccess/SupabaseGameDataProvider.cs:158` (`ToRow`)
- Modify: `Frontend/Web/src/lib/supabase/db.ts` (regenerated, never by hand)
- Create: `Backend/Test/Engine.Test/DataAccess/ExpansionColumnTests.cs`
- Modify: `Backend/Test/Engine.Test/DataAccess/SupabaseGameDataProviderTests.cs`

**Interfaces:**
- Consumes: `Expansion`, `GameOptions.Expansion` (Task 2).
- Produces: column `games.expansion text not null default 'none'`, values `'none'` and `'lost_fleet'`; `GameRow.Expansion` (`string`, `[Column("expansion")]`); `public static class ExpansionColumn { public static string Of(GameOptions options) }` in `GaiaProject.Engine.DataAccess.Rows`, the one place that turns the enum into the column's text.

- [ ] **Step 1: Write the failing tests**

```csharp
// ExpansionColumnTests.cs (needs no database)
[Fact] public void ABaseGameIsNone()            // Of(new GameOptions()) == "none"
[Fact] public void ALostFleetGameIsLostFleet()  // Of(new GameOptions { Expansion = Expansion.LostFleet }) == "lost_fleet"
[Fact] public void AGameWithoutOptionsIsNone()  // Of(null) == "none"
[Fact] public void EveryExpansionHasAColumnValue()
// for each member of Enum.GetValues<Expansion>(): Of(...) is one of the values the migration's check lists; the test
// reads the migration file (found from the repository root, as CatalogGuardTests finds it) and takes the quoted
// values of the line that holds "check (expansion in"
```

```csharp
// SupabaseGameDataProviderTests.cs (trait Category=LocalSupabase, already on the class)
[Fact]
public async Task TheExpansionColumnFollowsTheDocument()
{
	// a game from NewGame(p1, p2), created as it is: the row's column reads "none"
	//   (await _fixture.Rest.GetStringAsync($"games?id=eq.{id}&select=expansion"))
	// then game.Options.Expansion = Expansion.LostFleet and _provider.SaveGame(game): the column reads "lost_fleet",
	// and _provider.GetGame(id) gives Options.Expansion == Expansion.LostFleet
}
```

- [ ] **Step 2: Write the migration**

```sql
-- Which game a row holds: the base game or The Lost Fleet. A copy of Options.Expansion in the document, kept for
-- queries (statistics); the game server writes it with every save. No index: two values, and nothing reads it yet.
alter table public.games
  add column expansion text not null default 'none'
  constraint games_expansion_check check (expansion in ('none', 'lost_fleet'));
```

The table's existing grant to `service_role` covers the column; row level security stays on with no policy.

- [ ] **Step 3: Apply it to the local database, without a reset**

Run: `pnpm exec supabase migration up`
Expected: it names the new migration as applied. Then `docker exec supabase_db_gaiaproject psql -U postgres -tAc "select column_default from information_schema.columns where table_name = 'games' and column_name = 'expansion'"` prints `'none'::text`.
If the command fails or the stack does not answer: stop and report. Do not reset, do not restart the stack.

- [ ] **Step 4: Regenerate the website's record and read its diff**

Run: `pnpm supabase:types` then `git diff --stat Frontend/Web/src/lib/supabase/db.ts`
Expected: only `expansion` is added, in the `Row`, `Insert` and `Update` of `games`. Anything else in the diff means the local database is not at this branch's schema: stop and report.

- [ ] **Step 5: Implement** `ExpansionColumn.Of`, the row's property and the line in `ToRow` (`Expansion = ExpansionColumn.Of(game.Options)`).

- [ ] **Step 6: Run the tests**

Run: `dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~ExpansionColumnTests|FullyQualifiedName~SupabaseGameDataProviderTests|FullyQualifiedName~SupabaseSoloGameTests"`
Expected: PASS.

- [ ] **Step 7: Commit**

```bash
git add supabase/migrations Backend/Libraries/Engine/DataAccess Backend/Test/Engine.Test Frontend/Web/src/lib/supabase/db.ts
git commit -m "feat(db): games.expansion says whether a game is played with The Lost Fleet" -m "A readable copy of the option in the document, for later statistics queries." -m "<co-author line>"
```

---

### Task 5: The switch in the views, and its mirror on the website

Follow the `api-contract` skill: both sides of the contract in this task's commit.

**Files:**
- Modify: `Backend/Libraries/ViewModels/GameBaseViewModel.cs`
- Modify: `Backend/Server/Games/Views/GameInfoViews.cs` (`Info`), `Backend/Server/Games/Views/GameStateViews.cs` (`State`)
- Modify: `Frontend/Web/src/lib/dto/interfaces.ts` (`GameBaseDto`)
- Modify: `Backend/Test/Server.Test/GamesTests.cs`

**Interfaces:**
- Consumes: `Expansion`, `GameOptions.Expansion`, and the website's `Expansion` enum (Task 2).
- Produces: `GameBaseViewModel.Expansion` (`Expansion?`, `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]`): null for a base game, the enum value otherwise, on both `GameInfoViewModel` and `GameStateViewModel`. On the website: `GameBaseDto.expansion?: Expansion`, with a comment saying it is left out for a base game.

- [ ] **Step 1: Write the failing tests** in `GamesTests.cs`, hosted like its `CreateGame` test (`SnapshotServer` on an empty `InMemoryGameData`, the users of `opening-2p`) and created with its `Create` helper. The Lost Fleet command is `CreateCommand(other)` with `"expansion":1,` put first in `options`.

```csharp
[Fact]
public async Task CreateGame_WithTheLostFleet_SaysSoInEveryView()
// stored: (await server.GameData.GetGame(id)).Options.Expansion == Expansion.LostFleet
// Game/{id} as the creator, as the other player and signed out: (int)view["expansion"] == 1
// the creator's list of active games (the route UserGames of GameQueriesEndpoints.cs): its one item has expansion 1

[Fact]
public async Task CreateGame_BaseGame_NamesNoExpansionInAnyView()
// CreateCommand(other) as it is: in the same three game views and in the list item,
// ((JObject)view).ContainsKey("expansion") is false

[Theory]
[InlineData("7")]
[InlineData("\"lost\"")]
[InlineData("null")]
public async Task CreateGame_WithAnUnknownExpansion_CreatesNoGame(string expansion)
// the status is not 200, and the creator's list of active games is still empty
```

- [ ] **Step 2: Run them to see them fail**

Run: `dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~GamesTests.CreateGame_"`
Expected: the first fails (no `expansion` in the view); the other two may already pass.

- [ ] **Step 3: Implement** the view member, one private helper in `GameViews` that both `Info` and `State` call (null when the game's options are missing or say `None`), and the website's optional member.

- [ ] **Step 4: Run the tests and the website's check**

Run: `dotnet test ./Backend/Test/Server.Test/` and `cd Frontend/Web && pnpm check`
Expected: PASS and 0 errors. No recording or snapshot file is changed.

- [ ] **Step 5: Commit**

```bash
git add Backend/Libraries/ViewModels Backend/Server Backend/Test/Server.Test Frontend/Web/src/lib/dto
git commit -m "feat: the views of a game say when it is played with The Lost Fleet" -m "Left out of a base game's views, so their recorded answers do not change." -m "<co-author line>"
```

---

### Task 6: The choice on the new-game page, and the mark on a Lost Fleet game

**Files:**
- Modify: `Frontend/Web/src/lib/remote/games.remote.ts` (`createGame`)
- Modify: `Frontend/Web/src/routes/new-game/+page.svelte`
- Modify: `Frontend/Web/src/lib/components/games/GameCard.svelte`
- Modify: `Frontend/Web/src/lib/game-page/GamePage.svelte`

**Interfaces:**
- Consumes: `Expansion`, `GameBaseDto.expansion`, `GameOptions.expansion` (Task 5).
- Produces: `createGame` takes `expansion: Expansion` (`v.enum(Expansion)`) and sends `options.expansion` only when it is not `Expansion.None`. On the page, a radio group labelled "Game" with the two radios **"Base game"** and **"The Lost Fleet"** (these accessible names are what the robot of Task 9 clicks), "Base game" chosen at first.

- [ ] **Step 1: The remote function.** Add `expansion` to the schema and to the body as above.

- [ ] **Step 2: The page.** In the first panel, after the seats (and after the Automa groups when solo), a group built like the "Automa faction" one: heading `<h3 id="game-kind">Game</h3>`, `role="radiogroup" aria-labelledby="game-kind"`, two `OptionCard`s with `name="expansion"`: label "Base game", hint "The game as it comes in its box"; label "The Lost Fleet", hint "With the expansion". The summary gets a first row "Game" showing "Base game" or "The Lost Fleet". `start()` passes `expansion`. The choice is offered solo and with other players alike.

- [ ] **Step 3: The mark.** `GameCard.svelte`: when `game.expansion === Expansion.LostFleet` the line under the name ends with " · Lost Fleet". `GamePage.svelte`: the same two words shown once beside the game's title on every screen size, in the muted text style the page already uses for secondary text; nothing is shown for a base game. In both places the mark stays out of the heading: the card's `h3` and the page's title keep the game's name as their whole accessible name (the robot finds them by exact name).

- [ ] **Step 4: Check and build**

Run: `cd Frontend/Web && pnpm check && pnpm build`
Expected: 0 errors, the build ends without error.

- [ ] **Step 5: Commit**

```bash
git add Frontend/Web/src
git commit -m "feat(web): choose The Lost Fleet when creating a game, and mark such a game" -m "<co-author line>"
```

---

### Task 7: A dictated setup in the engine

Follow the `api-contract` skill: both sides of the contract in this task's commit. Here the website's side is on purpose nothing: the spec says the website knows nothing of a dictated setup, so `setup` is **not** added to `Frontend/Web/src/lib/dto/interfaces.ts` or to any remote function.

**Files:**
- Create: `Backend/Libraries/Engine/Commands/DictatedSetup.cs`
- Create: `Backend/Libraries/Engine/Commands/DictatedSetupValidator.cs`
- Modify: `Backend/Libraries/Engine/Commands/CreateGameCommand.cs`
- Modify: `Backend/Libraries/Engine/Logic/GameManager.cs` (`ValidateCreateGameCommand`, `CreateGame`)
- Modify: `Backend/Libraries/Engine/Logic/Board/BoardRandomizer.cs`
- Create: `Backend/Test/Rules.Test/Variants/DictatedSetupTests.cs`
- Modify: `Backend/Test/Engine.Test/Logic/Automa/SoloCreationTests.cs`

**Interfaces:**
- Consumes: `GameCatalog`, `BoardRandomizer(playerIds, options)` (Task 3).
- Produces:

```csharp
namespace GaiaProject.Engine.Commands
{
	/// Pieces the creator fixes instead of having them drawn. Any list may be missing: what is missing is drawn as usual.
	/// It is never stored: the game holds the board it produced.
	public class DictatedSetup
	{
		/// One faction per seat: the creator, then CreateGameCommand.PlayerIds in their order. Never the Automa's.
		public Race[] Factions { get; set; }
		/// Six, the tile of round 1 first.
		public RoundScoringTileType[] RoundScoringTiles { get; set; }
		/// Two: the first and the second final scoring tile.
		public FinalScoringTileType[] FinalScoringTiles { get; set; }
		/// Players + 3, the Automa counting as a player.
		public RoundBoosterType[] RoundBoosters { get; set; }
		/// Nine: under the six research areas in the order of ResearchTrackType, then the three free ones.
		public StandardTechnologyTileType[] StandardTiles { get; set; }
		/// Six: above the research areas in the order of ResearchTrackType.
		public AdvancedTechnologyTileType[] AdvancedTiles { get; set; }
	}

	public static class DictatedSetupValidator
	{
		/// Null when the command has no setup or a legal one, otherwise the first reason it is not legal.
		public static string Validate(CreateGameCommand command)
	}
}
// CreateGameCommand gets: public DictatedSetup Setup { get; set; }
// BoardRandomizer(IEnumerable<string> playerIds, GameOptions options, DictatedSetup setup = null)
```

What is legal, with the message for each refusal (`{…}` filled in):

| Check | Message |
|---|---|
| a list is missing (null) | legal, drawn as usual |
| a list has another length than 6, 2, players + 3, 9, 6 | `A dictated setup names exactly {n} {round scoring tiles / final scoring tiles / round boosters / standard tech tiles / advanced tech tiles}.` |
| a member is not in `GameCatalog.InPlay` for the game's expansion (a number outside the enum included) | `{value} is not one of the game's {…}.` |
| a member appears twice | `The dictated {…} name {value} twice.` |
| `Factions` has another length than 1 + `PlayerIds.Length` | `A dictated setup names one faction per seat: {n}.` |
| a faction is not in `GameCatalog.Factions` | `{value} is not one of the game's factions.` |
| two factions share a colour (`RaceUtils.GetColor`) | `Two dictated factions share a faction board: {a} and {b}.` |
| `Factions` given and `FactionSelectionMode` is not `Random` | `Factions can only be dictated when they are dealt at random.` |
| `Factions` given and `Auction` is on in a game without the Automa | `Factions cannot be dictated in an auction.` |
| solo, the Automa's faction is named in the options and has the person's colour | `The dictated faction has the colour of the Automa.` |

How it is followed: `ValidateCreateGameCommand` refuses a command whose setup is not legal (so `CreateGame` throws with the message, as for its other checks). Dictated factions are given to the people by seat before the turn order is shuffled, and no faction is drawn; in a solo game with no named Automa faction, the Automa's is drawn among the `AutomaFactions.All` of another colour than the person's. `BoardRandomizer` uses each dictated list in place of its shuffle, in the order given.

- [ ] **Step 1: Write the failing tests**

```csharp
// Rules.Test/Variants/DictatedSetupTests.cs — a development tool, not a rule: every test carries [Trait("Kind", "Other")]
private static GameOptions Options() => new() { GameName = "Dictated", FactionSelectionMode = RaceSelectionMode.Random, TurnOrderSelectionMode = TurnOrderSelectionMode.Random };
private static RuleGame Create(DictatedSetup setup, GameOptions? options = null, int players = 2) =>
	RuleGame.Create(new CreateGameCommand { PlayerIds = Enumerable.Range(2, players - 1).Select(RuleGame.SeatId).ToArray(), Options = options ?? Options(), Setup = setup }, RuleGame.SeatId(1));

[Fact]
public void EveryDictatedPieceIsWhereTheSetupPutsIt()
{
	var setup = new DictatedSetup
	{
		Factions = new[] { Race.Xenos, Race.Terrans },
		RoundScoringTiles = Enum.GetValues<RoundScoringTileType>().Reverse().Take(6).ToArray(),
		FinalScoringTiles = new[] { FinalScoringTileType.Satellites, FinalScoringTileType.BuildingsInAFederation },
		RoundBoosters = Enum.GetValues<RoundBoosterType>().Reverse().Take(5).ToArray(),
		StandardTiles = Enum.GetValues<StandardTechnologyTileType>().Reverse().ToArray(),
		AdvancedTiles = Enum.GetValues<AdvancedTechnologyTileType>().Reverse().Take(6).ToArray(),
	};
	var g = Create(setup);
	var board = g.Game.BoardState;
	// P1 plays Xenos and P2 Terrans, whatever the turn order: g.PlayerById("P1").RaceId, g.PlayerById("P2").RaceId
	// board.ScoringBoard.ScoringTiles ordered by RoundNumber have the ids of setup.RoundScoringTiles, in order
	// board.ScoringBoard.FinalScoring1.Id and FinalScoring2.Id are the two dictated, in order
	// board.RoundBoosters.AvailableRoundBooster ids are setup.RoundBoosters, in order
	// board.ResearchBoard.Tracks ordered by Id: StandardTiles.Type are the first six of setup.StandardTiles and
	//   AdvancedTileType the six of setup.AdvancedTiles; FreeStandardTiles types are the last three
}

[Fact]
public void WhatIsNotDictatedIsDrawnAsUsual()
// 20 games with only RoundScoringTiles dictated: each has those six in order, 2 different final tiles, 5 different
// boosters, 9 different standard tiles, 6 different advanced tiles, 2 factions of 2 colours; the booster lists of the
// 20 games are not all the same

[Theory]
[MemberData(nameof(IllegalSetups))]
public void AnIllegalSetupIsRefusedWithItsReason(string name, DictatedSetup setup, GameOptions options, string reason)
// Assert.Contains(reason, Assert.ThrowsAny<Exception>(() => Create(setup, options)).Message)
// cases: five round tiles ("exactly 6 round scoring tiles"); three final tiles ("exactly 2"); four boosters for
// 2 players ("exactly 5 round boosters"); eight standard tiles ("exactly 9"); seven advanced tiles ("exactly 6");
// a round tile (RoundScoringTileType)99 ("is not one of the game's round scoring tiles"); the same booster twice
// ("twice"); one faction for two seats ("one faction per seat: 2"); Race.None ("is not one of the game's factions");
// Terrans and Lantids ("share a faction board"); factions with FactionSelectionMode.TurnOrder ("dealt at random");
// factions with Auction = true ("in an auction")

[Fact]
public void ACommandWithoutASetupIsLegal()
// DictatedSetupValidator.Validate(new CreateGameCommand { PlayerIds = new[] { "P2" }, Options = Options() }) is null,
// and so is the same with Setup = new DictatedSetup()
```

```csharp
// Engine.Test/Logic/Automa/SoloCreationTests.cs
[Fact]
public async Task ADictatedFactionIsThePersonsAndTheAutomaTakesAnotherColour()
// 40 solo games (Automa faction null, RaceSelectionMode.Random) with Setup = { Factions = { Race.Terrans } }:
// the person plays Terrans; the Automa never plays a faction whose colour is the Terrans' (blue)

[Fact]
public async Task ADictatedFactionOfTheAutomasColourIsRefused()
// Automa faction Race.Terrans named, Setup = { Factions = { Race.Lantids } }: CreateGame throws, the message
// contains "the colour of the Automa"
```

- [ ] **Step 2: Run them to see them fail**

Run: `dotnet build ./Backend/Test/Rules.Test/`
Expected: FAIL to compile, `DictatedSetup` does not exist.

- [ ] **Step 3: Implement** the two classes, the command's member, the validation call and the two places that follow a setup (`GameManager.CreateGame`, `BoardRandomizer`).

- [ ] **Step 4: Run the tests**

Run: `dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"` and `dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add Backend/Libraries/Engine Backend/Test
git commit -m "feat(engine): a create command can dictate factions and tiles" -m "For tests and the browser robot: what a setup names is placed as named, the rest is drawn as usual, and a setup that is not legal for the game is refused with its reason. The setup is not stored." -m "<co-author line>"
```

---

### Task 8: The server takes a dictated setup in Development only

Follow the `api-contract` skill: both sides of the contract in this task's commit. The website's side stays without `setup`, on purpose (the spec: the website knows nothing of it); no route string changes.

**Files:**
- Modify: `Backend/Server/Games/GameCommandsEndpoints.cs` (`CreateGame` and its summary comment)
- Modify: `Backend/Test/Server.Test/ReplayApplication.cs` (an optional environment)
- Create: `Backend/Test/Server.Test/DictatedSetupTests.cs`

**Interfaces:**
- Consumes: `CreateGameCommand.Setup`, `DictatedSetupValidator.Validate` (Task 7).
- Produces: `POST api/GaiaProject/CreateGame` with a `setup` member (camelCase names, enum numbers): outside Development a text 400 `A dictated setup is only accepted in development.`; in Development a setup that is not legal is a text 400 with the validator's reason; otherwise the game is created as dictated. Both checks come after the "Choose a username first." check. `ReplayApplication(InMemoryGameData gameData, InMemoryUserData userData, string environment = "Development")`; outside Development it also gives the setting `App:AllowedOrigins` = `https://a.example` (the file that holds it is read in Development only).

- [ ] **Step 1: Write the failing tests** (`DictatedSetupTests.cs`; requests are sent as `ReplayTests` sends them, as a user of `opening-2p` who has a username)

```csharp
private const string Setup = """
	"setup":{"roundScoringTiles":[5,4,3,2,1,0],"finalScoringTiles":[1,0]}
	""";

[Fact]
public async Task InDevelopment_TheGameIsCreatedAsDictated()
// status 200; the stored game's ScoringTiles ordered by RoundNumber have the ids 5,4,3,2,1,0 and its
// FinalScoring1.Id is 1, FinalScoring2.Id is 0

[Fact]
public async Task InDevelopment_AnIllegalSetupIsA400WithItsReason()
// "setup":{"finalScoringTiles":[1,1]} -> 400, text/plain, the body contains "twice"; no game is stored

[Theory]
[InlineData("""
	"setup":{"finalScoringTiles":[1,0]}
	""")]
[InlineData("""
	"setup":{}
	""")]
public async Task OutsideDevelopment_AnySetupIsRefused(string setup)
// new ReplayApplication(gameData, userData, "Production"): 400, the body is
// "A dictated setup is only accepted in development."; no game is stored

[Fact]
public async Task OutsideDevelopment_ACommandWithoutASetupCreatesTheGame()
// the same command without the setup member: 200
```

- [ ] **Step 2: Run them to see them fail**

Run: `dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~DictatedSetupTests"`
Expected: the two "outside Development" refusals fail with a 200, and the illegal setup in Development fails with a 500 (the engine throws); `InDevelopment_TheGameIsCreatedAsDictated` and the last test already pass.

- [ ] **Step 3: Implement.** The endpoint takes `IHostEnvironment environment` as one more parameter.

- [ ] **Step 4: Run the tests**

Run: `dotnet test ./Backend/Test/Server.Test/`
Expected: PASS. No recording or snapshot file is changed.

- [ ] **Step 5: Commit**

```bash
git add Backend/Server Backend/Test/Server.Test
git commit -m "feat(server): a dictated setup is accepted in Development only" -m "<co-author line>"
```

---

### Task 9: The robot creates Lost Fleet games, and one is recorded

**Files:**
- Modify: `scripts/walk/common.mjs`, `scripts/walk/pw.mjs`, `scripts/walk/01-signin.mjs`, `scripts/walk/03-create.mjs`, `scripts/walk/07-list.mjs`, `scripts/walk/walk.mjs`
- Modify: `scripts/web-play.mjs`
- Create: `scripts/fixtures/setups/base-2p.json`
- Modify: `.claude/skills/local-dev/SKILL.md` (section "Recordings and the walk")
- Create: `Backend/Test/Server.Test/Recordings/opening-2p-lost-fleet.jsonl.gz` (by `pnpm recording:add`)

**Interfaces:**
- Consumes: the radios "Base game" / "The Lost Fleet" (Task 6); `expansion` in the game views (Task 5); the `setup` member of the create command (Task 8).
- Produces, as environment variables of the robot:
  - `WALK_API_URL` (default `http://localhost:5080`): the API the walk calls; `common.mjs` exports it as `API` and `walk.mjs` checks that address.
  - `WALK_EXPANSION=lost-fleet`: `03-create.mjs` chooses "The Lost Fleet" on the form.
  - `WALK_SETUP=<path of a JSON file holding a setup>`: `03-create.mjs` does not use the form; it posts the create command to the API with p1's token (`playerIds: [userId("p2")]`, `factionSelectionMode: 0`, `turnOrderSelectionMode: 0`, `auction: false`, `rotateSectorsInSetup: false`, `mapShape: 1`, `startingVPs: 10`, the game name, `expansion: 1` when `WALK_EXPANSION` asks, and `setup`), then opens `/game/<slug>` and goes on as after the form.
  - `EXPANSION=lost-fleet` for `web-play.mjs`: its first game is created with `expansion: 1`.
  - In both creation paths the walk then checks the game it reads back: `expansion === 1` when asked for, no `expansion` key otherwise; with `WALK_SETUP`, each player's `raceId` is the dictated one for their seat when the setup names factions. `web-play.mjs` checks `expansion` the same way.
  - The marks of Task 6: after creating, `03-create.mjs` checks that the game page shows the text "Lost Fleet" when the game is one, and not otherwise; `07-list.mjs` checks the same of the game's card in the list ("· Lost Fleet" in the card's text, its heading still found by the exact name).
  - `latestLink(email, since, origin)` in `pw.mjs`: finds the mail's link that holds `token_hash=` and answers `origin + "/auth/confirm?" + that link's query string`; `01-signin.mjs` passes `APP`. (With a website on another port Supabase mails a link to its default address: the robot signs in on the website it drives.) `web-play.mjs`'s own `signInLink` does the same with `WEB`.
- `scripts/fixtures/setups/base-2p.json`: `{"factions":[6,1],"roundScoringTiles":[0,1,2,3,4,5],"finalScoringTiles":[0,1],"roundBoosters":[0,1,2,3,4],"standardTiles":[0,1,2,3,4,5,6,7,8],"advancedTiles":[0,1,2,3,4,5]}` (Xenos for p1, Terrans for p2).

- [ ] **Step 1: Change the scripts** as the interfaces say. Without the new variables every script behaves as before.

- [ ] **Step 2: Document it.** In `local-dev`'s "Recordings and the walk": the four variables in one bullet each, and how to run this checkout's apps beside another checkout's (Step 3's two commands).

- [ ] **Step 3: Start this checkout's apps**

Read the `local-dev` skill first. The local Supabase must answer (`pnpm supabase:status`) and hold Task 4's migration: `docker exec supabase_db_gaiaproject psql -U postgres -tAc "select count(*) from information_schema.columns where table_name = 'games' and column_name = 'expansion'"` prints `1`. When it prints `0` the other checkout has rebuilt the shared database: run `pnpm exec supabase migration up` again (never a reset). Then look at the ports: `lsof -nP -iTCP:5080 -sTCP:LISTEN` and the same for 3000.

- Both free: start the API and the website as `local-dev` says, and use the default addresses below.
- Held by a process whose folder is not in this checkout (the owner's other checkout): leave it alone and start this checkout's copies on other ports, each as a background task:

```bash
dotnet run --project Backend/Server --launch-profile Server -- --urls http://localhost:5090
cd Frontend/Web && pnpm build && PORT=3010 ORIGIN=http://localhost:3010 API_BASE_URL=http://localhost:5090 node --env-file=.env.local build
```

  Ready when `curl -s http://localhost:5090/healthz` and `curl -s http://localhost:3010/healthz` print `ok`. Every robot command below then gets `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010` (walk) or `API_BASE_URL=http://localhost:5090 WEB_URL=http://localhost:3010` (web-play) in front.

If neither works (Docker down, a port of the second pair taken too, the API exits at start): stop the tasks this task started, skip Steps 4 to 6, commit Steps 1 and 2, and report exactly what was not run. Do not kill, reset or restart anything this task did not start.

- [ ] **Step 4: Run the robot**

```bash
WALK_EXPANSION=lost-fleet pnpm walk
EXPANSION=lost-fleet node scripts/web-play.mjs
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/base-2p.json STEPS=4 pnpm walk
```

Expected: the first prints `walk: 12 steps` and `walk: game <id>` (keep that id); the second ends with `web-play: <n> checks passed`; the third prints `walk: 4 steps`. If only the live-update steps of the walk fail (`12-live.mjs`, the `LIVE=1` round), run the plain `pnpm walk` on the same ports: when that fails the same way, it is a limit of the second pair of ports and not of this change. Report both outputs; the game to record is then the one whose id `03-create.mjs` wrote to `.walk/game-id.txt` in the failed Lost Fleet walk (its opening was played before the live steps).

- [ ] **Step 5: Add the recording**

Run: `pnpm recording:add -- <id of the first walk's game> opening-2p-lost-fleet` then `dotnet test ./Backend/Test/Server.Test/`
Expected: the recording is added (its created line's `gameDocument` holds `"Expansion":1`), and every test passes, the new replay case `opening-2p-lost-fleet` included. A test that lists recordings by name and now fails for the new file gets the new name added where the others are listed, nothing else.

- [ ] **Step 6: Stop** the background tasks this task started; `lsof` shows the ports it used are free again.

- [ ] **Step 7: Commit**

```bash
git add scripts .claude/skills/local-dev/SKILL.md Backend/Test/Server.Test/Recordings
git commit -m "test: the browser robot creates Lost Fleet games, with a dictated setup when asked" -m "It can also drive a second copy of the apps on other ports, beside another checkout's. One opening of a Lost Fleet game is recorded for the replay tests." -m "<co-author line>"
```

---

### Task 10: The checks CI runs

- [ ] **Step 1:** Run `pnpm rules:coverage` and compare its list of uncovered members with the list of the start commit, saved before this plan at `/private/tmp/claude-501/-Users-etchelon-Code-Etchelon-gaiaproject-epic-implement-lost-fleet/17d30566-4092-4567-8bdd-482354bda557/scratchpad/rules-coverage-start.txt`. The command exits 1 as it did before this plan; what must hold is that no member of `Logic/Catalog/`, of `Logic/Board/BoardRandomizer.cs` or of `Enums/Expansion.cs` is in the new list, and that no other member is new in it. A new one gets a rule test, or a row in `COVERAGE-EXCEPTIONS.md` with the reason `not a rule` when it is plumbing; commit that fix (message ending with the co-author line) before the next step.

- [ ] **Step 2:** Check that the shared local database still has the column (the command of Task 9, Step 3); apply the migration again with `pnpm exec supabase migration up` when it does not.

- [ ] **Step 3:** With a clean working tree, run the `local-ci` skill on the sides the diff selects, with base `68ea243` (backend, frontend, and `rls-smoke` since `supabase/**` changed). It is the last thing run: nothing is committed after it.

- [ ] **Step 4:** Report the `local-ci` table, the coverage comparison, what the robot ran and what it did not.
