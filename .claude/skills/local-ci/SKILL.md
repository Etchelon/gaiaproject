---
name: local-ci
description: Use when work on this repository is about to be pushed, a dev-flow task reaches its last step, a pull request to main is about to be opened or updated, review fixes have just landed, or someone asks whether the branch is green, whether it builds, or to run the checks CI runs. Not for the check after each task of a plan.
---

# Local CI

The `CI` workflow (`.github/workflows/ci.yml`) runs on every pull request
to `main` and every push to it: job `Frontend` (install, `svelte-check`,
build) and job `Backend` (the solution's build, the Engine tests without the
`LocalSupabase` ones, the Server replay and snapshot tests, the rule tests
without the known bugs). This skill runs
the same checks on this machine before a push, plus the ones that need the
local Supabase and so stay off GitHub: the `LocalSupabase` Engine tests and
`rls-smoke`. Deployment is by hand (the server to Google Cloud Run, see the
README) or by Vercel (the website, `Frontend/Web`); no workflow deploys.
`main`'s protection requires both jobs to pass.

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
   | `Frontend/Web/**`, `package.json`, `pnpm-lock.yaml`, `pnpm-workspace.yaml` | frontend |
   | `supabase/**` | backend, plus `rls-smoke` (see Run) |

   None matches: report that there is nothing to check and stop.
   The user naming sides ("run the frontend checks", "run all") selects them
   regardless of the diff.
3. Backend selected: `dotnet --version` starts with `11.` (every project
   targets `net11.0`), and the local Supabase runs (`pnpm supabase:status`
   answers): the tests with the trait `Category=LocalSupabase` fail loudly
   without it. This run never starts anything: when the stack is down it
   reports so, and the caller starts it as the `local-dev` skill says, then
   reruns. When `dotnet` is missing and `docker info` answers, run the
   backend lines in the SDK image instead, as "Backend without a local SDK"
   below says. When both are missing, report it.
4. Frontend selected: `node -v` and `pnpm -v` answer. The website's `.npmrc` sets `engine-strict`; the lockfile is `pnpm-lock.yaml` at the repository root, so the package manager is pnpm.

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
dotnet build ./Backend/Server/ --configuration Release         # CI builds the whole solution; the tests below build the rest
dotnet build ./Backend/Tools/Snapshot/ --configuration Release  # the Server and test builds do not reach it
dotnet test ./Backend/Test/Engine.Test/ --configuration Release # CI runs it without the LocalSupabase tests
dotnet test ./Backend/Test/Server.Test/ --configuration Release # replays the recorded games and compares the snapshots, in memory; needs no Supabase
dotnet test ./Backend/Test/Rules.Test/ --configuration Release --filter "Status!=KnownBug" # the rule tests; known bugs are listed by pnpm rules:coverage
pnpm rules:coverage:test                                        # the fixture tests of scripts/rules-coverage.mjs
dotnet test ./Backend/Test/Rules.Test/ --configuration Release --filter "Status=KnownBug" # the known bugs: see below
```

The last line exits non-zero by design: every test in it must fail. A
passing one means an engine change fixed that bug, so its `Status=KnownBug`
trait must go (retire it as the README's rule-test paragraph says); report
it as a failing step.

`supabase/**` changed: add, from the repository root,

```bash
node scripts/rls-smoke.mjs   # needs the local Supabase
```

CI builds `Backend/Backend.sln`; here the Server and Snapshot builds plus the
three test builds reach every project the solution lists.

**Backend without a local SDK**, only when step 3 chose it. The lines run on
an export of the commit, so `bin/` and `obj/` never land in the repository:

```bash
rm -rf <scratchpad>/be-ci && mkdir -p <scratchpad>/be-ci && git -C <repo> archive HEAD Backend | tar -x -C <scratchpad>/be-ci
docker run --rm -v <scratchpad>/be-ci:/src -w /src mcr.microsoft.com/dotnet/sdk:11.0 dotnet build ./Backend/Server/ --configuration Release
docker run --rm -v <scratchpad>/be-ci:/src -w /src mcr.microsoft.com/dotnet/sdk:11.0 dotnet build ./Backend/Tools/Snapshot/ --configuration Release
docker run --rm -v <scratchpad>/be-ci:/src -w /src mcr.microsoft.com/dotnet/sdk:11.0 dotnet test ./Backend/Test/Engine.Test/ --configuration Release --filter "Category!=LocalSupabase"
docker run --rm -v <scratchpad>/be-ci:/src -w /src mcr.microsoft.com/dotnet/sdk:11.0 dotnet test ./Backend/Test/Server.Test/ --configuration Release
docker run --rm -v <scratchpad>/be-ci:/src -w /src mcr.microsoft.com/dotnet/sdk:11.0 dotnet test ./Backend/Test/Rules.Test/ --configuration Release --filter "Status!=KnownBug"
```

The container cannot reach the local Supabase, so the `LocalSupabase` tests
are filtered out there: report the Engine test line as `pass (without LocalSupabase)`.
The Server and rule tests need no Supabase.

**frontend**, each line prefixed with `cd <repo>/Frontend/Web && `,
in this order:

```bash
pnpm install --frozen-lockfile
pnpm check   # svelte-check
pnpm build   # vite build with adapter-node; writes build/
```

`pnpm install --frozen-lockfile` installs exactly what the lockfile says and fails when a `package.json` and the lockfile disagree; the age rule of `pnpm-workspace.yaml` applies. Only the exit code decides.

## Container smoke, by hand

Not one of this skill's checks: it builds an image and needs Docker and the
local Supabase. After a change to `Backend/Dockerfile`, `Backend/.dockerignore`,
`Backend/Server/Program.cs`, `Backend/Server/appsettings*.json`,
`Backend/Server/ServerSettings.cs`, `Backend/Server/Auth/SignInKeysCheck.cs`,
`Backend/Server/Auth/SignIn.cs`, `Backend/Server/Server.csproj` or a
library's project file (`Backend/Libraries/*/*.csproj`),
the developer runs `pnpm container:smoke` (the `local-dev` skill says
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
since a green run here does not mean GitHub's run passes:

- `CI` runs on GitHub only for a pull request to `main` or a push to it:
  when one is open, say what `gh pr checks` reports.
- `git fetch origin && git merge-base --is-ancestor origin/main HEAD || echo "main moved"`:
  say so when it prints.
