# Backend modernization, step 1: playable on a local Supabase

Date: 2026-11-27. Branch: `develop/upgrade`. Implementation starts from the
commit that holds the approved version of this spec.

## Why

The app is for playing Gaia Project online with friends, as it did in
2021/2022, and now also with the community that plays the yearly European
tournament. It has not run since: the half-finished move from Auth0 and
MongoDB to Supabase left a server that builds but exits at startup, and a
website with no way to sign in.

The owner wants the backend modern and lean: newest .NET, Supabase instead of
MongoDB, no AutoMapper, as few packages as possible, Supabase Realtime instead
of SignalR, a local Supabase in Docker for development (as in the `home-bar`
repository), and a container that can be hosted somewhere other than Azure.

## Roadmap (decided with the owner)

The game rules are about 13,500 lines with 6 tests, so the order is chosen to
get a safety net before anything is rewritten.

1. **Playable first (this spec).** Today's code runs against a local Supabase
   with the smallest changes that make a game playable.
2. **Replay test.** One full game is played locally and recorded. A game
   already stores every action, so the recording becomes an automated test of
   the rules and of what the server sends to the website.
3. **Fresh shell.** A new, small .NET server project is built next to the old
   Endpoint, around the unchanged Engine. It is done when the replay test gets
   the same answers from both; then the old Endpoint, AutoMapper and
   Newtonsoft go.
4. **Mongo leftovers out of the Engine**, checked by the replay test.
5. **Supabase Realtime instead of SignalR** (server and website).
6. **Container and hosting.**

Old games and accounts are not migrated: everything starts fresh.

Each later step gets its own spec. Decisions already known to belong to them
are listed at the end.

## Goal of step 1

On the developer's machine, with `supabase start`, the API and the website
running: two people sign in by emailed link, choose usernames, one creates a
two-player game with the other, and both play the setup phase and at least
the first turns of round 1, each seeing the other's move arrive without
reloading.

## Non-goals

- No new features, no redesign of the game-state format, no cleanup of the
  Engine's code style.
- Notifications (the bell, "your turn" emails) stay switched off: the stubs in
  `SupabaseUserDataProvider` stay, and the mail sender is not wired. They
  come back with the fresh shell.
- No hosted Supabase project, no deployment, no change to
  `.github/workflows/`, the `Dockerfile`, or `Frontend/Portal/`.
- SignalR and AutoMapper stay for now. Both are removed by later steps.

## Anti-goals

- Work that step 3 throws away should stay small. When something in the old
  Endpoint can be made to work either by a quick patch or by a proper
  rewrite, take the quick patch.
- No secret of a hosted project in any committed file.

## Facts this design rests on (checked on 2026-11-27)

- .NET 11 was released on 2026-11-10. The `Supabase` NuGet package (8.14.0,
  now the official SDK) targets .NET Standard 2.1, so it runs on .NET 11. The
  repository uses 1.1.1.
- Supabase CLI 3.4.0, run as `npx supabase`, starts a local stack on this
  machine (Docker via OrbStack). Its configuration file is
  `supabase/config.jsonc`. API on `http://127.0.0.1:54321`, Postgres 17 on
  54322, Studio on 54323, and a mail catcher (Mailpit) on 54324 that receives
  the sign-in emails.
- The local stack signs access tokens with **ES256** and publishes the public
  key at `/auth/v1/.well-known/jwks.json`. Token issuer is
  `http://127.0.0.1:54321/auth/v1`, audience `authenticated`, the user id is
  the `sub` claim. Today's server validates with a shared HS256 secret
  (`Authentication:JwtSecret`), which cannot verify these tokens.
- The local stack hands out a publishable key (`sb_publishable_...`) for
  browsers and a secret key (`sb_secret_...`) for servers. Both are the same
  on every machine, so the local values are not secrets.
- Today the API exits at startup because nothing registers
  `MongoEntityRepository`, `IMapper`, `MailService` and `MailHelper`.
- The website cannot be used at all today (`auth/auth-service.ts`):
  `isLoading` starts `true` and nothing sets it to `false`, so the page
  stays blank; only the `SIGNED_IN` and `SIGNED_OUT` events are handled, so
  a reload looks signed out and the stored access token goes stale after an
  hour; `loggedUser` throws for a signed-in user without a profile, which is
  exactly a first sign-in; `isFirstLogin` is inverted.
- The website has no sign-in form: three places call `login` from a click
  and pass the mouse event where an email is expected
  (`home/UnauthenticatedUserHome.svelte`, `auth/AuthButton.svelte`,
  `unauthorized/UnauthorizedPage.svelte`). The profile page saves through
  `api/Users/UpdateProfile`, a route that no longer exists.
- Game ids were generated by the Mongo repository
  (`MongoEntityRepository.SetIdField`); `GameManager.CreateGame` leaves
  `Id` null.
- The `.NET` SDK is not installed on this machine.

## Approaches considered

- **A. Renovate in place, in the original order** (.NET, Mongo, AutoMapper,
  SignalR, container). Small steps, but nothing runs until both Mongo and
  AutoMapper are replaced, so three steps would be checked only by the
  compiler.
- **B. Fresh shell straight away.** Cleanest result, because nothing old
  survives unless it is carried over. Riskiest: the whole outer layer changes
  at once with nothing to compare against.
- **C. Playable first, then modernize under a replay test.**

Chosen: **C, then B for the outer layer** (roadmap above). C supplies the
comparison that makes B safe. The price is that some of step 1's patches to
the old Endpoint live only until step 3.

## Design

### 1. Local Supabase in the repository

- A `supabase/` folder at the repository root, created by `supabase init`:
  `config.jsonc`, `migrations/`, `seed.sql`.
- A small root `package.json` that pins the `supabase` CLI as a dev
  dependency and names the commands, as `home-bar` does:
  `supabase:start`, `supabase:stop`, `supabase:reset`, and
  `supabase:types` (writes `Frontend/ProjectSvelte/src/supabase/db.ts` from
  the local database).
- Auth settings in `config.jsonc`: sign-up enabled, sign-in by emailed link,
  `site_url` and the allowed redirect set to the website's local address.
- The classic local stack, not the CLI's "experimental stack".
- Agents may run local Supabase commands in this repository, including
  `db reset`: the local database holds nothing worth keeping. No agent runs
  a command against a hosted project.

### 2. Tables (first migration)

Row level security is on for every table.

| Table | Columns | Who may touch it |
|---|---|---|
| `profiles` | `id uuid` primary key referencing `auth.users` (cascade delete), `username text` not null and unique (case-insensitive), `first_name`, `middle_name`, `last_name`, `avatar_url`, `birthdate date`, `created_at`, `updated_at` | a signed-in user may select, insert and update the row whose `id` is their own; the server reads all |
| `games` | `id text` primary key, `name text`, `created_by uuid` referencing `profiles`, `created timestamptz`, `ended timestamptz` null, `player_ids uuid[]`, `state jsonb` | server only (no policy) |
| `initial_game_states` | `game_id text` primary key referencing `games` (cascade delete), `state jsonb` | server only |
| `game_notes` | `game_id text` referencing `games` (cascade delete), `user_id uuid` referencing `profiles`, `notes text`, primary key (`game_id`, `user_id`) | server only |

A game is one row with the whole game as one JSON document in `state`, as
it was one document in MongoDB. The other `games` columns are copies of
fields the queries need: games of a user (`player_ids` contains the id),
running or finished (`ended`), newest first (`created`). The split into
several JSON columns sketched in 2025 (still visible in the generated
`db.ts`) is dropped: nothing queries inside those parts.

No `notifications` table yet (see non-goals).

### 3. Server: the smallest set of changes that makes it start and work

- **.NET 11** as the target of every project that stays.
- **Supabase 8.14.0** in place of 1.1.1, with whatever the new version
  requires of `User` and `SupabaseUserDataProvider`. This is more than the
  quickest patch, on purpose: the owner asked for the official library, and
  step 3 has to decide between this client and a direct Postgres connection,
  which needs real experience with the current version. The client is created
  with `AutoConnectRealtime = false`: the server uses no Realtime in step 1.
- **Settings.** `appsettings.Development.json` (committed) holds the local
  stack's values: `Database:ProjectUrl` (`http://127.0.0.1:54321`),
  `Database:SecretKey` (the local `sb_secret_...` key, identical on every
  machine), `Authentication:ValidIssuer`
  (`http://127.0.0.1:54321/auth/v1`) and `Authentication:ValidAudience`
  (`authenticated`). `appsettings.json` loses the deleted hosted project's
  URL, issuer and key, and `Database:PublicApiKey` and
  `Authentication:JwtSecret` disappear. A hosted project's secret key never
  goes in a committed file. `.env.production` is left alone until step 6.
- **Sign-in check by public key.** The JWT bearer setup validates tokens
  against the keys published at
  `<Database:ProjectUrl>/auth/v1/.well-known/jwks.json`, fetched over plain
  HTTP locally, cached, and fetched again when a token names an unknown key.
  Issuer and audience are still checked. The default claim mapping stays
  (`sub` arrives as `NameIdentifier`): `ApplicationUserFactory` and
  SignalR's per-user delivery both read it. The commented-out hook that reads
  the token from the `access_token` query parameter for `/hubs` requests is
  restored, since the SignalR connection sends it that way.
- **A signed-in user without a profile row is still authenticated.** The
  first visit has no profile yet; `ApplicationUserFactory` and
  `SupabaseUserDataProvider.GetUser` return "no user" instead of failing.
- **User search** (`api/Users/Search/{filter}`, which creating a game
  needs): load all profiles and filter in memory on username, first and last
  name, case-insensitively, leaving out the caller unless `includeSelf`.
- **Game storage.** `SupabaseGameDataProvider` implements
  `IProvideGameData` on the tables of section 2, through three row models
  with `[Table]`/`[Column]` attributes (`games`, `initial_game_states`,
  `game_notes`) that live next to it in the Engine project.
  `MongoGameDataProvider` is deleted; `CachedMongoGameDataProvider` is
  renamed `CachedGameDataProvider` and wraps the new provider; `GaiaHub`
  and `Program.cs` follow. `CreateGame` assigns the id
  (`ObjectId.GenerateNewId().ToString()`) and uses it for the initial state.
  Everything else behaves as in `MongoGameDataProvider`, including what
  `SaveGame` deletes when a game ends. `GameNotes` stops inheriting
  `MongoEntity`.
- **Game document format: a stopgap.** The Engine's classes are annotated for
  MongoDB's serializer (discriminators for about 50 polymorphic types, ignored
  computed properties). Step 1 keeps the `Bson*` attributes untouched and
  uses the `MongoDB.Bson` package alone to turn a game into JSON text and
  back (`JsonOutputMode.CanonicalExtendedJson`, which is valid JSON), stored
  in the `jsonb` column. Step 4 replaces this with plain .NET JSON, and the
  format may change then: no data outlives step 1's local database.
- **MongoDB driver out.** The `MongoDB.Driver` package and the copied
  `MongoDbGenericRepository` project are deleted, with what depends on
  them: `MongoEntityRepository`, `ReadOnlyMongoEntityRepository` and
  `MongoDatabaseExtensions` in `Common`, the `[CollectionName]` attribute
  on five classes, and `IMongoEntity`'s `IDocument<string>` base.
  `MongoEntity` stays, and `MongoDB.Bson` remains as the only Mongo
  package, for the annotations and the stopgap above.
- **AutoMapper back on.** The "ambiguous call" comes from referencing both
  `AutoMapper` 14 and the older separate dependency-injection package. Drop
  the separate package and restore the registration. Stay on 14.0.0. The
  commented-out configuration check is restored only if it passes as is.
- **Mail off cleanly.** `MailService.cs` and `MailHelper.cs` are deleted,
  `GamesWorkerService` no longer asks for them, and
  `SendDelayedNotifications` does nothing.
- **Dead weight out, where it only costs a deletion:** `Auth0.ManagementApi`,
  the Azure Key Vault block and its packages, the Azure App Service packages,
  the SendGrid packages, the empty `SupabaseBackend` project,
  `Startup.cs.old`.

### 4. Website: only what a game needs

- `.env.local` points at the local Supabase (URL and publishable key).
- **Session handling in `auth-service.ts`.** The first auth event, whatever
  it is, ends the loading state. `INITIAL_SESSION` and `TOKEN_REFRESHED`
  are handled like `SIGNED_IN`. The token handed to the HTTP and hub clients
  is read from `supabase.auth.getSession()` at each request, never a copy
  kept from sign-in. The hard-coded fallback email is removed.
- **A sign-in form:** an email field and a button that requests the emailed
  link. All three places that call `login` today open it. After the request
  it says to check the inbox (locally: Mailpit,
  `http://127.0.0.1:54324`), or shows the error.
- **A signed-in user without a profile** is a normal state, not an error:
  `loggedUser` no longer throws for it, `AuthButton` shows the email
  instead of a username, and `isFirstLogin` (fixed) sends the user to the
  profile page.
- **The profile page** starts from empty fields when there is no profile,
  writes the user's own `profiles` row straight to Supabase (insert or
  update), keeps Save disabled while the username is blank or a save is
  running, and says so when the username is taken (unique violation,
  `23505`).
- `src/supabase/db.ts` regenerated from the local database.
- Whatever else turns out to block the goal, fixed in the smallest way and
  listed in the final report. Auth0 leftovers that block nothing stay for the
  frontend wishlist.

### 5. Tests and checks

- `Engine.Test` compiles again and its tests pass: 5 active ones, plus a sixth
  that was commented out in 2022 and comes back if it passes.
- One new test for the stopgap format: a game with at least one action taken
  and one pending decision is turned into JSON, read back and turned into
  JSON again, and the two JSON texts are identical.
- `npm run check` has no errors.
- The goal is exercised in the running app. Sign-in emails can be read from
  Mailpit, so an agent can drive most of it. The second player uses a
  separate browser profile or a private window, since one browser holds one
  session. The owner plays the same path once before step 1 is called done.

### 6. Skills

`local-dev`, `local-ci`, `api-contract` and `dev-flow`'s
`references/review-prompts.md` are updated in the same work: local Supabase
commands and addresses, the new settings, .NET 11, the schema now living in
`supabase/migrations/`, the two "Known red" rows removed, and the secrets
rule reworded so that the local stack's fixed keys may be committed while a
hosted project's secret key may not. The root `.gitignore` gains
`/node_modules/` for the new root `package.json`.

## Needs the owner

- The .NET 11 SDK on this machine, to run the API outside Docker. Either the
  owner installs it or allows the agent to.
- Trusting the local HTTPS development certificate, if local HTTPS is kept
  (it asks for the machine's password).
- Playing the goal path once at the end.

## Left to the builder

- Whether local development keeps HTTPS for the API and the website or moves
  to plain HTTP on localhost, whichever makes the goal reachable with less
  friction. The CORS list and `.env.local` follow.
- How the `jsonb` column is mapped in the Supabase C# row models.
- How the public keys are fetched: the bearer handler's own discovery, if
  the local stack serves the document it expects, or a small key resolver.
- Whether the first migration needs explicit grants on `profiles` for the
  `authenticated` role with this CLI version.
- Seed data: none is required, since any email address can sign in locally.
- Small dead ends met on the goal path (a missing spinner, a page that hangs
  on a game that no longer exists): fixed in the smallest way when they block
  the goal, listed in the report otherwise.

## Decisions parked for later steps

- **Step 3:** whether the fresh shell reaches Postgres through the Supabase
  C# client or directly (Npgsql), now that it is a trusted server; real
  in-app notifications; plain .NET JSON for the API.
- **Step 5:** how each player's personal view of the game is delivered over
  Supabase Realtime, and presence ("who is online in this game").
- **Step 6:** where the container runs; sign-in emails for real users (the
  hosted free tier sends very few per hour); whether sign-up stays
  invitation-only, as the README says it was.
- **Any step:** "your turn" emails.
