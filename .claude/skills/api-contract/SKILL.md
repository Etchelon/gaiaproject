---
name: api-contract
description: Use when adding or changing a backend route, endpoint, ViewModel, SignalR hub message or an enum the Svelte app reads; when the app needs a field or endpoint the backend does not expose yet; when a Supabase table, column or policy changes, or a C# model mapped to a table changes; when a plan task names this skill; or when src/dto/ or src/supabase/db.ts appears in a diff.
---

# API contract

The backend and the Svelte app share no code, and almost nothing is
generated: three contracts are kept in step by hand, and no build, test or
workflow fails when they drift. A change to one side of a contract ships
with the other side in the same commit, and the proof is reading the two
sides next to each other.

| Contract | Backend side | App side (`Frontend/ProjectSvelte/src/`) |
|---|---|---|
| HTTP | endpoints in `Backend/Server/Games/*Endpoints.cs` and `Backend/Server/Users/UsersEndpoints.cs`, `*ViewModel` classes in `Backend/Libraries/ViewModels`, enums in `Backend/Libraries/Engine/Enums` | `dto/interfaces.ts`, `dto/enums.ts`, and the callers of `http.get/post/put/delete` |
| Live updates | `Backend/Server/Live/GaiaHub.cs` | `game-page/GamePageSignalRConnection.service.ts` |
| Database | C# models with `[Table]`/`[Column]` attributes (`Backend/Libraries/Core/Model`) | `supabase/db.ts`, generated from the Supabase project |

## 1. HTTP: endpoints and ViewModels

- **The URL is the route string.** Each route is declared explicitly in a
  `*Endpoints.cs` file: `users.MapGet("Search/{filter}", Search)` in the
  group `api/Users` answers `api/Users/Search/{filter}`. The C# method name is
  not the URL: renaming the method changes nothing for the app, editing the
  string does. The app writes URLs as string literals, so find the callers with
  `grep -rn "api/<Group>/<Route>" Frontend/ProjectSvelte/src` and
  change them in the same commit. Also grep before deleting a route: a caller
  left behind compiles and fails only when clicked.
- **Who may call.** Authorization is set where the route is declared: on a
  group (`MapGroup("api/Users").RequireAuthorization()`) or on a single
  endpoint (`UserGames`). A route with neither is anonymous (`AllGames`,
  `Game/{id}`, where a token, when sent, picks the viewer). A new anonymous
  route returns a ViewModel that names its fields, never a model class: a
  model gains private fields later.
- **Names.** `XxxViewModel` in C# is `XxxDto` in `dto/interfaces.ts`
  (`UserViewModel` is `UserInfoDto`). JSON goes through `System.Text.Json`
  (`Backend/Server/Json/ServerJson.cs`) with camelCase names: `FirstName`
  arrives as `firstName`. A C# `DateTime` arrives as an ISO string, a nullable
  type as `null`, not as a missing key. The two polymorphic members,
  `PendingDecisionViewModel` and `NotificationViewModel`, name each subclass
  with `[JsonDerivedType]` and write no type discriminator.
- **Enums travel as numbers.** `dto/enums.ts` mirrors the enums the app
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
  that `Backend/Server/Games/ActionReader.cs` reads by its `Type`), built in `game-page/workflows/` with PascalCase keys such as
  `Type: ActionType.<...>`. A new or changed `*ActionViewModel` changes the
  workflow that builds it.
- **Filling a ViewModel.** Plain static functions under
  `Backend/Server/Games/Views` (and `Users/UserViews.cs`) build the views. A
  new ViewModel property stays at its default value until a line there
  assigns it, and nothing warns: the replay and snapshot tests are what
  notice.

## 2. Live updates: the hub

- Server to app: the constants at the top of `GaiaHub` (pushed through
  `IGameAnnouncer`/`HubAnnouncer`)
  (`GameStateChanged`, `SetOnlineUsers`, `UserJoinedGame`,
  `UserLeftGame`) are the message names; the app subscribes with the same
  words as string literals, `connection.on("GameStateChanged", ...)`.
- App to server: the public methods of `GaiaHub` (`JoinGame`,
  `LeaveGame`) are called by name, `hub.send("JoinGame", gameId)`.
- A renamed constant or method breaks nothing at build time: the message is
  simply never received. Change both files together, and check the payload
  type against the Dto the handler expects.

## 3. Database: Supabase tables

- The schema lives in `supabase/migrations/`, changed by a new migration
  file (`npx supabase migration new <name>`), never by editing an applied
  one. Apply it locally with `npm run supabase:reset`. `db.ts` is its
  generated record on the app side, regenerated and committed in the same
  commit as every schema change:

  ```bash
  cd <repo> && npm run supabase:types
  ```

  Never edit `db.ts` by hand, and never run a Supabase command against a
  hosted project (no `link`, `db push`, `--linked`). Then read
  `git diff Frontend/ProjectSvelte/src/supabase/db.ts`: only the tables and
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
- The server uses the secret key and bypasses row level security. The app
  uses the publishable key and only reaches what a policy allows, so row
  level security is part of the contract: a table the app reads needs a
  policy that lets the signed-in user select those rows (today only the
  user's own `profiles` row), and a table only the backend may touch needs
  none. Policies are part of a migration: name the policy the change needs.

## 4. Check what can be checked

```bash
cd <repo> && dotnet build ./Backend/Server/ --configuration Release
cd <repo>/Frontend/ProjectSvelte && npm run check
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
means re-recording, in the same commit: `npm run walk`, delete the old file in
`Backend/Test/Server.Test/Recordings/`, then
`npm run recording:add -- <game id> <name>` under the same name. A recording made by a person playing (any other than
`opening-2p`; the full games come from `npm run walk:full`) cannot be
regenerated by the plain walk; a deliberate contract change
that breaks it needs a new play-through, so say so to the owner before making
such a change.

The last commit that still contains the old server (`Backend/Endpoint`) and the side-by-side tests is `ef9d14a30afb9d182c9a92a139cdc5601e64fda1`: from a checkout of that commit, any recording can be replayed against the old server.

Each of the first two proves one side is consistent with itself, never that
the two agree.
For that, reread the changed pair side by side, then call the route in the
running app (`local-dev`) or say in the report that it was not called.

## For plan writers

A task that touches an API route, a ViewModel, a hub message, a C# model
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
