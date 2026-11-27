# Backend modernization, step 1: playable on a local Supabase

Date: 2026-11-27. Branch: `develop/upgrade`. Start commit: `74ed72d`.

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
- The website has no sign-in form: `auth.login` is only wired to a click
  that passes a mouse event where an email is expected. Its profile page
  saves through `api/Users/UpdateProfile`, a route that no longer exists.
  `isFirstLogin` in `auth-service.ts` is inverted.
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
  requires of `User` and `SupabaseUserDataProvider`.
- **Sign-in check by public key.** The JWT bearer setup validates tokens
  against the keys published at `<Supabase URL>/auth/v1/.well-known/jwks.json`,
  and still checks issuer and audience. `Authentication:JwtSecret` is
  removed. The commented-out hook that reads the token from the
  `access_token` query parameter for `/hubs` requests is restored, since the
  SignalR connection sends it that way.
- **A signed-in user without a profile row is still authenticated.** The
  first visit has no profile yet; `ApplicationUserFactory` must not fail on
  it.
- **The server talks to Supabase with the secret key**, so row level security
  does not apply to it. Settings: `Database:ProjectUrl` and
  `Database:SecretKey`. The local values go in the committed
  `appsettings.Development.json`; values of a hosted project never go in a
  committed file.
- **Game storage.** `SupabaseGameDataProvider` implements
  `IProvideGameData` on the tables above, and the caching wrapper wraps it
  (`GaiaHub` depends on the wrapper's concrete type today). Behaviour stays
  as in `MongoGameDataProvider`, including what `SaveGame` deletes when a
  game ends.
- **Game document format: a stopgap.** The Engine's classes are annotated for
  MongoDB's serializer (discriminators for about 50 polymorphic types, ignored
  computed properties). Step 1 keeps those annotations untouched and uses the
  `MongoDB.Bson` package alone to turn a game into JSON text and back, stored
  in the `jsonb` column. Ids keep their current form (24 hex characters,
  generated in code). Step 4 replaces this with plain .NET JSON, and the
  format may change then: no data outlives step 1's local database.
- **MongoDB driver out.** The `MongoDB.Driver` package, the copied
  `MongoDbGenericRepository` project, the Mongo repositories in `Common` and
  both Mongo game providers are deleted. Only `MongoDB.Bson` remains, for the
  annotations and the stopgap above.
- **AutoMapper back on.** The "ambiguous call" comes from referencing both
  `AutoMapper` 14 and the older separate dependency-injection package. Drop
  the separate package, restore the registration and the configuration
  check. Stay on 14.0.0.
- **Mail off cleanly.** `GamesWorkerService` no longer asks for
  `MailService` and `MailHelper`; its notification sending becomes a no-op.
- **Dead weight out, where it only costs a deletion:** `Auth0.ManagementApi`,
  the Azure Key Vault block and its packages, the Azure App Service packages,
  the SendGrid packages, the empty `SupabaseBackend` project,
  `Startup.cs.old`.

### 4. Website: only what a game needs

- `.env.local` points at the local Supabase (URL and publishable key).
- A sign-in form: an email field and a button that requests the emailed
  link, reachable from the "unauthorized" page and the menu.
- `isFirstLogin` fixed: a signed-in user without a profile row is sent to
  the profile page.
- The profile page writes the user's own `profiles` row straight to
  Supabase (insert or update), and shows a clear message when the username is
  taken.
- `src/supabase/db.ts` regenerated from the local database.
- Whatever else turns out to block the goal, fixed in the smallest way and
  listed in the final report. Auth0 leftovers that block nothing stay for the
  frontend wishlist.

### 5. Tests and checks

- `Engine.Test` compiles again and its 6 tests pass.
- One new test: a game created by the Engine survives a round trip through
  the stopgap JSON format unchanged.
- `npm run check` has no errors.
- The goal is exercised in the running app. Sign-in emails can be read from
  Mailpit, so an agent can drive most of it; the owner plays the same path
  once before step 1 is called done.

### 6. Skills

`local-dev`, `local-ci` and `api-contract` are updated in the same work:
local Supabase commands and addresses, the new settings, .NET 11, the schema
now living in `supabase/migrations/`, and the two "Known red" rows removed.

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
- How the `jsonb` column is mapped in the Supabase C# model, and whether
  user search (`api/Users/Search`) needs rewriting for the new client.
- Seed data: none is required, since any email address can sign in locally.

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
