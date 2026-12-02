# Final Scoring Cards Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Final scoring shows one log card per step (objectives, tracks, resources, auction) with one row per scored player, the neutral player included.

**Architecture:** The engine writes each step as one top-level system `GameLog` whose `SubLogs` are the rows (new `Place`/`Points` fields), and records each step's events on its card. The server passes a system group's sub-logs through (neutral row: empty player). The website's `SystemLog` draws a system log with sub-logs as a card.

**Tech Stack:** .NET 11 engine and server, xunit (Engine.Test, Server.Test), SvelteKit / Svelte 5 website.

**Spec:** `docs/superpowers/specs/2026-12-02-final-scoring-cards-design.md`

## Global Constraints

- Branch `feat/final-scoring-cards`, stacked on `feat/what-just-happened`. Never commit to `main`, never push.
- Every commit message ends with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- Never reset the shared local Supabase stack (`pnpm supabase:reset` is forbidden here: other worktrees use it). Never run anything against a hosted project.
- Points are computed exactly as today: no change to `PointUtils` scoring.
- New `GameLog` fields are nullable and written to JSON only when set (`JsonIgnore(WhenWritingNull)`), like the others.
- The neutral player is `PointUtils.GhostPlayer`; it is scored whenever the game has fewer than 4 players (the Automa counts as one).
- Ties: shared place, the next place skips (1st, 1st, 3rd).
- Rows: objectives in placement order (neutral included); tracks every player (Automa included) in turn order; resources and auction the human players in turn order. Auction card only when `Options.Auction` and someone paid > 0, rows = the payers.
- Row `Message` excludes the name and the place: "<count> <objective noun>", "<n> steps above level 2", "leftover resources", "paid in the auction". `Points` is signed (auction rows negative), 0 included.

## Review Focus

- A 2- or 3-player game's objective card must include the neutral row; the server must not call `GetPlayer` on its null id (it throws: the game page would fail for every ended game).
- A card whose rows are all +0 still shows (e.g. tracks for the Automa): rows come from `Points`, not from events.
- Each point change animates once: events live on the step cards only, none on the "Final Scoring" title, none on rows.
- Old logs (system logs with no sub-logs, "Income Phase" with its event chips) render exactly as today.
- A tie for a place shows the shared ordinal and the split points.

---

### Task 1: Engine writes the cards

**Files:**
- Modify: `Backend/Libraries/Engine/Model/GameLog.cs` (fields `Place`, `Points`; `Clone`)
- Modify: `Backend/Libraries/Engine/Model/GaiaProjectGame.cs` (the card method; `RecordEvent` only if the mechanism needs it)
- Modify: `Backend/Libraries/Engine/Logic/GameManager.cs` (`PerformFinalScoring`)
- Modify: `Backend/Test/Engine.Test/Logic/MoveEvents/UpkeepEventsTests.cs` (`FinalScoringIsRecordedOnTheFinalScoring`, `TheLeftoverPowerBurnedAtTheEndIsRecorded` now look at the cards)
- Create: `Backend/Test/Engine.Test/Logic/MoveEvents/FinalScoringCardsTests.cs`

**Interfaces:**
- Produces: `GameLog.Place` (`int?`), `GameLog.Points` (`int?`); a public `GaiaProjectGame` method that adds one top-level system `GameLog` (no player, no action id) holding its rows in `SubLogs` (name it e.g. `LogSystemCard`; it may return the card so rows and events can be added after scoring). Card messages: `"Objective 1: <tile description>"`, `"Objective 2: <tile description>"`, `"Technology Tracks"`, `"Remaining resources"`, `"Auction costs"` (today's texts); the title stays `"Final Scoring"` (Important) with no events and no sub-logs.

- [ ] **Step 1: Write the failing tests** in `FinalScoringCardsTests`, using the solo harness the existing `UpkeepEventsTests` use (`SoloStore`, `ScriptedPerson.PlayToTheEnd()`, `_store.Mutate`). A solo game has 2 players, so the neutral player is scored:
  - `TheFinalScoringTitleIsAPlainTitle`: the "Final Scoring" log has no events and no sub-logs.
  - `EachStepIsOneCardInOrder`: the system logs after the title are, in order, Objective 1, Objective 2, Technology Tracks, Remaining resources (no "Auction costs": solo has no auction).
  - `TheObjectiveCardsListEveryEntityByPlace`: each objective card has 3 rows (person, Automa, neutral with `PlayerId == null` and `Race == null`), `Place` non-decreasing from 1, `Points` matching `PointUtils.ProcessFinalScorings` for each entity (compute it on a clone of the game before the last pass, or assert the 18/12/6 split by place), `Message` starting with the count.
  - `TiedEntitiesShareThePlace`: mutate the state before the end so the person's count equals the neutral player's fixed count on objective 1 (`PointUtils` ghost counts: e.g. GaiaPlanets 4, Sectors 6; set the tile with `_store.Mutate`), then both rows have the same `Place`, the same `Points` (the engine's split), and the next row's place skips.
  - `TheTracksCardListsEveryPlayerIncludingZero`: the tracks card has a row per player (Automa included), `Points` 0 allowed, message "<n> steps above level 2".
  - `ResourcesRowsAreHumansOnly`: the resources card has only the person's row, message "leftover resources".
  - `EachCardCarriesItsOwnPointEvents`: every `ResourceChanged`/`Points` event of final scoring is on a card (not on the title, not on a row), and per card per player the events' sum equals that player's row `Points` (rows with 0 have none).
  - Auction: `TheAuctionCardAppearsOnlyWhenSomeonePaid`. Find a harness that runs final scoring with `Options.Auction` on (the Rules.Test `RuleGame` scenario, or a `_store.Mutate` setting `Options.Auction` and the person's `AuctionPoints`); assert no card when every cost is 0 and a card with the payer's row (`Points` negative, "paid in the auction") when one paid. If no harness can reach it, report it as a concern rather than skipping silently.
- [ ] **Step 2: Run them, expect failures:** `dotnet test Backend/Test/Engine.Test --filter FullyQualifiedName~FinalScoringCardsTests`
- [ ] **Step 3: Implement.** Add the fields; add the card method (build rows as `GameLog` objects directly, never through `LogForPlayer`, which calls `GetPlayer`); rewrite `PerformFinalScoring` so each step creates its card, scores, adds its rows, and records its events (the `MoveEventDiff` points and the resources burn events) on its card. Points stay computed as today.
- [ ] **Step 4: Update the two `UpkeepEventsTests`** to look for the events on the cards (the burn events on "Remaining resources"), then run `dotnet test Backend/Test/Engine.Test` and `dotnet test Backend/Test/Rules.Test`: all green except the known-bug tests CI skips (`Status=KnownBug`). Server.Test is expected to fail on stale recordings until Task 2.
- [ ] **Step 5: Commit**: `feat(engine): final scoring as one log card per step, the neutral player included`

### Task 2: Server and website draw the cards

Follow the `api-contract` skill: both sides of the contract in this task's commit.

**Files:**
- Modify: `Backend/Libraries/ViewModels/Game/GameSubLogViewModel.cs` (`Place`, `Points`: `int?`)
- Modify: `Backend/Server/Games/Views/LogViews.cs` (system groups carry sub-logs; a null-player sub-log maps to `Player = ""`, `Race = null` without `GetPlayer`; map `Place`, `Points`)
- Modify: `Frontend/Web/src/lib/dto/interfaces.ts` (`GameSubLogDto.place`, `.points`: `number | null`; fix the "null for a system group" comment on `GameLogDto.subLogs`)
- Modify: `Frontend/Web/src/lib/game-page/logs/SystemLog.svelte` (and `GameLog.svelte` to pass the sub-logs)
- Regenerate: `Backend/Test/Server.Test` recordings and snapshots, the way commit fe931e4 did (read its message and diff stat: replay re-recording), never by hand-editing.

**Interfaces:**
- Consumes: Task 1's card shape (system `GameLog` + rows with `Place`/`Points`, neutral row with null `PlayerId`).

- [ ] **Step 1: Server.** Map the fields; system groups get `SubLogs` (empty list or null when none, matching what the DTO comment then says); `dotnet build ./Backend/Server/`.
- [ ] **Step 2: Website DTO and card.** `SystemLog` with sub-logs: the message as heading, then per row: the ordinal (`1st`, `2nd`, `3rd`, `4th`) when `place` is set, the name in the race's colors (`getRaceColors`), the neutral row as "Neutral player" in a grey chosen on purpose (not `getRaceColors(null)`, which is black), the message, and the signed points with the points (VP) icon the move log already uses. Without sub-logs, render exactly as today. `pnpm check` and `pnpm build` in `Frontend/Web`: 0 errors.
- [ ] **Step 3: Regenerate Server.Test's recordings/snapshots by replay**, then `dotnet test Backend/Test/Server.Test`: green. Check (grep) that a regenerated view of a finished recording has an objective card with a row whose `player` is `""` (the neutral row).
- [ ] **Step 4: Running app.** The apps run already (API on http://localhost:5080, website on http://localhost:3000; restart the API with your change: it is a `dotnet run` the controller owns, so ask the controller to restart it rather than killing it). Get an ended game played with the new engine without touching the owner's existing games (for example `pnpm walk:full`, about 15 minutes, which ends a 2-player game), open it, and screenshot the log list and the full-log dialog showing the cards. Old games' logs must still render.
- [ ] **Step 5: Commit**: `feat(web): final scoring cards in the log` (server, DTO, website and the regenerated recordings).

### Task 3: Run the `local-ci` skill on the sides the diff selects

- [ ] Run it from the start commit `301b7b9`; report its table.
