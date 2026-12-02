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
- Points are computed exactly as today: no change to how `PointUtils` scores.
- New `GameLog` fields are nullable and written to JSON only when set (`JsonIgnore(WhenWritingNull)`), like the others.

## Review Focus

- A 2- or 3-player game's objective card must include the neutral row; the server must not call `GetPlayer` on its null id (it throws: the game page would fail for every ended game).
- A card whose rows are all +0 still shows (e.g. tracks for the Automa): rows come from `Points`, not from events.
- Each point change animates once: events live on the step cards only, none on the "Final Scoring" title, none on rows.
- Old logs (system logs with no sub-logs, "Income Phase" with its event chips) render exactly as today.
- A tie for a place shows the shared ordinal and the split points.

---

### Task 1: Engine writes the cards

Follow the `api-contract` skill: `GameLog` is stored inside `games.state`, so its new fields change the saved format (additive and nullable: old games still load).

Never commit to `main`, never push. Every commit message ends with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

**Files:**
- Modify: `Backend/Libraries/Engine/Model/GameLog.cs` (fields `Place`, `Points`; `Clone`)
- Modify: `Backend/Libraries/Engine/Model/GaiaProjectGame.cs` (the card method)
- Modify: `Backend/Libraries/Engine/Logic/GameManager.cs` (`PerformFinalScoring`)
- Modify: `Backend/Libraries/Engine/Logic/Utils/PointUtils.cs` (a pure place helper)
- Modify: `Backend/Test/Engine.Test/Logic/MoveEvents/UpkeepEventsTests.cs` (`FinalScoringIsRecordedOnTheFinalScoring`, `TheLeftoverPowerBurnedAtTheEndIsRecorded` now look at the cards)
- Create: `Backend/Test/Engine.Test/Logic/MoveEvents/FinalScoringCardsTests.cs`

**Interfaces:**
- Produces: `GameLog.Place` (`int?`), `GameLog.Points` (`int?`); a public `GaiaProjectGame` method that adds one top-level system `GameLog` (no player, no action id) holding its rows in `SubLogs` (e.g. `LogSystemCard`; it may return the card so rows and events are added after scoring).
- Card messages: `"Objective 1: <tile description>"`, `"Objective 2: <tile description>"`, `"Technology Tracks"`, `"Remaining resources"`, `"Auction costs"` (today's texts). The title stays `"Final Scoring"` (Important) with no events and no sub-logs.
- Rows (from the spec):
  - A row is a `GameLog` built directly, never through `LogForPlayer` (it calls `GetPlayer`, which throws on a null id). A player's row has its `PlayerId` and `Race`; the neutral player's (`PointUtils.GhostPlayer`, scored when the game has fewer than 4 players, the Automa counting as one) has `PlayerId` and `Race` null.
  - `Message` excludes the name and the place: objectives "<count> <objective noun>" (noun from the tile's description, worded naturally), tracks "<n> steps above level 2", resources "leftover resources", auction "paid in the auction". `Points` is signed (auction rows negative), 0 included. `Place` only on objective rows.
  - Order: objectives by place (neutral included); tracks every player (Automa included) in turn order; resources and auction the human players in turn order.
  - Auction card only when `Options.Auction` and at least one player's `AuctionPoints` > 0; its rows are the payers. Every other card is always written.
  - Ties: shared place, the next place skips (1st, 1st, 3rd: what `PointUtils.CalculatePlayersPlacement` does), with the points `PointUtils.ProcessFinalScorings` already splits. Put the place computation in a small pure helper in `PointUtils` so it is unit-tested on fixed input.
- Where events go: `RecordEvent(null, …)` files an event on the last *Important* system log, which is the title. So each card must exist before its step scores, and the step's events (the `MoveEventDiff` points and the burn events of the resources step) are added to that card's `Events` directly. Do not mark the cards Important (`LogViews.LogGroups` picks a group's Important entry first).

- [ ] **Step 1: Write the failing tests** in `FinalScoringCardsTests`, using the solo harness `UpkeepEventsTests` uses (`SoloStore`, `ScriptedPerson.PlayToTheEnd()`, `PlayUntil`, `_store.Mutate`). A solo game has 2 players, so the neutral player is scored:
  - `TheFinalScoringTitleIsAPlainTitle`: the "Final Scoring" log has no events and no sub-logs.
  - `EachStepIsOneCardInOrder`: the system logs after the title are, in order, Objective 1, Objective 2, Technology Tracks, Remaining resources (no "Auction costs": no auction).
  - `TheObjectiveCardsListEveryEntityByPlace`: each objective card has 3 rows (person, Automa, neutral with `PlayerId == null` and `Race == null`), `Place` non-decreasing from 1, `Points` matching `PointUtils.ProcessFinalScorings(endedGame)` for each entity (final scoring changes no count, so the ended game gives the expected values), `Message` starting with the count.
  - `TiedEntitiesShareThePlace`: a unit test of the pure place helper: counts 5, 5, 3 → places 1, 1, 3; counts 5, 3, 3 → 1, 2, 2; all equal → 1, 1, 1.
  - `TheTracksCardListsEveryPlayerIncludingZero`: a row per player (Automa included), `Points` 0 allowed, message "<n> steps above level 2".
  - `ResourcesRowsAreHumansOnly`: only the person's row, message "leftover resources".
  - `EachCardCarriesItsOwnPointEvents`: every `ResourceChanged`/`MoveResource.Points` event of final scoring is on a card (not on the title, not on a row), and per card per player the events' sum equals that player's row `Points` (rows with 0 have none).
  - `TheAuctionCardAppearsOnlyWhenSomeonePaid`: `PlayUntil` round 6, then `_store.Mutate` sets `Options.Auction = true` and the person's `State.AuctionPoints` (0 for the no-card case, 3 for the card case; it must be set: `.Value` throws on null); play to the end. Cost 0: no card. Cost 3: a card with the person's row (`Points` -3, "paid in the auction").
- [ ] **Step 2: Run them, expect failures:** `dotnet test Backend/Test/Engine.Test --filter FullyQualifiedName~FinalScoringCardsTests`
- [ ] **Step 3: Implement** the fields, the card method, the place helper, and `PerformFinalScoring`: each step creates its card, scores, adds its rows, and adds its events to the card. Points stay computed as today.
- [ ] **Step 4: Update the two `UpkeepEventsTests`** to find the events on the cards (the burn events on "Remaining resources"), then run `dotnet test Backend/Test/Engine.Test` and `dotnet test Backend/Test/Rules.Test`: all green except the known-bug tests CI skips (`Status=KnownBug`). Server.Test fails on stale recordings until Task 2: expected.
- [ ] **Step 5: Commit** with the message `feat(engine): final scoring as one log card per step, the neutral player included`, a blank line, then `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

### Task 2: Server and website draw the cards

Follow the `api-contract` skill: both sides of the contract in this task's commit.

Never commit to `main`, never push, never run `pnpm supabase:reset` (the local stack is shared), never touch a hosted project. Every commit message ends with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

**Files:**
- Modify: `Backend/Libraries/ViewModels/Game/GameSubLogViewModel.cs` (`Place`, `Points`: `int?`)
- Modify: `Backend/Server/Games/Views/LogViews.cs`
- Test: `Backend/Test/Server.Test` `GameLogsTests` (new case)
- Modify: `Frontend/Web/src/lib/dto/interfaces.ts` (`GameSubLogDto.place`, `.points`: `number | null`; fix the "null for a system group" comment on `GameLogDto.subLogs`)
- Modify: `Frontend/Web/src/lib/game-page/logs/SystemLog.svelte` (and `GameLog.svelte` to pass the sub-logs)
- Regenerate: `Backend/Test/Server.Test/Recordings/*.jsonl.gz` and the snapshots, by replay, never by hand-editing (Step 3).

**Interfaces:**
- Consumes: Task 1's card shape: a system `GameLog` with row sub-logs carrying `Place`/`Points`; the neutral row has a null `PlayerId` and `Race`.

- [ ] **Step 1: Server, test first.** Add a `GameLogsTests` case modelled on `AGroupWithALaterSubLogIsReturnedFirst`: a log with a system card holding a player row and a null-`PlayerId` row maps to a system group whose sub-logs are `player: "<username>"` and `player: ""` (race null), `place` and `points` mapped. Run it (fails). Then map: system groups get `SubLogs` (null when the log has none, as today); a null-player sub-log maps to `Player = ""`, `Race = null` without calling `GetPlayer`. The case passes; `dotnet build ./Backend/Server/`.
- [ ] **Step 2: Website DTO and card.** `SystemLog` with sub-logs: the plain `message` as heading, with no event parts (the card's events are for the animation only; drawing them would bring back the "+18 +12" chips this change removes), then per row: the ordinal (`1st`, `2nd`, `3rd`, `4th`) when `place` is set, the name in the race's colors (`getRaceColors`), the neutral row (`player === ''`) as "Neutral player" in a grey chosen on purpose (`getRaceColors(null)` is black), the message, and the signed points with the VP icon the move log already uses (`EntryText`). Without sub-logs, render exactly as today. `pnpm check` and `pnpm build` in `Frontend/Web`: 0 errors.
- [ ] **Step 3: Regenerate Server.Test's recordings and snapshots by replay.** Commit fe931e4 did the same with a throwaway tool (it holds only the data). Add a temporary rewrite mode to `ReplayTests.Replay`/`CompareViews` that stores the real body in each line's `response` and `views` and gzips the file back to `Backend/Test/Server.Test/Recordings/` in the source tree (not the copy under `bin/`); run it once; remove the mode before committing. Then `UPDATE_SNAPSHOTS=1 dotnet test ./Backend/Test/Server.Test/ --configuration Release` (fails by design while it writes), then a normal `dotnet test ./Backend/Test/Server.Test/`: green. Check with `gunzip -c <file>.jsonl.gz | grep` that a finished recording's views hold an objective card with a row whose `player` is `""`. Report any recording whose rewrite changed anything besides the final scoring logs.
- [ ] **Step 4: Commit** with the message `feat(web): final scoring cards in the log`, a blank line, then `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>` (server, test, DTO, website, regenerated recordings).

### Task 3 (controller): the running app

The controller does this itself: it owns the running API (a `dotnet run` background task) and restarts it with the new code.

- [ ] Restart the API; the website dev server (http://localhost:3000) hot-reloads. Get an ended game played with the new engine without touching the owner's existing games (`pnpm walk:full`, about 15 minutes, ends a 2-player game).
- [ ] Check the final pass live where possible: the cards animate and are announced one by one, the title is not announced. Screenshot the log list and the full-log dialog with the cards, the neutral row included. An old game's log still renders as before.

### Task 4: Run the `local-ci` skill on the sides the diff selects

- [ ] Run it from the start commit `301b7b9`; report its table.
