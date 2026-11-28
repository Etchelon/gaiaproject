---
name: local-dev
description: Use when starting, running, restarting or stopping the Gaia Project apps on this machine (the .NET API, the Svelte app), when /run or a check of a change needs the real app rather than a build, when someone asks to bring up the local environment, when the API fails at startup, or when the local Supabase stack has to be started, stopped or reset.
---

# Local dev

Three things run, started separately: the local Supabase (login and
database, in Docker), the API and the Svelte app. All plain HTTP. No script
starts all three.

## What answers where

| Service | URL | Started by |
|---|---|---|
| Supabase API | http://127.0.0.1:54321 | `npm run supabase:start`, from the repository root (Docker must run) |
| Supabase Studio | http://127.0.0.1:54323 | the same |
| Mailpit (sign-in mails) | http://127.0.0.1:54324 | the same |
| API | http://localhost:5080 | `dotnet run --project Backend/Server --launch-profile Server`, from the repository root |
| Svelte app | http://localhost:3000 | `npm run dev`, in `Frontend/ProjectSvelte` |

Postgres listens on 127.0.0.1:54322. The ports are fixed: the API's CORS
list (`App:AllowedOrigins` in `Backend/Server/appsettings.Development.json`) names `http://localhost:3000`, and the
app's `.env.local` names `http://localhost:5080`. The API is not on 5000
because macOS AirPlay Receiver listens there. Only one checkout can run the
stack at a time. `npm run supabase:status` prints the stack's addresses and
keys; `npm run supabase:stop` stops it.

## What the apps read

| Setting | Where | Committed |
|---|---|---|
| `Database:ProjectUrl`, `Database:SecretKey` | `Backend/Server/appsettings.Development.json` | yes: the local stack's keys are the same on every machine |
| `Authentication:ValidIssuer` (`<project url>/auth/v1`), `Authentication:ValidAudience` | `Backend/Server/appsettings.Development.json` | yes |
| `App:AllowedOrigins`: the website addresses allowed to call the API, one comma-separated string | `Backend/Server/appsettings.Development.json` | yes |
| `VITE_API_BASE_URL`, `VITE_SUPABASE_URL`, `VITE_SUPABASE_KEY` (the local publishable key) | `Frontend/ProjectSvelte/.env.local` (dev); `.env.production` is the hosted build's | yes |

No user secret is needed. A hosted project's key never goes into a file,
and an agent never invents a value to get past a missing one. Agents may
run local Supabase commands, `npx supabase db reset` (`npm run supabase:reset`)
included, never one against a hosted project (no `link`, `db push`,
`--linked`).

## Start

1. **Check, read-only.**
   - `dotnet --version` starts with `11.`.
   - `docker info` answers.
   - `lsof -nP -iTCP:3000 -sTCP:LISTEN`, and the same for 5080, print
     nothing. A listener whose folder
     (`lsof -a -p <pid> -d cwd -Fn`) is inside this checkout means the app
     already runs here: use it. Any other listener: stop and tell the human
     which process, never kill a process this session did not start.
   - `Frontend/ProjectSvelte/node_modules` exists; otherwise `npm ci` there
     (strictly from the lockfile, no question needed).
2. **When a check fails for any other reason,** report it as it is.
   Installing the .NET SDK or starting Docker waits for the human.
3. **Start Supabase:** `npm run supabase:start`, from the repository root. It
   returns when the stack is up (the first run pulls images);
   `npm run supabase:status` confirms it. A stack already running is fine.
4. **Start the API** as one background task (in Claude Code: Bash with
   `run_in_background`): `dotnet run --project Backend/Server --launch-profile Server`.
   It is ready when
   `curl -s -o /dev/null "http://localhost:5080/api/GaiaProject/AllGames?kind=active"`
   exits 0 (or `curl -s http://localhost:5080/healthz` prints `ok`). Wait
   with an until-loop run as a second background task that also exits when
   the API's task ends or after three minutes (the first start compiles
   everything), not with a foreground `sleep`.
5. **Start the Svelte app** as another background task:
   `cd Frontend/ProjectSvelte && npm run dev`. It is ready when
   `curl -s -o /dev/null http://localhost:3000/` exits 0; it takes a
   second or two.
6. **Report** the URLs. Sign-in is a link sent by email: it lands in Mailpit
   (http://127.0.0.1:54324), where an agent or the human opens it. Two
   players on one machine need two browser profiles (or one normal and one
   private window), since the session lives in the browser.

## When the API exits at startup

Read the first exception in the task's output and report it with the cause
below. Do not restart in a loop.

| The output says | Cause |
|---|---|
| `The setting Database:ProjectUrl (environment variable Database__ProjectUrl) is missing or empty.` (the same for `Database:SecretKey` and `App:AllowedOrigins`), or `The setting <name> is invalid: <reason>.` | a setting of the table above is missing or malformed: `appsettings.Development.json` is read only when the API runs as Development (the launch profile sets it) |
| `Error while validating the service descriptor` ... `Unable to resolve service for type '<T>'` | a class asks for `<T>` and `Backend/Server/Program.cs` does not register it. That is a code change, not an environment problem: name every `<T>` in the output, since the first is rarely the only one |
| `address already in use` | step 1's port check was skipped or something started since |

Supabase being down does not stop the API: it starts anyway and fetches the
sign-in keys later, so the failure shows up on the first request that needs
Supabase. Start the stack, no API restart needed. At start it logs one error
line, `The sign-in keys could not be fetched from
http://127.0.0.1:54321/auth/v1/.well-known/jwks.json: <reason>; no sign-in
token can be checked until they load ...`: it is not a start-up failure, only
that signed-in requests are refused until the keys load, which they do on the
first such request after the stack is up. With the stack up the line is
`<n> sign-in key(s) loaded from ...` instead.

## Recordings and the walk

- Every game played against the local API is recorded, one line per request,
  to `.recordings/<game id>.jsonl` (git-ignored). The setting is
  `Recording:Directory` in `appsettings.Development.json`; outside
  Development nothing is recorded.
- `npm run recording:add -- <game id> <name>`, from the repository root,
  turns a local recording into the replay test
  `Backend/Test/Server.Test/Recordings/<name>.jsonl.gz`. It refuses a
  name that exists.
- Local games saved before a change of the stored game format cannot be
  read: the game lists fail as a whole. Run `npm run supabase:reset` and
  delete `.recordings/*.jsonl`.
- Do not edit a profile while its game is being recorded: profiles are
  recorded once, when the game is created.
- `npm run walk`, from the repository root, plays the opening of a
  two-player game in two headless browsers. It needs the local Supabase,
  the API on http://localhost:5080 and the Svelte app on
  http://localhost:3000 running. It prints `walk: 12 steps` and
  `walk: game <id>`, and writes screenshots to `.walk/` (git-ignored).
- Three scripts beside the walk need more than the stack, all run from the
  repository root: `node scripts/api-smoke.mjs` (18 cases) and
  `node scripts/realtime-smoke.mjs` (9 cases: the private channel, presence
  and the `changed` the database announces) need the local Supabase and the
  API on http://localhost:5080; `node scripts/recording-smoke.mjs` (5 cases)
  needs the same with the API run from source (`dotnet run`), since it reads
  the development recorder's files in `.recordings/`.
- `npm run walk:full` plays the same game on to its end instead (a few moves
  per player a round, then a pass; about 15 minutes), with one rollback
  mid-game, and prints `walk: ENDED after round 6: <scores>`; its turns are
  logged live to `.walk/full.log`. The recording `full-2p-basic` came from it.
- `npm run container:smoke`, from the repository root, builds the server image
  (`gaiaproject-server:smoke`) and runs it against the local stack: it needs
  Docker and the running Supabase stack, uses port 5081 (and 9090 inside one
  container), names its containers `gaiaproject-smoke-<case>` and removes them
  by name. Never remove containers by a filter on `gaiaproject`: it matches the
  stack's own `supabase_*_gaiaproject`.

## Stop

Stop the background tasks this session started. Then check that ports 3000,
5080 and 5081 are free; a process still listening there whose folder is in
this checkout was left behind by this session, and killing it is fine.
The Supabase stack stays up unless the human asks for
`npm run supabase:stop`.

## Not covered

The `android` and `ios` scripts of `Frontend/ProjectSvelte/package.json`
(Capacitor) need the native toolchains and call pnpm. `Frontend/Portal/` is
the retired React app.
