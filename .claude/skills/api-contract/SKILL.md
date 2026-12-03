---
name: api-contract
description: Use when adding or changing a backend route, endpoint, ViewModel, Realtime channel or event, an enum the website reads; when the app needs a field or endpoint the backend does not expose yet; when a Supabase table, column or policy changes, or a C# model mapped to a table changes; when a plan task names this skill; or when src/lib/dto/ or src/lib/supabase/db.ts appears in a diff.
---

# API contract

The backend and the website (`Frontend/Web`) share no code, and almost nothing is
generated: three contracts are kept in step by hand, and no build, test or
workflow fails when they drift. A change to one side of a contract ships
with the other side in the same commit, and the proof is reading the two
sides next to each other.

| Contract | Backend side | Website side (`Frontend/Web/src/`) |
|---|---|---|
| HTTP | endpoints in `Backend/Server/Games/*Endpoints.cs` and `Backend/Server/Users/UsersEndpoints.cs`, `*ViewModel` classes in `Backend/Libraries/ViewModels`, enums in `Backend/Libraries/Engine/Enums` | `lib/dto/interfaces.ts`, `lib/dto/enums.ts` (their only home: nothing else defines these types), the route strings in `lib/server/api.ts` and the remote functions in `lib/remote/` that use them |
| Live updates | the migration `supabase/migrations/20261128064139_game_changed_broadcast.sql` (no server code) | `lib/game-page/GamePageLive.service.ts` |
| Database | C# models with `[Table]`/`[Column]` attributes (`Backend/Libraries/Core/Model`) | `lib/supabase/db.ts`, generated from the Supabase project |

## 1. HTTP: endpoints and ViewModels

- **The URL is the route string.** Each route is declared explicitly in a
  `*Endpoints.cs` file: `users.MapGet("Search/{filter}", Search)` in the
  group `api/Users` answers `api/Users/Search/{filter}`. The C# method name is
  not the URL: renaming the method changes nothing for the app, editing the
  string does. Only the website's server-only API module, `lib/server/api.ts`, knows the C# server's address and routes (the browser never calls it): it writes URLs as string literals, so find the callers with
  `grep -rn "api/<Group>/<Route>" Frontend/Web/src` and
  change them in the same commit. Also grep before deleting a route: a caller
  left behind compiles and fails only when its page is used.
- **Who may call.** Authorization is set where the route is declared: on a
  group (`MapGroup("api/Users").RequireAuthorization()`) or on a single
  endpoint (`UserGames`). A route with neither is anonymous (`AllGames`,
  `Game/{id}`, where a token, when sent, picks the viewer). A new anonymous
  route returns a ViewModel that names its fields, never a model class: a
  model gains private fields later.
- **Names.** `XxxViewModel` in C# is `XxxDto` in `lib/dto/interfaces.ts`
  (`UserViewModel` is `UserInfoDto`). JSON goes through `System.Text.Json`
  (`Backend/Server/Json/ServerJson.cs`) with camelCase names: `FirstName`
  arrives as `firstName`. A C# `DateTime` arrives as an ISO string, a nullable
  type as `null`, not as a missing key, except a member marked
  `[JsonIgnore(Condition = WhenWritingNull)]` or `WhenWritingDefault`: it is
  left out of the JSON when empty, and its mirror in `lib/dto/interfaces.ts`
  is optional (`?:`), as for `MoveEventViewModel` and
  `GameBaseViewModel.Expansion`. The two polymorphic members,
  `PendingDecisionViewModel` and `NotificationViewModel`, name each subclass
  with `[JsonDerivedType]` and write no type discriminator.
- **Enums travel as numbers.** `lib/dto/enums.ts` mirrors the enums the app
  reads, by member order and explicit values: those of
  `Backend/Libraries/Engine/Enums` (find one by `grep -rn "enum <Name>"`,
  the file name can differ: `RaceSelectionMode` is in
  `FactionSelectionMode.cs`) and `NotificationType` of
  `Backend/Libraries/Core/Model`. Not every C# enum has a mirror, and
  `BrainstoneLocation` and `SortableIncomeType` exist only in the app. A
  member added in the middle on one side shifts every later value on that
  side only.
- **Actions.** The app posts player actions to
  `api/GaiaProject/Action/{gameId}` as free-form JSON (a `JsonElement`
  that `Backend/Server/Games/ActionReader.cs` reads by its `Type`), built in `lib/game-page/workflows/` with PascalCase keys such as
  `Type: ActionType.<...>`. A new or changed `*ActionViewModel` changes the
  workflow that builds it.
- **Filling a ViewModel.** Plain static functions under
  `Backend/Server/Games/Views` (and `Users/UserViews.cs`) build the views. A
  new ViewModel property stays at its default value until a line there
  assigns it, and nothing warns: the replay and snapshot tests are what
  notice.

## 2. Live updates: Supabase Realtime

The contract, on both sides: topic `game:<id>`; event `changed`; payload
`{ "gameId": "<id>" }`; channels are private; the presence key is the
session's user id.

- **Only the database announces.** The trigger `games_announce_changed` (after
  every update of a game) calls `announce_game_changed()`, which broadcasts
  `changed` on the game's topic. The API sends nothing and has no hub.
- **Two policies on `realtime.messages`**, in the same migration: select for
  signed-in users on topics like `game:%` (so they receive), and insert for
  signed-in users on those topics only with `extension = 'presence'` (so
  they can say who is here). No policy lets a client insert a broadcast:
  nobody but the database can say `changed`.
- **The website's side** is `lib/game-page/GamePageLive.service.ts` (the channel,
  presence, the connection state) and `lib/game-page/GameFetchQueue.ts` (one fetch of the
  game at a time after a ping, through the `getGameBySlug` remote function). A ping carries no game content: the page
  fetches the game from the website's server, which calls the C# server.
- **The website recovers a dropped channel itself.** The service does not
  rely on the library to bring a dropped channel back: when the channel
  reports an error, a timeout or a close nobody asked for, it makes a new
  channel after 1, 2, 5 and then every 10 seconds until one subscribes
  (`scripts/realtime-smoke.mjs` case 9 checks this rule against the
  website's own `@supabase/supabase-js`).
- A renamed topic, event or payload field breaks nothing at build time: the
  ping is simply never received. Change the migration and the service
  together, and check the payload against what the handler reads.

## 3. Database: Supabase tables

- **A new table needs its rights granted in the same migration.** A hosted Supabase project hands no table rights to the API roles by itself; the local stack does, so a missing grant only shows after a deploy ("permission denied for table …"). Grant `service_role` what the server needs and `authenticated` only what the website does with the user's own rights (see `supabase/migrations/*_table_grants.sql`); signed-out visitors get nothing.
- The schema lives in `supabase/migrations/`, changed by a new migration
  file (`pnpm exec supabase migration new <name>`), never by editing an applied
  one. Apply a new migration locally with `pnpm exec supabase migration up`,
  which keeps the data; `pnpm supabase:reset` wipes it and is only for a
  database that must be rebuilt, since the local database is shared by every
  checkout of the repository. `lib/supabase/db.ts` is its
  generated record on the app side, regenerated and committed in the same
  commit as every schema change:

  ```bash
  cd <repo> && pnpm supabase:types
  ```

  Never edit `db.ts` by hand, and never run a Supabase command against a
  hosted project (no `link`, `db push`, `--linked`). Then read
  `git diff Frontend/Web/src/lib/supabase/db.ts`: only the tables and
  columns the change intends may move.
- The backend reads tables through C# models: `[Table("profiles")]` on the
  class, `[PrimaryKey("id")]` and `[Column("first_name")]` on the
  properties, with the column names exactly as in `db.ts`. The models are in
  `Backend/Libraries/Engine/DataAccess/Rows` (games, notes, initial game
  state) and `Backend/Libraries/Core/Model/User.cs`. A property
  without `[Column]` is not read from the table. A renamed column compiles
  and comes back empty.
- `games.state` and `initial_game_states.state` hold the game as plain
  JSON written by `GameDocumentSerializer`
  (`Backend/Libraries/Engine/DataAccess`), the one place that knows the
  stored format:
  - Stored members: settable properties (a non-public setter only with
    `[JsonInclude]`) and public fields, by their C# names. A property
    without a setter is never stored, whatever its type: it is computed.
  - Members marked `WhenWritingNull` or `WhenWritingDefault` are left out
    of the document when null or false. A missing member reads back as its
    initialiser: a game that ended is stored with `Actions` null, and reads
    back with an empty list, which code such as `Clone()` relies on.
  - Three polymorphic families (player actions, pending decisions, incomes)
    carry a `$type` member holding the class name. A new subclass must be
    added to its base class's `[JsonDerivedType]` list; a test fails
    otherwise.
  - Changing a stored class changes the format of games already saved. The
    round-trip tests and the recordings are what notice.
- The server uses the secret key and bypasses row level security. The website
  uses the publishable key and only reaches what a policy allows, so row
  level security is part of the contract: a table the app reads needs a
  policy that lets the signed-in user select those rows (today only the
  user's own `profiles` row), and a table only the backend may touch needs
  none. Policies are part of a migration: name the policy the change needs.
- **The keep-awake job** (migration `..._keep_awake.sql`) is database-only: the
  function `private.keep_awake()` and the pg_cron job `keep-awake` (every 10 minutes) live
  in the `private` schema, which the API does not expose, so nothing of it is in
  `db.ts` or callable through the REST API, and no website or server code reads it.
  It sends one GET with pg_net to the address in the Vault secret
  `keep_awake_url` (the server's `/healthz/db`). The address is not in the repository: a
  hosted project gets it with `select vault.create_secret('https://<service>/healthz/db', 'keep_awake_url');`
  and a local stack has no such secret, so it pings nothing. Never leave a test secret
  in the local stack.

## 4. Check what can be checked

```bash
cd <repo> && dotnet build ./Backend/Server/ --configuration Release
cd <repo>/Frontend/Web && pnpm check
```

```bash
cd <repo> && dotnet test ./Backend/Test/Server.Test/ --configuration Release
```

The replay test fails when a change alters what `Game/{id}` or `Action`
answer for a recorded game, and the snapshot tests (stored answers under
`Backend/Test/Server.Test/Snapshots/`) fail when any other route's answer
changes; a missing or unused snapshot file fails too. A deliberate change of
what a route answers means updating its snapshot in the same commit:
`UPDATE_SNAPSHOTS=1 dotnet test ./Backend/Test/Server.Test/ --configuration Release`,
then read the diff of the snapshot files. The update run ends with a failure by
design ("snapshots were written, nothing was checked"): it checks nothing, so
follow it with a normal run. A change that breaks a recorded game
means re-recording, in the same commit: `pnpm walk`, delete the old file in
`Backend/Test/Server.Test/Recordings/`, then
`pnpm recording:add <game id> <name>` under the same name. A recording made by a person playing (any other than
`opening-2p`; the full games come from `pnpm walk:full`) cannot be
regenerated by the plain walk; a deliberate contract change
that breaks it needs a new play-through, so say so to the owner before making
such a change.

`GET /healthz` (200 `ok`, for hosts that check the container is up) is outside the contract with the website: the website never calls it, and a change to it needs no website change. `GET /healthz/db` (200 `ok` after a count of the games table, 503 when that read fails) is outside the contract in the same way: it is for keep-awake pings, and the website never calls it.

The last commit that still contains the old server (`Backend/Endpoint`) and the side-by-side tests is `ef9d14a30afb9d182c9a92a139cdc5601e64fda1`: from a checkout of that commit, any recording can be replayed against the old server.

Each of the first two proves one side is consistent with itself, never that
the two agree.
For that, reread the changed pair side by side, then call the route in the
running app (`local-dev`) or say in the report that it was not called.

## For plan writers

A task that touches an API route, a ViewModel, a Realtime channel or event, a C# model
mapped to a table or the Supabase schema carries this line, so the skill
fires during execution without relying on its description:

> Follow the `api-contract` skill: both sides of the contract in this
> task's commit.

## Common mistakes

| Mistake | What happens |
|---|---|
| Editing a route string "for clarity" | The URL changes; the app's string literal still compiles and gets a 404 |
| Deleting a route without grepping the app | A button that fails only when someone clicks it |
| Adding an enum member in the middle | Every later value means something else on the other side |
| New ViewModel property, no line assigning it in `Backend/Server/Games/Views` | The field arrives as `null` or `0`, with no error anywhere; only the replay and snapshot tests notice |
| Editing `db.ts` by hand to match a planned column | The types say the column exists; the database does not |
| C# model property without `[Column]` | Always empty, although the row has the value |
| New table read from the app, no select policy | Empty result, no error: row level security hides the rows |
| "It builds on both sides, so the contract holds" | Neither build looks at the other side |
