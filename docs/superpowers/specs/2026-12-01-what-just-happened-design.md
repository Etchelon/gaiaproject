# What just happened: move animations, announcements, a recap and an icon log

Date: 2026-12-01. Branch: `feat/what-just-happened` (from `main`, one draft pull request).

## Intent

A player looking at a game should understand at a glance what the last move did. Today a move lands as a silent
swap of the whole board: the server says "changed", the page fetches the game again and replaces it
(`GamePageStore.gameUpdated`), and the only trace is a line of English in the log, which keeps the last 30 entries.

Three things fix that, all fed by the same source:

1. **The board shows the move.** The pieces a move changed are animated and highlighted.
2. **The status bar announces it.** "<player name in their colour> <what they did>".
3. **The log reads at a glance.** Icons instead of sentences ("Gained 2 [ore]", "Founded federation [token]"), and a
   "load more" button that opens the whole log.

A player who was away for several moves gets a "while you were away" recap instead of a replay.

## Goals

- Live play (the page is open and visible): every move that arrives is animated, the viewer's own included (it comes back
  through the same fetch as anyone else's).
- Coming back: the server remembers, per player and game, the last move the player saw. On opening the game (or
  returning to its tab) with exactly 1 unseen move, that move is animated as if it had just arrived; with 2 or more, the
  recap opens.
- One source of truth for animations, announcements, recap and log: structured move events recorded by the engine.

## Non-goals

- Sounds.
- Animating a rollback: after a rollback the board is shown as it is, with no animation and no recap.
- Structured events for old games: games played before this change keep their text log (there are no real users yet,
  so nothing is backfilled). Their moves get no animation, the text log still shows.
- A step-through replay of missed moves (option B of the brainstorm, rejected by the owner: too slow).

## Anti-goals (a failure even if it works)

- Play feels slower: a move's animation must never hold up the next action. The whole move plays in at most about
  1.5 seconds and the viewer's buttons are usable during it.
- The board, the log and the announcement disagree about a move.
- A recap after every move in normal play.

## Approaches considered

1. **Chosen: the engine records each move as a list of small structured events** ("building placed: hex 42, mine",
   "gain: 2 ore", "tech tile taken: …"), in the order it applies them. The log, the announcement, the recap and the
   animations all read them. Costs the largest server change; gives the real order of a move's steps and per-move data
   for the recap.
2. Rejected: **the page compares the board before and after** (spot the difference). No server change for animations,
   but no order of steps, no per-move split for the recap ("click a line to light up its pieces" impossible), guesswork
   on lost planet, swapped buildings and federations, and the icon log needs server changes anyway.
3. Rejected: **events for the log, comparison for animations.** Two sources that can disagree.

## Behaviour

### Live play

- A fetch that brings one new move: its events play as animations, one after another in the order the engine applied
  them, the whole move capped at about 1.5 seconds. Examples:
  - a mine flies from the player's box to its hex;
  - an upgrade: the old building flies back to the player's box, the new one flies from the box to the hex;
  - a power or QIC action: an action token drops onto the action space;
  - a tech tile flies from its stack to the player's box, then the player's marker on that research track steps up;
  - a federation: the satellites appear, the federation's buildings glow, the chosen token flies from its stack to the
    player's box.
- Numbers in the player boxes (resources, power bowls, planet-type counts, victory points and the other counts) count
  up or down to their new value, with a short green flash when they rise and red when they fall. This is a display
  effect on any change of a shown number (old value to new value), not driven by events: it cannot disagree with the board.
- Highlights: every piece the move changed glows; the glow fades after about 3 seconds, and a faint outline stays on
  the last move's pieces until the next move arrives.
- Status bar: the announcement starts with the animation and stays 3 seconds in total, then hands over to whatever the
  bar would show otherwise ("You should take an action", etc.). If it is the viewer's turn, the command buttons appear at
  once: only the message text waits. Format: the player's name in their race colour, then the move's short description
  with icons.
- Phones: the map and the player boxes are on different screens. Only what is on screen animates; the announcement
  plays either way.
- Reduced motion (the device's setting): nothing flies or counts; changed pieces appear in place with the glow, numbers
  change with the flash only.

### Coming back ("while you were away")

- The server keeps, per player and game, the id of the last move the player has seen.
- A move counts as seen when the page has shown a game state containing it while the tab was visible. The page reports
  it to the server (see Contract). A hidden tab keeps applying updates but reports nothing.
- Opening the game, or the tab becoming visible again: count the moves after the last seen one.
  - 0: nothing.
  - 1: animate it as in live play (with the announcement).
  - 2 or more: open the recap.
- The recap is a pop-up listing the missed moves, oldest first, one line per move in the icon-log format, the player's
  name in their colour. Behind it every piece changed by any missed move glows. Clicking a line lights up only that
  move's pieces. Closing the pop-up clears the glow and marks everything seen.
- Spectators (viewers who are not players) have no last-seen record: no recap, live animations only.
- After a rollback that removed moves, the stored last-seen id is clamped to the last move that still exists.

### The log

- Each entry is drawn from its events with icons: resources (credits, ore, knowledge, QIC, power, VP: the images in
  `Frontend/Web/static/assets/Resources/Markers/`), buildings, tech tiles, federation tokens, boosters, tracks.
  Entries without events (old games, system messages such as "Income Phase") keep their text.
- The text of an entry stays the server's message where events cannot say it better; the builder decides per event
  kind, aiming at "Gained 2 [ore]" rather than "gains 2 ore".
- A "load more" button after the last shown entry opens a large dialog with the whole log, newest first, same entry
  component, same rollback button for the creator. The dialog fetches the whole log when it opens (spinner while
  loading, an error line with "retry" on failure).
- What is a move: a top-level log group with an action id (the grouping `LogViews.Logs` already does). Decisions other
  players take because of it (charging power, Taklons' brainstone, etc.) are sub-entries of that move, as today, and
  animate with it.

## Design

### Engine: move events

- A new model type, e.g. `MoveEvent` (name is the builder's), with a kind and the fields that kind needs, saved on
  `GameLog` as a list in application order, inside `games.state` (no new table for events). Sub-logs carry their own events.
- Events are recorded where effects are applied (`ActionEffectsApplier` and the `ApplyTo` of the effects, `LogGain`,
  `LogCost`), so the order is the order the engine applied them.
- Starting set of kinds (the builder may split or merge, the rule is: **every change a player can see on the map, the
  research board, the scoring board or a player box is covered by an event**):
  - building placed (hex, building type), building upgraded (hex, from, to), buildings swapped (Ambas: two hexes),
    gaiaformer placed, planet turned Gaia (Gaia phase), lost planet placed, space station placed;
  - federation formed (buildings, satellites, token), federation token taken, federation token used or rescored;
  - research step (track, from level, to level), tech tile taken (standard or advanced, covered tile);
  - action space used (power, QIC, race, booster, tech tile, planetary institute, academy), round booster taken and
    returned, passed;
  - resource changed (credits, ore, knowledge, QIC, VP, with the amount and the reason/source the engine already
    knows), power charged (amount, VP paid), power moved between bowls (count, from, to: burn, Gaia area), brainstone moved;
  - navigation range and terraforming cost changed;
  - Automa turns: the same kinds for what the Automa does (its only `RawStateChangeEffect` is in `AutomaTurnActionHandler`).
- Events carry only what the board shows publicly; they never reveal what the game views hide from a viewer.
- A rollback replays the game from its initial state (`GetGameAtAction`), so events are rebuilt with it.

### Server

- `GameLogViewModel` and `GameSubLogViewModel` gain the events list (a view model per event kind or one flat shape:
  the builder's call, following `api-contract`).
- The game state view (`Game/{id}`, `GameBySlug/{slug}`) gains the viewer's last-seen move id (null for spectators and
  signed-out viewers) and the id of the latest move.
- New route: the whole log of a game, optionally only after a given action id (used by the dialog and by a recap
  longer than the 30 entries the game state carries). Same visibility rules as `Game/{id}`.
- New route: mark seen (game id, action id), players of the game only, signed in. Ignores an id lower than the stored one.
- Database: a table like `game_notes`, e.g. `game_last_seen (game_id, user_id, action_id, updated_at)`, primary key
  `(game_id, user_id)`, row level security on (own rows only), written and read by the server.

### Website

- An animation layer on the game page: on `gameUpdated` it compares the moves of the shown state with the new one,
  takes the new moves' events and plays them (or opens the recap). No new library: Svelte transitions and the Web
  Animations API.
- Fly-from and fly-to positions come from the board elements themselves: hexes, action spaces, research steps, tile
  stacks, federation stacks and player boxes get a stable marker the layer can find.
- The status bar reads the announcement from the store (move player, race colour, short text with icons) for 3 seconds.
- The log components render events with icons, with the text fallback; the "load more" dialog uses the existing
  `Dialog` (large).

## Contract changes (api-contract applies to each)

- Engine model: `GameLog` gains the events list (stored JSON of `games.state`).
- ViewModels: `GameLogViewModel`, `GameSubLogViewModel`, `GameStateViewModel` change; new view models for events.
- Routes: whole log, mark seen.
- Supabase: new table `game_last_seen`, its policy and grants; `Frontend/Web/src/lib/supabase/db.ts` regenerated.
- Website: `src/lib/dto/`, `src/lib/server/api.ts`, `src/lib/remote/game.remote.ts`.

## Testing

- Engine (`Backend/Test/Engine.Test`, test-first): for each action type, the events recorded and their order.
- Server (`Backend/Test/Server.Test`): snapshots regenerated (the views change), the two new routes including
  authorization, the not-found game and the spectator, the last-seen clamp after a rollback.
- Website: `pnpm check`, `pnpm build`, and the running site (`local-dev`): a two-browser game showing a live move
  animated on both sides, a recap after two moves played while one browser was closed, the log dialog.

## Left to the builder

- Event names and exact fields, the view model shape, durations and easing within the limits above, the visual
  design of glow and outline, icon sizes, where in the code the animation layer lives.

## Open question for the owner

- **Several moves in one fetch during live play.** The rule "2 or more unseen moves open the recap" also fires in live
  play when two moves land in one fetch: in a solo game the Automa answers in the same request as the player's move,
  and in a fast 4-player game two moves can arrive together.
