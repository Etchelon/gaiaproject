---
name: local-dev
description: Use when starting, running, restarting or stopping the Gaia Project apps on this machine (the .NET API, the Svelte app), when /run or a check of a change needs the real app rather than a build, when someone asks to bring up the local environment, when the API fails at startup, or when the apps have to point at another Supabase project.
---

# Local dev

Two processes, started separately, plus a hosted Supabase project (login and
database). There is no local database and no script that starts both.

## What answers where

| Service | URL | Started by |
|---|---|---|
| API | https://localhost:5001 (also http://localhost:5000) | `dotnet run --project Backend/Endpoint --launch-profile Endpoint`, from the repository root |
| SignalR hub | https://localhost:5001/hubs/gaia | the API |
| Svelte app | https://localhost:3000 | `npm run dev`, in `Frontend/ProjectSvelte` |

The ports are fixed: the API's CORS list in `Backend/Endpoint/Program.cs`
names `https://localhost:3000`, and the app's `.env.local` names
`https://localhost:5001`. Only one checkout can run the stack at a time.
Both use self-signed HTTPS certificates: `curl` needs `-k`, and a browser
shows a warning once.

## What the apps read

| Setting | Where | Committed |
|---|---|---|
| `Database:ProjectUrl`, `Database:PublicApiKey` | `Backend/Endpoint/appsettings.json` | yes: the public (anon) key is meant to be public |
| `Authentication:ValidIssuer` (`<project url>/auth/v1`), `Authentication:ValidAudience` | `Backend/Endpoint/appsettings.json` | yes |
| `Authentication:JwtSecret` | user secrets of `Backend/Endpoint` | never |
| `VITE_SUPABASE_URL`, `VITE_SUPABASE_KEY`, `VITE_API_BASE_URL` | `Frontend/ProjectSvelte/.env.local` (dev) and `.env.production` (build) | yes |

The secret is set by the human, once per machine:
`dotnet user-secrets set "Authentication:JwtSecret" "<value>" --project Backend/Endpoint`.
Never write it, or a Supabase service-role key, into a committed file, and
never invent a value to get past a missing one.

**Pointing at another Supabase project** changes every row above: the
project URL in three files (`appsettings.json` twice, as `ProjectUrl` and
inside `ValidIssuer`; `.env.local`; `.env.production`), the public key in
the same three, and the user secret. Then regenerate
`Frontend/ProjectSvelte/src/supabase/db.ts` as the `api-contract` skill
says. The values come from the human or the Supabase dashboard.

## Start

1. **Check, read-only.**
   - `dotnet --version` starts with `9.`.
   - `lsof -nP -iTCP:3000 -sTCP:LISTEN`, and the same for 5000 and 5001,
     print nothing. A listener whose folder
     (`lsof -a -p <pid> -d cwd -Fn`) is inside this checkout means the app
     already runs here: use it. Any other listener: stop and tell the human
     which process, never kill a process this session did not start.
   - `dotnet user-secrets list --project Backend/Endpoint` shows
     `Authentication:JwtSecret`.
   - `Frontend/ProjectSvelte/node_modules` exists; otherwise `npm ci` there
     (strictly from the lockfile, no question needed).
2. **When a check fails for any other reason,** report it as it is.
   Installing the .NET SDK, setting a secret, trusting the HTTPS development
   certificate (`dotnet dev-certs https --trust`, which asks for the
   machine's password) each wait for the human.
3. **Start the API** as one background task (in Claude Code: Bash with
   `run_in_background`): `dotnet run --project Backend/Endpoint --launch-profile Endpoint`.
   It is ready when
   `curl -sk -o /dev/null "https://localhost:5001/api/GaiaProject/AllGames?kind=active"`
   exits 0, whatever the status code: that route needs no login, and there is
   no health endpoint. Wait with an until-loop run as a second background
   task that also exits when the API's task ends or after three minutes (the
   first start compiles everything), not with a foreground `sleep`.
4. **Start the Svelte app** as another background task:
   `cd Frontend/ProjectSvelte && npm run dev`. It is ready when
   `curl -sk -o /dev/null https://localhost:3000/` exits 0; it takes a
   second or two.
5. **Report** the two URLs and what can be checked without a person. Login
   is a link Supabase sends by email, which an agent cannot receive: every
   page behind login needs the human to sign in first. Without login, only
   the public routes answer (`AllGames`, `Game/{id}`).

## When the API exits at startup

Read the first exception in the task's output and report it with the cause
below. Do not restart in a loop.

| The output says | Cause |
|---|---|
| `Authentication:JwtSecret is required`, `Database:ProjectUrl is required` or `Database:PublicApiKey is required` | a setting of the table above is missing: the human provides it |
| `Error while validating the service descriptor` ... `Unable to resolve service for type '<T>'` | a class asks for `<T>` and `Program.cs` does not register it. That is a code change, not an environment problem: name every `<T>` in the output, since the first is rarely the only one |
| `Unable to configure HTTPS endpoint` | no development certificate: `dotnet dev-certs https` creates one, `--trust` is the human's step |
| `address already in use` | step 1's port check was skipped or something started since |

Supabase being unreachable does not stop the API: `Program.cs` starts the
client without waiting for it, so the failure shows up on the first request
that reads a user.

## Stop

Stop the background tasks this session started. Then check that ports 3000,
5000 and 5001 are free; a process still listening there whose folder is in
this checkout was left behind by this session, and killing it is fine.

## Not covered

The `android` and `ios` scripts of `Frontend/ProjectSvelte/package.json`
(Capacitor) need the native toolchains and call pnpm. `Frontend/Portal/` is
the retired React app.
