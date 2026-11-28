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
  users, no cache of games.

## Non-goals

- No change to the HTTP routes, the views, the stored format or the rules.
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
- A page that silently stops updating: a stale view served after a move, or
  a subscription that dies when the sign-in token is renewed.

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
- Reading one game row through the Supabase API: 28 KB, 5 to 10 ms.

## Approaches

1. **The database announces, the website refetches (chosen).** A trigger on
   `games` sends `changed` on the game's topic whenever a game row is
   updated; every open page then asks `Game/{id}` again. The server has
   no live-update code at all, an announcement can never be forgotten by a
   code path, and it is sent only once the save is committed.
2. **The server announces through Realtime's REST endpoint, the website
   refetches.** Same for the player; the server keeps an announcer, an HTTP
   call and its failure handling. Its one advantage (the server chooses the
   moment) is only needed if the games cache stays, see below.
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
  empty `search_path`, and is not executable by `anon` or
  `authenticated`.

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
goes. `utils/hub-client.ts` and
`game-page/GamePageSignalRConnection.service.ts` are replaced by one
service of the game page that owns the game's channel:

- **Connect** (page shown, or the mobile app returning to the foreground):
  make sure Realtime has the user's token (`supabase.realtime.setAuth`),
  subscribe to `game:<id>` as a private channel with the presence key set
  to the user's id, and once subscribed track presence and **fetch the game
  once** (a change may have been missed while not subscribed).
- **`changed` received:** fetch `Game/{id}` through the page's existing
  HTTP client, then do what today's `GameStateChanged` handler does: close
  the open workflow and put the fetched view in the store. If two
  `changed` arrive while a fetch is running, one more fetch runs after it
  (never two at once, never a missed last one).
- **Presence:** the list of online users is the keys of the channel's
  presence state, replacing `SetOnlineUsers`, `UserJoinedGame` and
  `UserLeftGame`. A user with the game open in two tabs is online until
  the last tab leaves.
- **Connection state:** the store's `connectionState` becomes a small
  type of the website's own (connecting, connected, disconnecting,
  disconnected) fed by the channel's subscribe status; the selectors that
  read SignalR's enum read it instead. A channel error or time-out shows as
  "connecting" while supabase-js retries, and a successful re-subscribe
  goes through **Connect**'s "fetch the game once" again.
- **Disconnect** (page left, mobile app to the background): untrack,
  unsubscribe, remove the channel.
- `AuthService` no longer hands a token factory to a hub. The builder
  checks, in supabase-js itself, that a renewed sign-in token reaches the
  open Realtime connection without code of ours (tokens last an hour), and
  adds the one line needed if it does not; the report says how it was
  checked.
- The unfinished `enqueueSnackbar` in today's service, which throws
  "Method not implemented" when the connection fails, is not carried over:
  a failed connection leaves the state at "disconnected" and logs a
  warning.

### 4. The server

Deleted: `Live/` (the hub, the announcer, both registries),
`IGameAnnouncer` and the three `Announce` calls in `GamesService`,
`AddSignalR` and `MapHub`, and the acceptance of a token in the query
string in `Auth/SignIn.cs` (it existed only for the hub). `hubs/gaia`
answers 404.

**The games cache goes too.** `CachedGameDataProvider` keeps a game in
memory from its first read until it is saved or until the hub sees the last
user leave the game. Without a hub nobody empties it, and with the database
announcing the change it is a real fault: a page told "changed" can ask for
the game before the server has dropped its cached copy, be answered with
the old state, and stay on it until the next move. `CachedGameDataProvider`
and `AddMemoryCache` are removed; `IProvideGameData` is
`SupabaseGameDataProvider`. The cost is one read of 5 to 10 ms per view
(measured above). It also ends the sharing of one game object between
requests that run at the same time.

### 5. Checks

- **`Server.Test`:** `PushTests` and `AnnouncementTests` are deleted
  with the `Microsoft.AspNetCore.SignalR.Client` package; the hub case of
  `AuthorizationTests` becomes "`hubs/gaia/negotiate` is not found". The
  replay and the 1,354 snapshot answers pass unchanged: recordings hold
  HTTP answers only, never pushes.
- **A new smoke script, `scripts/realtime-smoke.mjs`**, against the local
  stack and the running API (it creates its own two users and game, as
  `api-smoke` does, and removes them):
  1. a signed-out client is refused on `game:<id>`;
  2. two signed-in clients on the game see each other in presence, and one
     leaving disappears for the other;
  3. a real action through the API makes both receive `changed` with the
     game's id within 5 seconds, and `Game/{id}` asked at that moment
     already shows the action's result (the stale-read fault);
  4. a rollback through the API makes both receive `changed`;
  5. a refused action makes nobody receive anything within 2 seconds;
  6. a `changed` broadcast sent by a client is not received by the other;
  7. a user who is not a player of the game still receives `changed`
     (spectators).
  Each case must be seen failing once for the reason it exists (for
  example case 3 with the trigger dropped, case 6 with a permissive insert
  policy), as the earlier smoke scripts were.
- **`api-smoke`:** its hub case becomes "`hubs/gaia/negotiate` answers
  404".
- **`rls-smoke`:** unchanged and still passing (the new policies are on
  another table).
- **For real:** `npm run walk` (its round never reloads the two pages, so
  it only passes if live updates work) and one `npm run walk:full` whose
  recording replays; `npm run check` and the website build.

### 6. Skills

`api-contract` (the live-updates section: topic, event, payload, presence,
the two policies, who announces), `local-dev` (no hub address; the new
smoke), `local-ci` (the smoke list, the test counts), `dev-flow` ("hub
message" becomes "live message" where it lists what makes a change
architectural).

## Decisions the owner may want to revisit

- **The database announces, not the server.** If a reason appears to
  announce from code (for example announcing only some saves), approach 2
  is a small change.
- **The games cache is removed.** Every view reads the database (5 to 10 ms
  locally; a hosted database in another data centre will be slower, to be
  measured in step 6).
- **"Online" is what each browser says about itself.** The presence key is
  chosen by the client, so a signed-in user with technical skill could show
  another user as online. The hub took the id from the token. Nothing but
  the green dot depends on it.
- **Any signed-in user may listen to any game's "changed" pings**, as with
  the hub. The ping carries no game content.
- **Hosted project (step 6):** Realtime must be on, and "allow public
  channels" can be turned off since only private channels are used.

## Left to the builder

- The name and shape of the website's live service and of the connection
  state type.
- Whether the trigger is declared `after update` of any column or of
  `state` only (every save writes `state`).
- How the smoke script performs a real action and a rollback (the helpers
  of `api-smoke` and `recording-smoke` already do both).
