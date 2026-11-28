---
name: local-ci
description: Use when work on this repository is about to be pushed, a dev-flow task reaches its last step, a pull request to main is about to be opened or updated, review fixes have just landed, or someone asks whether the branch is green, whether it builds, or to run the checks CI runs. Not for the check after each task of a plan.
---

# Local CI

GitHub checks this repository only around `main`:
`.github/workflows/main_gaiaproject-no-docker.yml` builds and deploys the API
on a push to `main` (it still builds the deleted `Backend/Endpoint`: that
deployment is rebuilt later, and until then the workflow fails on `main`; the
`Dockerfile` builds `Backend/Server` and no workflow uses it), and `azure-static-web-apps-green-water-02c972703.yml`
builds and deploys the Svelte app on a push to `main` and on a pull request
to it. Nothing runs on `develop/upgrade`, so this skill is the only check a
commit gets there. It runs the Svelte workflow's build steps and the backend build, plus the
three checks no workflow runs: the Engine tests, the Server replay
and snapshot tests and `svelte-check`. The Svelte workflow is the source of
truth for the frontend build step. The backend workflow is not one for the
backend build step: it names a project that no longer exists, so the build
step here is `Backend/Server`, and the workflow is out of scope until
deployment is rebuilt.

## Before running anything

Every check below is read-only. When one fails, stop and report which one,
with the command the developer can run. Never stash, kill a process, start
Docker or install anything to get past it.

1. `git status --porcelain | grep -v '^?? \.omc/'` prints nothing (`.omc/`
   is tool state, never committed). The run checks commits: uncommitted work
   would be measured by some steps and not by others.
2. Select sides from `git diff --name-only <base>...HEAD`. The base is the
   task's start commit (`dev-flow`, Stage 0); `origin/main` after a
   `git fetch origin` when there is none or the run is for the pull request
   to `main`.

   | Any changed path matching | Side |
   |---|---|
   | `Backend/**` | backend |
   | `Frontend/ProjectSvelte/**` | frontend |
   | `supabase/**` | backend, plus `rls-smoke` (see Run) |

   None matches: report that there is nothing to check and stop.
   `Frontend/Portal/` is the retired React app, which no workflow builds. The
   user naming sides ("run the frontend checks", "run all") selects them
   regardless of the diff.
3. Backend selected: `dotnet --version` starts with `11.` (every project
   targets `net11.0`), and the local Supabase runs (`npm run supabase:status`
   answers): the tests with the trait `Category=LocalSupabase` fail loudly
   without it. This run never starts anything: when the stack is down it
   reports so, and the caller starts it as the `local-dev` skill says, then
   reruns. When `dotnet` is missing and `docker info` answers, run the
   backend lines in the SDK image instead, as "Backend without a local SDK"
   below says. When both are missing, report it.
4. Frontend selected: `node -v` and `npm -v` answer. The repository pins no
   Node version; the lockfile is `package-lock.json`, so the package manager
   is npm (the `android` and `ios` scripts call pnpm and are not part of
   this run).

## Run

`<repo>` is the repository root (`git rev-parse --show-toplevel`) and
`<scratchpad>` this session's scratchpad directory. Each line of the blocks
below is one command, run as its own tool call, wrapped like the example:
the `cd` written in it, since shell state does not survive between tool
calls; its output sent to a file under the scratchpad (never into the
repository); the exit code read from the command itself, not through a
pipe, since `cmd | tail` reports tail's exit code.

```bash
cd <repo> && dotnet build ./Backend/Server/ --configuration Release > <scratchpad>/be-build.log 2>&1; echo "exit=$?"
```

Run the sides one after the other. Stop at the first failing step that
"Known red" below does not list. After the fix, rerun from that step.

**backend**, each line prefixed with `cd <repo> && `, in this order:

```bash
dotnet build ./Backend/Server/ --configuration Release         # the backend build step (the workflow still names the deleted Endpoint)
dotnet test ./Backend/Test/Engine.Test/ --configuration Release # no workflow runs it
dotnet test ./Backend/Test/Server.Test/ --configuration Release # replays the recorded games and compares the snapshots, in memory; needs no Supabase
```

`supabase/**` changed: add, from the repository root,

```bash
node scripts/rls-smoke.mjs   # needs the local Supabase
```

The build step names the Server project, not `Backend/Backend.sln`: a
project only the solution lists is checked by neither. The workflow's
`dotnet publish` step is skipped here: it compiles the same code again.

**Backend without a local SDK**, only when step 3 chose it. The lines run on
an export of the commit, so `bin/` and `obj/` never land in the repository:

```bash
rm -rf <scratchpad>/be-ci && mkdir -p <scratchpad>/be-ci && git -C <repo> archive HEAD Backend | tar -x -C <scratchpad>/be-ci
docker run --rm -v <scratchpad>/be-ci:/src -w /src mcr.microsoft.com/dotnet/sdk:11.0 dotnet build ./Backend/Server/ --configuration Release
docker run --rm -v <scratchpad>/be-ci:/src -w /src mcr.microsoft.com/dotnet/sdk:11.0 dotnet test ./Backend/Test/Engine.Test/ --configuration Release --filter "Category!=LocalSupabase"
docker run --rm -v <scratchpad>/be-ci:/src -w /src mcr.microsoft.com/dotnet/sdk:11.0 dotnet test ./Backend/Test/Server.Test/ --configuration Release
```

The container cannot reach the local Supabase, so the `LocalSupabase` tests
are filtered out there: report the Engine test line as `pass (without LocalSupabase)`.
The Server test needs no Supabase and runs whole.

**frontend**, each line prefixed with `cd <repo>/Frontend/ProjectSvelte && `,
in this order:

```bash
npm ci
npm run build   # tsc --noEmit && vite build, what the Azure Static Web Apps action runs; writes dist/
npm run check   # svelte-check; no workflow runs it
```

The workflow hands the folder to Azure's builder and names no install
command. `npm ci` is used here because it installs exactly what the lockfile
says and fails when `package.json` and the lockfile disagree. `npm run build` prints
many `A11y` warnings and a chunk-size warning and still exits 0: only the
exit code decides.

## Container smoke, by hand

Not one of this skill's checks: it builds an image and needs Docker and the
local Supabase. After a change to `Dockerfile`, `.dockerignore`,
`Backend/Server/Program.cs`, `Backend/Server/appsettings*.json`,
`Backend/Server/ServerSettings.cs`, `Backend/Server/Auth/SignInKeysCheck.cs`,
`Backend/Server/Auth/SignIn.cs`, `Backend/Server/Server.csproj` or a
library's project file (`Backend/Libraries/*/*.csproj`),
the developer runs `npm run container:smoke` (the `local-dev` skill says
what it needs) and this skill's report says it was not run.

## Known red

Steps that were already failing before the work under test, each with the
exact failure. A step failing with exactly its listed failure is reported
`fail (known)` and the run goes on; the same step failing with anything
else, or with more errors than listed, is a real `fail`. A change that
fixes one deletes its row here in the same commit.

| Step | Failure | Since |
|---|---|---|

## Report

One table, one row per side and command line of the Run blocks above, with
`pass`, `fail`, `fail (known)` or `skipped (not selected)`. Then the
failing step's output verbatim, if any. Then two lines about CI itself,
since a green run here does not mean the workflows will pass:

- `grep -n "dotnet-version" .github/workflows/main_gaiaproject-no-docker.yml`
  against `grep "<TargetFramework>" Backend/Server/Server.csproj`: when
  the workflow installs another major version than the project targets, say
  that the backend workflow will fail on `main` until it is updated (it fails anyway until deployment is rebuilt: it builds the deleted `Backend/Endpoint`).
- `git fetch origin && git merge-base --is-ancestor origin/main HEAD || echo "main moved"`:
  say so when it prints.
