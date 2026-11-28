# Backend modernization, step 3: the fresh shell

Date: 2026-11-28. Branch: `develop/upgrade`. Third step of the roadmap in
`2026-11-27-backend-step1-playable-on-local-supabase-design.md`. Not
reviewed by the owner before building: on 2026-11-27, with step 1 under way,
they wrote "keep going until the end of the whole macro-plan, or until you
need me", which waives the owner's review of the later steps' specs. Every
decision here is therefore the author's call; the ones the owner is most
likely to want a say in are listed at the end.

## Why

The owner wants the server modern and lean: plain current .NET instead of
AutoMapper and Newtonsoft, and nothing that is only there because it was
there in 2022. The outer layer of the server (`Backend/Endpoint`, about
3,000 lines: startup, controllers, mapping from the game to what the website
shows, the live-update hub) is the part that carries those dependencies and
that style. The game rules (`Backend/Libraries/Engine`) are not touched by
this step.

Step 2 made this rewrite checkable: recorded games are replayed against the
API and every answer is compared.

## Goal

A new server project, `Backend/Server`, replaces `Backend/Endpoint`. The
website does not change and cannot tell the difference: same addresses, same
JSON, same status codes, same live updates. When the replay test and the
other contract checks pass against the new project, the old one is deleted,
together with AutoMapper, the MVC-Newtonsoft bridge and whatever only it
used.

## Non-goals

- No change to the game rules, the stored game format, the database schema
  or the website. (The stored format is step 4; live updates through
  Supabase Realtime are step 5; hosting is step 6.)
- No new feature. Notifications stay switched off exactly as they are now
  (the routes exist and answer as today). This overrides the roadmap's
  remark that they "come back with the fresh shell": bringing them back is a
  feature, and a rewrite that must prove sameness is the wrong place for it.
  The notification calls the old shell made around a move are not carried
  over either, and must come back with notifications: marking a game's
  notifications read after a handled move (`SetNotificationsForGameRead`,
  which the old `HandleAction` called for the user after every move), and the
  "delayed notification" calls for offline players, ended games and deleted
  games (they were already no-ops).
- No redesign of the HTTP contract: route names, casing, enums as numbers
  and the shape of every answer stay, including their oddities.
- The ViewModel classes (`Backend/Libraries/ViewModels`) keep their shape:
  they are the contract.

## Anti-goals

- A contract difference "fixed" by loosening the comparison. The only
  accepted differences are the ones step 2 already ignores (`$type`, the
  wall-clock instants) and the rows of the "Deliberate differences" table
  below.
- A period in which neither server works. The old project stays buildable
  and runnable until the last task deletes it.

## Design

### 1. The new project

- `Backend/Server` (`Microsoft.NET.Sdk.Web`, .NET 11, nullable reference
  types on, file-scoped namespaces), assembly and root namespace
  `GaiaProject.Server`. It references `Engine`, `Core`, `Common` and
  `ViewModels`, and these packages only: JWT bearer authentication and the
  Supabase client (which it needs to hand to the existing data providers).
  No AutoMapper, no Newtonsoft, no MoreLinq.
- Minimal APIs, grouped per area, one small file per group, in place of the
  controllers. Startup in one `Program.cs` that reads as a list of what the
  server is made of.
- It listens on the same local address (`http://localhost:5080`) with the
  same settings names (`Database:ProjectUrl`, `Database:SecretKey`,
  `Authentication:ValidIssuer`, `Authentication:ValidAudience`,
  `Recording:Directory`), so the website, the scripts and the skills keep
  working once it takes over the launch command.

### 2. The contract it must keep

Everything the website calls, with today's behaviour:

| Area | Routes |
|---|---|
| Games | `GET api/GaiaProject/UserGames`, `AllGames`, `Game/{id}`, `RollbackGameAtAction/{id}`, `GetNotes/{gameId}`; `POST CreateGame`, `Action/{gameId}`; `PUT SaveNotes/{gameId}`; `DELETE DeleteGame/{id}` |
| Users | `GET api/Users/Get/{id}`, `Search/{filter}`, `CountUnreadNotifications`, `GetUserNotifications`; `PUT SetNotificationRead/{id}` |
| Live updates | the SignalR hub at `hubs/gaia`: client methods `JoinGame`, `LeaveGame`; server messages `GameStateChanged` (a JSON string holding the game view of the receiving player), `SetOnlineUsers`, `UserJoinedGame`, `UserLeftGame` |

**Who may call what** stays as it is. Everything needs a signed-in user
except `AllGames` and `Game/{id}`; `Game/{id}` still reads a token when
one is sent, to pick the viewer. Rollback and delete stay creator-only.
`UserGames` keeps its optional `userId` (any signed-in user may list
another user's games), `SetNotificationRead` keeps not checking ownership,
the hub needs a signed-in user and `JoinGame` accepts any game id.
Authorization uses the default scheme, so the test sign-in can take over.
Row level security is not involved: no table changes and the server keeps
the secret key.

**Parameters and their defaults**, exactly: `UserGames?kind=&userId=`
(`waiting`, `finished`, any other value means active); `AllGames?kind=&page=0&pageSize=10`
(`active`, any other value means finished); `kind` itself is required on
both: without it the old server answers a 400 validation problem (the
website always sends it); `Search/{filter}?includeSelf=false`
(fewer than 2 characters answers `[]`); `RollbackGameAtAction/{id}?actionId=`
(missing means 0, which answers 400 with the JSON string
`"Action Id must be greater than 0"`); `GetUserNotifications?earlierThan=&alsoUnread=`
(the app never sends `alsoUnread`: it must stay optional).

**Answers that are easy to get wrong:**
- `CreateGame` answers the game id as `text/plain`; its 400 for a creator
  without a username is the text `Choose a username first.`
- `GetNotes` answers `text/plain`, and **204 with no body** when there are
  no notes; `Users/Get` of an unknown user is also 204. The app turns 204
  into null.
- `SaveNotes` with `{ "notes": null }` answers 400. This and every other
  400 the framework produces by itself (`application/problem+json`, with a
  trace id that changes per request) is compared by status and content type
  only.
- A refused move is a **200** with `{ handled: false, errorMessage }`.
- The 400 and 401 bodies of rollback and delete are the message as a JSON
  string, sent as `application/json`. The app never shows them (every 401
  sends it to the unauthorized page), but the replay compares them.
- 404 and 5xx bodies are not contract (the app only looks at the status);
  only their status is compared.
- CORS: the same origin list and `AllowCredentials` as the old
  `Program.cs`.

**JSON.** Written by `System.Text.Json` set up to produce what the old
server produces: camelCase names, enums as numbers, nulls written, no
`$type`. Two members are declared as a base class and must be written with
the properties of the actual class: `ActivePlayerInfoViewModel.PendingDecision`
(every `PendingDecisionViewModel` subclass carries members of its own) and
the elements of the notification array (`GameNotificationViewModel.GameId`);
`[JsonDerivedType]` without a discriminator does that. One value is a JSON
text inside a string and keeps its **PascalCase** keys: the Ivits
`AdditionalData` (`RequiredPower`, `CanTakeMoreTokens`), which
`ActivePlayerResolver` builds and the app parses. Log timestamps are text
made with `date.ToString("dd/MM/yyyy hh:mm")`: that expression is copied
verbatim.

**Requests.** Every action is stamped with the acting player's id and
current username before the Engine handles it (the username is stored in the
game and shows in log texts). The action body has PascalCase keys and is
dispatched on its numeric `Type` (a missing `Type` is 0); the request classes (`ViewModels/Actions`) are read
case-insensitively and as leniently as Newtonsoft read them (a number
written as a string still binds). `$type` in a request is no longer
honoured.

**Live updates**, beyond the table: `SetOnlineUsers` carries `string[]`,
`UserJoinedGame` and `UserLeftGame` a user id; the hub accepts the token
from the `access_token` query parameter, only for paths under `/hubs`; the
default SignalR JSON protocol. A push goes only to users who joined the game
through `JoinGame`; the active player gets their own view, every other
joined player the view of a non-active player, and after the game has ended
everyone gets the anonymous view. A push happens after a handled action,
after a rollback, and after `CreateGame` when the first active player is not
the creator; never after a refused action or a delete. The push is not
awaited by the request.

### Deliberate differences

The only places where the new server may answer differently:

| Case | Old | New |
|---|---|---|
| `DeleteGame` or `RollbackGameAtAction` for a game that does not exist | 500 (null reference) | 404 |
| A push to a joined player whose profile no longer exists | an unobserved exception that can take the process down | the push is sent (the player id is the token's `sub`; no profile lookup is needed) |
| `$type` inside a request body | honoured by Newtonsoft | ignored |
| A malformed request the website cannot send: a JSON `null` body for an action, a number where text is expected, text where a boolean is expected, a non-numeric `actionId` | Newtonsoft's leniency decides (some are accepted, some are 500) | an error status, not necessarily the same one |
| Rollback or delete by a creator whose profile no longer exists | 500 (the creator is compared through a view that could not be built) | decided on the stored creator id: 204, or 401 for anyone else |

Every other 500 of today stays an error with the same status: an invalid
`CreateGame`, deleting or rolling back an ended game, an action whose
`Type` is missing or unknown, a view that needs a profile that is gone.

### 3. From game to view, in plain code

- The AutoMapper profile and its eleven resolver classes (about 750 lines
  without `ActivePlayerResolver`) become ordinary static mapping functions,
  one file per area of the view (board, players, research, scoring, game
  info, users), each a readable "this view is built from these fields"
  function. User names and avatars, which the resolvers fetched one at a
  time through `UserManager`, are loaded once per request (one `GetUser`
  per distinct id, kept in a dictionary for the request; `IProvideUserData`
  gets no new member) and passed in.
- AutoMapper did things implicitly that a hand-written port loses without a
  sound. The appendix lists them; each is a requirement.
- `ActivePlayerResolver` (750 lines of plain logic already) and
  `ActionMapper` move over with the smallest changes that remove
  Newtonsoft (`JToken` → `JsonElement`) and MoreLinq.
- The service that orchestrates a request (`GamesWorkerService`) is
  rewritten small: load, act through the Engine's `GameManager`, build
  views, push to the hub.

### 4. Sign-in, live updates, recorder

- Sign-in tokens are checked as today (Supabase's public keys, issuer,
  audience, `sub` as the user id, the default claim mapping). The keys are
  supplied through the bearer handler's own configuration manager with a
  retriever for Supabase's key-set address, so they are fetched without
  blocking a thread, fetched again when a token names an unknown key (at
  most every 30 seconds) and refreshed on a timer, which is also when a key
  Supabase removed stops being trusted. The server still starts while
  Supabase is down. The claims-to-user step keeps tolerating a user without
  a profile.
- The SignalR hub and its two in-memory registries move over unchanged in
  behaviour. They are replaced in step 5, so no effort goes into improving
  them.
- The development-only recorder moves over (as an endpoint filter on the
  same three routes) and writes the same line format, so recordings can be
  made from the new server.

### 5. How "the same" is proven, before the old server is deleted

1. **Replay, both servers.** The replay test's application under test
   becomes a parameter. Both projects have a top-level `Program`, so the
   test hosts are built from a marker type of each assembly
   (`GaiaProject.Endpoint.Hubs.GaiaHub` for the old one, a public
   `GaiaProject.Server.ServerAssembly` class for the new one). Every
   recording (`opening-2p` and the full games recorded after step 2) runs
   green against the old server and against the new one. The test project
   keeps its name until the old server is deleted, then becomes
   `Backend/Test/Server.Test`.
2. **Side-by-side comparison for what recordings do not cover.** While both
   projects exist, a differential test starts both in memory, each on its
   own fresh copy of the fake storage (loaded from a recording at several
   points of a game, including after it has ended), and asserts that each of
   these answers the same in both, status and (for 2xx, 400 and 401) body:
   `UserGames` (each kind, with and without `userId`), `AllGames` (both
   kinds, paging), `GetNotes`/`SaveNotes` (including no notes and a null
   body), `Users/Get` (known and unknown), `Users/Search` (short filter,
   `includeSelf`), the three notification routes, `DeleteGame` (creator
   and non-creator), the parameter defaults and the error cases of section
   2, with the "Deliberate differences" rows exempt. Here the comparison is
   strict: nothing is masked except `$type`, so log timestamps are compared
   too, since both servers read the same stored document in the same
   process.
   `CreateGame` is random, so it is compared in two steps: status and
   content type; then the document the old server stored is loaded into the
   new server's storage and `Game/{id}` is compared for every viewer. The
   fakes gain the storage members these routes need, with the real
   providers' semantics.
   For each server it also asserts the push: a SignalR client connected
   through the in-memory server joins a game, a move is made, and the
   `GameStateChanged` payload each joined player receives equals that
   player's `Game/{id}` view (compared through the step 2 comparison, since
   the old payload carries `$type`).
3. **The real thing.** `api-smoke`, `recording-smoke` and `npm run walk`
   pass against the new server running for real on the local Supabase.
   `api-smoke` first gains cases for the routes it never called: notes
   (none, save, read back), `DeleteGame` (non-creator refused, creator
   204), and the notification routes.
4. Only then the old project is deleted. The differential test loses its
   "old" side; its inputs and the new server's answers at that moment are
   kept as snapshot files, so those routes stay pinned.

**What this proof does not cover**, said plainly: the recordings come from
a script that plays a small set of moves with random factions. An auction, a
federation, most technology and power actions, and the special abilities of
most factions never appear in them, so the views and decisions that go with
those are compared nowhere. Three things limit the damage. Several full
games are recorded, with different faction pairs. Every state of every
recording is compared for every viewer, so the plain parts of the view are
compared thousands of times. And recordings do not depend on the server
that made them: a game the owner plays later on the new server can be
replayed against the old server at its last commit (recorded in the
`api-contract` skill when the old project is deleted), which shows after
the fact any place where the two differ.

### 6. What is deleted at the end

`Backend/Endpoint` (and its entry in `Backend.sln`), with the packages
only it used: AutoMapper and `Microsoft.AspNetCore.Mvc.NewtonsoftJson`.
Not carried over at all: `HasScopeHandler`, `HasScopeRequirement`,
`NotificationReason`, `PlayerRaceResolver` (dead code). In `Common`, only
what a search shows unused once the old project is gone; candidates are
`AssemblyManager`, `ReflectionProvider`, `BackgroundOperation`,
`TypedIdentifier`, `ReflectionException`, `Constants`, and the attribute
classes `GameManagerAttribute`, `TsCompilable`, `TsIgnore`, `TsOptional`.
These stay because the Engine uses them: `ListExtensions` (`Shuffle`),
`ReflectionUtils`, the `Bus` interfaces, `ThreadSafeRandom`.

Newtonsoft and MoreLinq stay in the Engine (its map loader, one action
handler) and Newtonsoft in the tests, which get an explicit package
reference: removing them from the Engine belongs with step 4.

Named and left for step 6, which rebuilds deployment: the GitHub workflow
that builds `Backend/Endpoint`, the `Dockerfile`, and the README's
instructions. The messages of `scripts/walk/walk.mjs`,
`scripts/recording-smoke.mjs` and `scripts/recording-add.mjs` that name
the old project are updated here.

### 7. Skills

`local-dev`, `local-ci`, `api-contract`, `dev-flow` and
`update-branch` follow: the project path and launch command, the checks,
and in `api-contract` a rewritten HTTP section (routes are declared
explicitly now, a C# method name is no longer the URL; where the mapping
and the hub live; the old server's last commit).

## Decisions the owner may want to revisit

- **The server keeps talking to the database through the Supabase C#
  client**, as step 1 set up. A direct Postgres connection (Npgsql) would
  give transactions and one less network hop, and could let step 5 send
  live updates from inside the database; it is the bigger change and is left
  for the owner to decide before step 4.
- **Minimal APIs, System.Text.Json, hand-written mapping**: the "plain .NET"
  the owner asked for.
- **SignalR is carried over, not replaced, in this step**, so the website
  stays untouched and one thing changes at a time.
- **Notifications stay off.** Bringing back the bell and "your turn" emails
  is a feature decision, not part of the rewrite.
- **The ViewModel classes are kept as they are** rather than turned into
  records: they are the contract, and changing their shape while proving
  sameness would muddy the proof.

## Carried over from earlier reviews (to be honoured here)

- Null-safety where the old code throws on an unknown game: `DeleteGame`
  and the hub notification of a player whose profile is gone.
- The key cache must not block under a lock; a key removed from Supabase's
  key set stops being trusted when the set is next fetched.
- `CreateGame`/`SaveGame` doing several writes without a transaction is a
  property of the data providers, not of the shell: unchanged here.
- The replay goes around `CachedGameDataProvider`; this step leaves that
  class alone.

## Left to the builder

- The exact file layout inside `Backend/Server`.
- How `System.Text.Json` is made to write derived-class properties and the
  old date format; the replay test is the judge.
- Which states of which recordings the differential test loads.

## Appendix: what AutoMapper did without being asked

Each line is behaviour of the old mapping that the website may rely on and
that plain code only has if someone writes it. The replay catches most of
them only when a recording happens to contain the case.

- A null source collection becomes an **empty array**, never null, for every
  list in the ViewModels.
- A mapping written as an expression swallows null references along the
  path (for example a count or a filter on a collection that is null) and
  yields the default value; a null nested object maps to null. Precisely
  (found while porting, with AutoMapper 14): every `MapFrom(expression)`
  catches `NullReferenceException` and `ArgumentNullException` raised while
  the expression itself is evaluated and maps the default instead, so a
  collection comes out as an empty array; exceptions raised later, while the
  resulting sequence is enumerated, are not caught.
- Conversions it applied silently: `bool?` to `bool` (`Hex.WasGaiaformed`),
  `short` to `int` (`Hex.Index`), arrays to lists, `Guid` to string
  (`UserViewModel.Id`).
- Members whose value is **not** the same-named source member:
  `NavigationRange` comes from `Range`; `HexViewModel.PlanetType` from
  `PlanetType`, not `ActualPlanetType`; `RoundBoosterViewModel.Inactive`
  and `RoundBoosterTileViewModel.Used` are ignored and therefore always
  false; `PlayerInfoViewModel.Points` is 10 when the player has no state;
  `BuildingViewModel.Username` and the auction's player username come from
  the profile, not from the name stored in the game; a missing avatar falls
  back to `https://lorempixel.com/150/150`.
- Order: players are sorted by turn order in the game view and kept in
  stored order in the game-info view.
- The game log: entries are grouped with a key that has a side effect
  (a counter decremented per call), so the port calls it exactly once per
  entry, in order; only the last 30 groups are kept.
- Values handed around through the mapping context (`Game`, `Hex`,
  `Player`) become ordinary parameters.
- `AssertConfigurationIsValid` no longer exists to flag a view property
  nobody assigns: the replay and the differential test are that check now.
