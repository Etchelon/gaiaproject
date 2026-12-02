# Final scoring cards

Status: design approved by the owner in chat on 2026-12-02; reviewed (Gate 1) and amended the same day. Stacked on `feat/what-just-happened` (PR #123).

## Why

The end-of-game log is hard to read. Today the engine writes final scoring as loose entries:

- a "Final Scoring" heading that carries every point change of every step, so the log shows
  "Final Scoring Automa +18 +12 Etchelon +6 +12 +32 +5", with no way to tell which number is which;
- one system heading per step (each objective, "Technology Tracks", "Remaining resources", "Auction costs"),
  then one loose player entry per player ("gains 32 points for 8 steps above level 2");
- an "Auction costs" heading even in a game without an auction, or where nobody paid;
- nothing about the neutral player. Games with fewer than 4 players (2 and 3 players, the Automa counting as a
  player) score the objectives against a neutral player with a fixed count (`PointUtils.GhostPlayer`). It takes a
  place and its points, so a player can come 3rd of "2", and the log never says so.

## Goal

One card per scoring step, with one row per scored player, so a player sees at a glance who placed where and
for what.

```
Final Scoring
Objective 1: <objective>
  1st  Automa          5   +18
  2nd  Neutral player  4   +12
  3rd  Etchelon        3    +6
Objective 2: <objective>
  ...
Technology Tracks
  Automa     0 steps above level 2    +0
  Etchelon   8 steps above level 2   +32
Remaining resources
  Etchelon   leftover resources       +5
Auction costs            (only when the game had an auction and someone paid)
  Etchelon   paid in the auction      -3
```

## Decisions (the owner's)

- The engine writes the cards (the structure lives in the stored game log), not the website stitching loose
  entries back together: the website could only guess which entry belongs to which step, and could never show the
  neutral player.
- One card per step: objective 1, objective 2, technology tracks, remaining resources, auction costs.
- The objective cards list every scored entity in placement order, the neutral player included whenever the
  engine scores one (games with fewer than 4 players), each with its place, its count and its points.
- The auction card appears only when the game used the auction and at least one player paid for it.
- The "Final Scoring" heading becomes a plain title: the log no longer shows the "+18 +12 ..." chips on it.
- The score counters still animate at final scoring (the point changes stay recorded as events).

## Requirements

1. **Engine: one card per step.** A new `GaiaProjectGame` method (for example `LogSystemCard(string message,
   List<GameLog> rows)`) adds one top-level system `GameLog` (no player, no action id) with its `SubLogs` already
   filled in: `AddGameLog` cannot nest logs without an action id, and `LogForPlayer` cannot build a row without a
   player. `GameManager.PerformFinalScoring` writes each step through it instead of the step heading plus loose
   `LogPlayerMessage` entries.
2. **Rows.** A row is a `GameLog` built directly: a player's carries its `PlayerId` and `Race`; the neutral player's
   (`PointUtils.GhostPlayer`) has no player id and no race. Two new nullable fields on `GameLog`, written only when
   set: `Place` (1-based, objectives only) and `Points` (the row's signed points, 0 included: a +0 row and the
   neutral player's row have no event to draw from). The row's `Message` is the rest of its text, without the name
   or the place: the objectives "<count> <objective noun>", the tracks "<n> steps above level 2", the resources
   "leftover resources", the auction "paid in the auction".
3. **Order and ties.** Objective rows in placement order, the neutral player included whenever the engine scores
   one (fewer than 4 players, the Automa counting as one). Tied entities share the place and the next place skips
   (1st, 1st, 3rd: what `PointUtils.CalculatePlayersPlacement` does), with the points the engine already splits.
   Tracks: every player, the Automa included, in turn order. Resources and auction: the human players only, in
   turn order.
4. **Auction card.** Written only when `Options.Auction` is on and at least one player's auction cost is above 0;
   its rows are the players who paid. Every other step always gets its card.
5. **Events.** Each step's own point changes (and the resources step's burn events) are recorded on that step's
   card log, not on the "Final Scoring" title, which carries none and shows as a plain title. The live update
   already plays each system entry after the last move (`entriesToPlayLive`), so the score counters animate card by
   card, each change once (rows are not decisions, so their sub-logs never play). Each card is announced in the status bar as it plays
   (its heading, e.g. "Objective 1: ..."), each announcement replacing the previous one, the last one staying for
   the usual 3 seconds: the existing `onEntry: announce` flow, unchanged. The title, which carries no events, is
   not played and not announced.
6. **Server** (`LogViews.LogGroups`): a system group carries its sub-logs. A sub-log with no `PlayerId` maps to
   `Player = ""` and `Race = null` without calling `GetPlayer` (which throws on a null id). `GameSubLogViewModel`
   gains `Place` and `Points` (nullable). Follow the `api-contract` skill: the view model, the website's
   `GameSubLogDto` (and the comment on `GameLogDto.subLogs`, "null for a system group", which becomes false) in the
   same commit. No new route: `Game/{id}` and `GameLogs/{id}` keep their authorization; no table changes, so no
   row level security change.
7. **Website.** `SystemLog` with sub-logs renders one card: its message as the heading, then one row per sub-log:
   the place as an ordinal when set, the player's name in the player's color (the neutral player as "Neutral
   player" in a neutral grey chosen on purpose: `getRaceColors(null)` is black), the row text, and the signed points
   with the points icon. A system log without sub-logs renders as today. Used by the log list and the full-log
   dialog. The recap and the status bar keep showing system entries as their plain message through `MoveLine`
   (unchanged).
8. **Proof.** Engine tests pin the cards of a 2-player game (the neutral row, a tie, the auction card's absence and
   presence). The Server.Test recordings are all 2-player games: their regenerated views must contain the neutral
   row. The running app shows the cards on an ended game.

## Accepted consequences

- The log shows newest first, so the cards read from Auction costs (top) down to the "Final Scoring" title
  (bottom); rows inside a card stay in placement order.
- No loading state changes: the full-log dialog keeps its spinner and retry.

## Left to the builder

- The exact row wording beyond the examples above, and the objective nouns (from the tile's description).
  draws), within requirement 3.
- The card's layout details (spacing, alignment of the columns).
