# Backend modernization, step 5: live updates through Supabase Realtime

Date: 2026-11-28. Branch: `develop/upgrade`. Fifth step of the roadmap in
`2026-11-27-backend-step1-playable-on-local-supabase-design.md`. Not
reviewed by the owner before building, on their instruction of 2026-11-27
("keep going until the end of the whole macro-plan, or until you need me").
The decisions the owner may want to revisit are listed at the end.

## Why

A player looking at a game sees it change when somebody moves, and sees
which players are on the game right now. Today the server does both itself,
through a SignalR hub and two lists it keeps in memory (who joined which
game, who is connected). The owner asked for SignalR to go in favour of
Supabase Realtime if possible. It is possible, and it also removes the last
things the server remembers between requests, which is what a container
that may restart or sleep needs (step 6).

## Goal

- No SignalR: not in `Backend/Server`, not in the test projects, not in
  the website (`@microsoft/signalr` leaves `package.json`).
- From a player's seat nothing is lost: an open game page shows a move made
  by anyone within a second or two without reloading, and shows which other
  players have the game open.
- The server keeps nothing in memory between requests: no hub, no lists of
  users, no cache of games (the development-only recorder's per-game locks
  aside).

## Non-goals

- No change to the game's HTTP routes, the views, the stored format or the
  rules. (The hub's own address, `hubs/gaia`, disappears with the hub.)
- No notifications (they stay off, as since step 1).
- No redesign of the game page; its "connected / online" indicators keep
  their meaning.
- No protection against two actions on one game at the same instant (last
  save wins today too). Noted for the owner, not built.

## Anti-goals

- A player's hidden information travelling over a channel. Only "this game
  changed" travels; what the game looks like is fetched by each viewer
  through `Game/{id}`, which already answers each viewer with their own
  view.
- A page that silently stops updating: after a dropped connection (Wi-Fi
  blip, laptop asleep), after the sign-in token is renewed, or because the
  mover's own page waited for a message that never came.

## Checked on the local stack before writing this (throwaway spike)

Realtime v2.177.1 of the local stack, `@supabase/supabase-js` 2.50.2 (the
version the website already has):

- `select realtime.send(payload, event, topic, private)` in the database
  reaches every subscriber of the topic; so does the REST broadcast
  endpoint with the secret key (202).
- On a **private** channel with a select policy on `realtime.messages`
  for `authenticated`: a signed-in client subscribes and receives; a
  signed-out client is refused (`CHANNEL_ERROR`, "Unauthorized"); a
  signed-in client that has **not** called `realtime.setAuth(token)`
  before subscribing is refused the same way.
- With an insert policy limited to `extension = 'presence'`, presence
  works (two clients see each other, a leaving client disappears), and a
  client's own `changed` broadcast is **not** delivered to the others
  (`send` still answers "ok").
- `realtime.send` catches its own errors and raises a warning: a failed
  announcement cannot fail the statement that caused it. `service_role`
  (the role the server writes with) may execute it.
- Reading one game row through the Supabase API: 28 KB, 5 to 12 ms (an
  early-game row; a finished game is measured during this step).
- **A dropped connection is not recovered by the library** (found by the
  spec's reviewer, reproduced by the author): after the socket is closed
  under a subscribed channel, supabase-js 2.50.2 (realtime-js 2.11.15)
  reconnects the socket, but the channel stays `errored` and receives
  nothing, 40 seconds later and for good. A second `subscribe()` on it
  does nothing; removing the channel and creating a new one subscribes at
  once.
- A renewed sign-in token reaches a joined channel without code of ours:
  the library's heartbeat (every 25 seconds) sends the current token (read
  in the library's source by the reviewer; pinned by a smoke case below).

## Approaches

1. **The database announces, the website refetches (chosen).** A trigger on
   `games` sends `changed` on the game's topic whenever a game row is
   updated; every open page then asks `Game/{id}` again. The server has
   no live-update code at all, an announcement can never be forgotten by a
   code path, and it is sent only once the save is committed.
2. **The server announces through Realtime's REST endpoint, the website
   refetches.** Same for the player; the server keeps an announcer, an HTTP
   call and its failure handling. It has no advantage here.
3. **The server pushes each viewer's whole view, as today.** Needs one
   private topic per user per game and policies for them, sends 30 KB
   messages, and keeps the view-per-recipient logic that today sends every
   non-active viewer the view computed for one of them.
4. **The website listens to changes of the `games` table itself.** It
   would need permission to read the rows, which hold every player's hidden
   information. Rejected.

## Design

### 1. The database announces a change

A new migration adds a trigger on `public.games`, after update, for each
row, that calls
`realtime.send(jsonb_build_object('gameId', new.id), 'changed', 'game:' || new.id, true)`.

- The topic of a game is `game:<id>`, the event `changed`, the payload
  `{ "gameId": "<id>" }` (Realtime adds an `id` of its own). Nothing else
  travels.
- After update only. Creating a game announces nothing (nobody can have the
  page of a game that does not exist yet open; the creator is sent to the
  page by the answer to the create request, as today). Deleting a game
  announces nothing, as today. A refused action saves nothing, so announces
  nothing, as today. A rollback updates the row, so it announces.
- The trigger function is in `public`, returns `trigger`, has a fixed
  empty `search_path`, and execute on it is revoked from `public`,
  `anon` and `authenticated`.

### 2. Who may listen, who may speak

Two policies on `realtime.messages` in the same migration, both for the
role `authenticated` and both limited to topics that start with `game:`:

- select: a signed-in user may receive on a game's topic. Signed-out people
  may not (as today: the hub required a signed-in user). Any signed-in user
  may listen to any game (as today: the hub accepted any game id; games are
  watchable by any signed-in user).
- insert, only where `extension = 'presence'`: a signed-in user may say "I
  am here". No policy lets a client insert a broadcast, so only the
  database can say `changed`.

Channels are private (`config.private = true` on the client,
`private = true` in `realtime.send`).

### 3. The website

`@supabase/supabase-js` is already a dependency; `@microsoft/signalr`
goes (`package.json` and `package-lock.json`). `utils/hub-client.ts` and
`game-page/GamePageSignalRConnection.service.ts` are replaced by one
service of the game page that owns the game's channel; the `HubClient`
held by `app/index.svelte`, `app/App.context.ts` and `AuthService` goes,
as do the imports of SignalR's `HubConnectionState` in the store, in
`game-page/store/selectors.ts` and in `utils/selectors.ts`.

**One queue for fetching the game.** Everything below that says "fetch"
means: ask `Game/{id}` through the page's existing HTTP client, never two
requests at once, and if more fetches are asked for while one runs, exactly
one more runs after it. What comes back is handled like this:

- a view that differs from the one in the store (compared as JSON) is
  applied the way today's `GameStateChanged` handler applies one: close
  the open workflow, then `gameUpdated`;
- a view equal to the one in the store is not applied again (applying it
  would throw away a half-built move and replay the turn sound), but the
  page's "loading" marks for an action or a rollback are cleared;
- a failed request keeps the current view, logs a warning and leaves the
  queue usable (the next fetch retries);
- a 404 (the game was deleted) sends the page to `/not-found`;
- on 401 and 403 the HTTP client already navigates away and answers with an
  empty object: nothing is put in the store.

**Who asks for a fetch:**

- the channel, on every `changed`;
- the channel, every time it becomes subscribed (a change may have been
  missed while it was not);
- the page itself, when its own action or rollback was answered as handled.
  Today the mover's page waits for the hub's push to leave "loading"; it
  must not depend on the channel for that.

**The channel:**

- **Connect** (page shown; the browser tab or the mobile app coming back to
  the foreground, which on the web fires at every tab switch) is safe to
  call any number of times: a channel that is subscribed or subscribing is
  kept as it is; otherwise a new one is made. Making one always starts with
  `await supabase.realtime.setAuth()` (without it a signed-in user is
  refused, and a re-made channel must not carry an old token), then
  subscribes to `game:<id>` as a private channel whose presence key is the
  **session's** user id (not the profile's, which may still be loading),
  and on becoming subscribed tracks presence and asks for a fetch.
- **Recovery is ours, not the library's.** When the channel reports
  `CHANNEL_ERROR`, `TIMED_OUT`, or a `CLOSED` the service did not ask
  for, the service logs a warning, removes the channel
  (`supabase.removeChannel`) and makes a new one after 1, 2, 5, then every
  10 seconds until one subscribes. A refused join and a dropped socket look
  the same and are treated the same.
- **Connection state:** the store's `connectionState` becomes a small type
  of the website's own. Subscribed is "connected"; from Connect until
  subscribed, and all through recovery, it is "connecting"; "disconnected"
  is reached only through Disconnect ("disconnecting" on the way).
- **Presence:** the list of online users is the keys of the channel's
  presence state, replacing `SetOnlineUsers`, `UserJoinedGame` and
  `UserLeftGame`. A user with the game open in two tabs is online until
  the last tab leaves.
- **Disconnect** (page left; the mobile app, not the web, going to the
  background): stop any pending recovery, untrack, remove the channel.
- The unfinished `enqueueSnackbar` in today's service, which throws
  "Method not implemented" when the connection fails, is not carried over.

### 4. The server

Deleted: `Live/` (the hub, the announcer, both registries),
`IGameAnnouncer` and the three `Announce` calls in `GamesService`,
`AddSignalR` and `MapHub`, and the acceptance of a token in the query
string in `Auth/SignIn.cs` (it existed only for the hub). `hubs/gaia`
answers 404.

**The games cache goes too.** `CachedGameDataProvider` (in the Engine
library, `Backend/Libraries/Engine/DataAccess/`) keeps a game in memory
from its first read; an entry leaves only when the game is saved or when
the hub sees the last user leave the game. Without a hub, a game that is
looked at and not played stays in memory for ever. The cache also hands the
same game object to requests that run at the same time (an action changes
it in place while a view is being built from it), and it is wrong as soon
as two copies of the server run (step 6 may do that). `CachedGameDataProvider`
and `AddMemoryCache` are removed; `IProvideGameData` is
`SupabaseGameDataProvider`. The cost is one read of about 10 ms per view
(measured above).

### 5. The order of the changes

At every commit the website works against the server of the same commit:

1. The migration (trigger and policies) and the smoke script's cases that
   need nothing else. Nothing changes for the website, which still uses the
   hub.
2. The website switches to the channel. The hub is still there, unused.
3. The server loses the hub, the announcer, the registries, the
   query-string token, with their tests and smoke cases.
4. The cache goes.

### 6. Checks

- **`Server.Test`:** `PushTests` and `AnnouncementTests` are deleted
  with the `Microsoft.AspNetCore.SignalR.Client` package; the hub case of
  `AuthorizationTests` is replaced by a test of its own, outside that
  class of 401 cases: "`hubs/gaia/negotiate` is not found". The
  replay and the 1,354 snapshot answers pass unchanged: recordings hold
  HTTP answers only, never pushes.
- **A new smoke script, `scripts/realtime-smoke.mjs`**, against the local
  stack and the running API. It uses the website's own copy of
  `@supabase/supabase-js` (from `Frontend/ProjectSvelte/node_modules`, so
  the version tested is the version shipped; a clear message if it is not
  installed), makes three users (two players and one who is not in the
  game) and one game, and cleans up after itself, the game before the
  users. Cases:
  1. a signed-out client is refused on `game:<id>`;
  2. two signed-in clients on the game see each other in presence, and one
     leaving disappears for the other;
  3. a real action through the API makes both players receive `changed`
     with the game's id within 5 seconds, and `Game/{id}` asked at that
     moment shows the action's result;
  4. a rollback through the API makes both receive `changed`;
  5. a refused action makes nobody receive anything within 2 seconds;
  6. a `changed` broadcast sent by a client is not received by the other;
  7. the user who is not a player receives `changed` too (spectators);
  8. a client whose session was just refreshed still receives `changed`
     for an action made 30 seconds later (the renewed token reached the
     connection);
  9. the recovery rule of section 3, written in the script as the website
     will write it: after a client's socket is closed under it
     (`client.realtime.conn.close()`), a `changed` for the next action is
     received within 20 seconds.
  Each case must be seen failing once for the reason it exists (case 3
  with the trigger dropped, case 6 with a permissive insert policy, case 9
  without the remove-and-recreate), as the earlier smoke scripts were. It
  belongs with `api-smoke` (it needs the running API), not in `local-ci`.
- **`api-smoke`:** its hub case becomes "`hubs/gaia/negotiate` answers
  404".
- **`rls-smoke`:** unchanged and still passing (the new policies are on
  another table). `npm run supabase:types` is run and is expected to
  leave `db.ts` unchanged (trigger functions are not listed).
- **For real:** `npm run walk` (its round never reloads the two pages, so
  it only passes if live updates work) and one `npm run walk:full` whose
  recording replays; `npm run check` and the website build. By hand, in the
  walk's browser or a script of it: closing the page's socket
  (`supabase.realtime.conn.close()` from the console) and making a move
  from the other player shows the move within 20 seconds without a reload.
  The size and read time of the finished game's row are measured and
  reported.

### 7. Skills

Every place that still describes the hub: `api-contract` (its
description, the table row for live updates, the live-updates section:
topic, event, payload, presence, the two policies, who announces, and the
closing rule that names "a hub message"), `local-dev` (the hub's address
in the table of addresses; the new smoke script beside `api-smoke`),
`dev-flow` ("hub message" where it lists what makes a change
architectural and what a task must carry; "tests the hub's pushes") and its
`references/review-prompts.md` ("hub message", twice). `local-ci` is
checked for anything that names the hub and otherwise left alone.

## Decisions the owner may want to revisit

- **The database announces, not the server.** If a reason appears to
  announce from code (for example announcing only some saves), approach 2
  is a small change.
- **The games cache is removed.** Every view reads the database (about
  10 ms locally; a hosted database in another data centre will be slower, to be
  measured in step 6).
- **The website's Supabase library stays at 2.50.2** and the website
  recovers a dropped connection itself. The current release is 2.119; it
  may recover by itself, which would make that code unnecessary. Upgrading
  it belongs to the website wishlist.
- **One extra request per viewer per move**, and one after each own move.
- **"Online" is what each browser says about itself.** The presence key is
  chosen by the client, so a signed-in user with technical skill could show
  another user as online. The hub took the id from the token. Nothing but
  the green dot depends on it.
- **Any signed-in user may listen to any game's "changed" pings**, as with
  the hub. The ping carries no game content.
- **Hosted project (step 6):** Realtime must be on, and "allow public
  channels" can be turned off since only private channels are used.

## Left to the builder

- The name and shape of the website's live service, of the fetch queue and
  of the connection state type.
- Whether the trigger is declared `after update` of any column or of
  `state` only (every save writes `state`).
- How the smoke script performs a real action and a rollback (the helpers
  of `api-smoke` and `recording-smoke` already do both).
