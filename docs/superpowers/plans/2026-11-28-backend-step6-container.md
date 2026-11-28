# Backend step 6: the server in a container — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** `docker build` at the repository root makes an image of `Backend/Server` on .NET 11 that, given a handful of environment variables, serves the game against a Supabase project; proven here against the local stack.

**Architecture:** First the server learns to take every setting from configuration, to refuse to start on a missing or unsafe one, and to say in its log why a sign-in token is refused; local development keeps its values in `appsettings.Development.json` and behaves as before. Then a two-stage `Dockerfile` and a smoke script that builds the image, runs it against the local Supabase stack and puts it through the existing smoke scripts. Then the README and the skills.

**Tech Stack:** .NET 11 (ASP.NET Core minimal APIs, JwtBearer), Docker (OrbStack on this machine), `mcr.microsoft.com/dotnet/sdk:11.0` and `aspnet:11.0`, Node scripts, xunit.

**Spec:** `docs/superpowers/specs/2026-11-28-backend-step6-container-design.md`. Read it before your task. Only its first half is built; "The second half" is the owner's and nothing of it is done here.

## Global Constraints

- Work on `develop/upgrade`, commit straight to it, never branch, never touch `main`, never push. Stage the paths you changed, never `git add -A`.
- Every commit message ends with the `Co-Authored-By:` line for the Claude model you are, the one your own session's attribution notice gives.
- Local development does not change: `dotnet run --project Backend/Server --launch-profile Server` needs no new variable and allows the same website addresses as today. Every existing test passes untouched (they all run the server as Development). No file under `Backend/Test/Server.Test/Snapshots/` or `Recordings/` changes.
- The settings, verbatim: `Database__ProjectUrl`, `Database__SecretKey`, `App__AllowedOrigins` (one comma-separated string), `Authentication__ValidIssuer` (default: the project URL followed by `/auth/v1`), `Authentication__ValidAudience` (default `authenticated`), `Recording__Directory`, `PORT` (default 8080, read outside Development only). The health address is `GET /healthz` → 200 `ok`.
- No secret in the image or in a committed file. The local stack's fixed keys may sit where they already sit (`appsettings.Development.json`) and are read at run time by scripts through `localKeys()`.
- Nothing leaves this machine: no image is pushed, no registry login, no account, no host. The image this step builds is named `gaiaproject-server:smoke`; the containers it starts are removed when a script or a task ends.
- No new NuGet or npm dependency.
- Do not touch: `.github/workflows/`, `Frontend/`, `supabase/`.
- Supabase commands only against the local stack. Never `link`, `db push`, `--linked`; do not stop or reset the stack.
- Local addresses: API from source `http://localhost:5080`; the container on `http://localhost:5081`; website `http://localhost:3000`; Supabase API `http://127.0.0.1:54321` (from inside a container: `http://host.docker.internal:54321`). Never port 5000.
- A process or container you start is stopped before you finish; ports 3000, 5080 and 5081 are left free. Never run two walks at once.
- A task that changes `Backend/` runs both test projects whole (`dotnet test ./Backend/Test/Engine.Test/ -c Release`, `dotnet test ./Backend/Test/Server.Test/ -c Release`): together they take under a minute.
- Do not run the `local-ci` skill inside a task, and do not run or check `caffeinate`.
- The controller pastes this section into every dispatch: it binds every task.

## Review Focus

1. Local development and the existing tests after the allowed addresses leave the code: the walk still signs in and plays from `http://localhost:3000`. → Task 1 steps 6 and 7.
2. A setting that is present but empty (`Database__SecretKey=`), which is what a host's form produces for a blank field: treated as missing. → Task 1 tests, Task 2 case 6.
3. Allowed addresses as a person pastes them: spaces after the commas, a trailing slash (`https://a.example, https://b.example/`). A browser sends no slash, so an unnormalised entry refuses the website silently. Spaces and one trailing slash are trimmed. → Task 1 tests.
4. A Supabase project that is asleep or unreachable when the container starts: the server starts anyway, says so in the log, and works once the project answers. → Task 1 tests (the probe never throws), Task 2 case 8's neighbour.
5. `PORT` set to something that is not a port number: start-up fails naming `PORT`. → Task 1 tests.

---

### Task 1: The server takes its settings from configuration and fails loudly

**Files:**
- Create: the code that reads and checks the settings, under `Backend/Server/` (names are yours); its tests in `Backend/Test/Server.Test/`
- Modify: `Backend/Server/Program.cs` (the allowed addresses, the port, the health address, the start-up line and probe), `Backend/Server/Auth/SignIn.cs` (issuer and audience defaults, when HTTPS is required for the sign-in keys), `Backend/Server/appsettings.json` (the log level of the authentication category), `Backend/Server/appsettings.Development.json` (`App:AllowedOrigins` as one comma-separated string with today's entries; the dead `App:Urls:ReactFrontend` goes)

**Interfaces:**
- Consumes: the server as step 5 leaves it (no hub, no cache).
- Produces: the settings of the Global Constraints, read through .NET configuration (so `Section__Key` environment variables work); start-up failures as an exception thrown while the server is built, whose message names the setting; `GET /healthz`.

- [ ] **Step 1: Failing tests first** (in-process, the way `Server.Test` already hosts the server; a host for these tests sets the environment and the settings explicitly):
  - `GET /healthz` → 200, body `ok`, without a user.
  - Without `Authentication:ValidIssuer`, a token whose issuer is the project URL + `/auth/v1` is accepted and another issuer is refused; without `Authentication:ValidAudience`, audience `authenticated` is accepted. (Use the test project's existing way of signing tokens.)
  - Production environment, each one fails to start with a message containing the setting's name: `Database:SecretKey` missing; the same set to an empty string; `Database:ProjectUrl` set to `not-a-url`; `Database:ProjectUrl` set to `http://example.com`; `App:AllowedOrigins` missing; an origin `https://a.example/path`; `PORT` set to `abc`.
  - Production environment, each one starts: `Database:ProjectUrl` `http://host.docker.internal:54321`, `http://127.0.0.1:54321`, `https://x.supabase.co/` (trailing slash trimmed: the issuer default is `https://x.supabase.co/auth/v1`); `App:AllowedOrigins` `https://a.example, https://b.example/` allows a cross-origin request from `https://a.example` and from `https://b.example` and not from `https://c.example`.
  - Production environment: a cross-origin request from `http://localhost:3000` is not allowed when the setting does not list it.
  - Development environment with the committed `appsettings.Development.json` values: starts, and a cross-origin request from `http://localhost:3000` is allowed.
  - The start-up probe: with a project URL nothing answers on, the server still starts and answers `/healthz`.
  Run them: they fail.
- [ ] **Step 2: Implement** the spec's section 2 and 3 and the port and proxy rules of section 1, the smallest way: read, check, throw with the setting's name; allowed addresses from the setting (trim spaces and one trailing slash); issuer and audience defaults; HTTPS required for the sign-in keys by the spec's rule; `PORT` outside Development, on every interface; `/healthz`. No `UseHttpsRedirection`, no forwarded-headers code.
- [ ] **Step 3: The log.** One start-up line with the project address, issuer, audience, sign-in key address and allowed addresses, never the secret key (a test asserts the secret key's value is in no log line of a start). The sign-in keys are fetched once at start, without delaying or failing the start: an error line when they cannot be fetched or the set is empty, with the spec's meaning in it. `appsettings.json` raises the authentication category so that a refused token is logged with its reason; a test (or, if log capture in the test host is impractical, step 6's real run) shows the line for a token with a wrong issuer.
- [ ] **Step 4:** `dotnet build Backend/Backend.sln -c Release` → 0 errors; both test projects → all pass, the new tests included; report the counts before and after; no existing test file changed except to share a helper.
- [ ] **Step 5:** `git grep -n "localhost:3000" -- Backend/Server/*.cs Backend/Server/**/*.cs` → nothing (the addresses live in the settings file now).
- [ ] **Step 6: Local development, for real.** With the API started from source as always: `node scripts/api-smoke.mjs` → all pass; `node scripts/realtime-smoke.mjs` → all pass; a signed-in request with a tampered token is refused and the API's output shows a line saying why.
- [ ] **Step 7:** `npm run walk` → exits 0 (the website on `http://localhost:3000` is still allowed).
- [ ] **Step 8: Commit** (`feat: the server reads every setting from configuration, refuses to start on a bad one, and has a health address`). The message ends with your own `Co-Authored-By:` line.

### Task 2: The image, and a script that proves it

**Files:**
- Rewrite: `Dockerfile`, `.dockerignore`
- Create: `scripts/container-smoke.mjs`
- Modify: `package.json` (the script `container:smoke`)

**Interfaces:**
- Consumes: Task 1's settings, failures and `/healthz`; `scripts/api-smoke.mjs` and `scripts/realtime-smoke.mjs` (both take `API_BASE_URL`); `localKeys()` from `scripts/local-supabase.mjs`.
- Produces: `npm run container:smoke`, which builds `gaiaproject-server:smoke`, runs the eight cases of the spec's section 4 numbered as there, prints one line per failed case and the image's size, exits 1 if any failed, and removes its containers whatever happened.

- [ ] **Step 1: The script first**, cases 1 to 8. The container for cases 1 to 5 gets: `Database__ProjectUrl=http://host.docker.internal:54321`, `Database__SecretKey` from `localKeys()`, `Authentication__ValidIssuer=http://127.0.0.1:54321/auth/v1`, `App__AllowedOrigins=https://game.example`, published on port 5081. Cases 2 and 3 run the two smoke scripts as child processes with `API_BASE_URL=http://localhost:5081` and pass when they exit 0. Case 4 sends requests with an `Origin` header and reads `Access-Control-Allow-Origin`. Case 5 reads the user id inside the container and looks for the development settings file in it. Case 6 starts four short-lived containers and reads each one's exit code and log. Case 7 starts one with `PORT=9090`. Case 8 starts one with a wrong issuer and reads its log after a signed-in request (a user from `createUser`) is answered 401.
- [ ] **Step 2: Run it** with today's `Dockerfile`: the build fails (it names a deleted project), so every case fails. Keep the output.
- [ ] **Step 3: The `Dockerfile` and `.dockerignore`** of the spec's section 1: the two stages; project files copied and restored before the sources; `--platform=$BUILDPLATFORM` on the build stage and `-a $TARGETARCH` on restore and publish; `WORKDIR`, exec-form `ENTRYPOINT`, `USER $APP_UID`; no setting and no environment name in the image; the build context reduced to what the build needs, without any `appsettings.Development.json`.
- [ ] **Step 4: Run the script** → 8 of 8. Then see four cases fail for their own reason and restore each time: case 4 with `http://localhost:3000` given as the allowed address; case 5 without the `USER` line, and again without the ignore line for the development settings; case 6 with the empty secret key replaced by a real one (the case must notice the container did not exit); case 8 with the right issuer. Keep the outputs.
- [ ] **Step 5: Once, by hand:** `docker buildx build --platform linux/amd64 -t gaiaproject-server:amd64-check .` → succeeds; then remove that image. Report the time it took.
- [ ] **Step 6:** `docker ps -a --filter name=gaiaproject` → nothing left; ports 5081 and 9090 free; `git status --short` shows only this task's files.
- [ ] **Step 7: Commit** (`feat: a container image of the server, and a smoke script that runs it against the local stack`). The message ends with your own `Co-Authored-By:` line.

### Task 3: Written down: the README and the skills

**Files:** `README.md`; `.claude/skills/local-dev/SKILL.md`, `.claude/skills/local-ci/SKILL.md`, `.claude/skills/api-contract/SKILL.md`, `.claude/skills/dev-flow/SKILL.md` only where it describes what this step changed.

- [ ] **Step 1: README.** Read it whole first. Whatever it says about running, building or deploying with Auth0, MongoDB or Azure is replaced by: the three parts (the website's static files, the server's container, a Supabase project); the table of settings of the spec's section 2; how to run everything locally, in a few commands, pointing at the `local-dev` skill for the rest; how to build and try the container (`npm run container:smoke`; `docker buildx build --platform linux/amd64` for a host on another processor); a plain statement that hosting is not decided and that the two GitHub workflows still describe the old Azure deployment. Sections about the game itself, the licence and credits stay as they are.
- [ ] **Step 2: Skills**, the spec's section 5: `local-dev` gains the container smoke (port 5081; needs Docker and the stack) and loses whatever it says about the old `Dockerfile`; `local-ci` is corrected where it describes the `Dockerfile` or the settings, and names the paths after whose change the container smoke is run by hand (`Dockerfile`, `.dockerignore`, `Backend/Server/Program.cs`, `Backend/Server/appsettings*.json`, the settings code of Task 1), saying it is not one of its own checks; `api-contract` says `/healthz` is outside the contract with the website.
- [ ] **Step 3:** `git grep -n -i -e "Backend/Endpoint" -e "dotnet/sdk:6" -- README.md .claude/skills Dockerfile` → nothing, or only a line that says what the GitHub workflows still do. Every command the README gives is run once and works (or is marked in the report as not run, with the reason).
- [ ] **Step 4: Commit** (`docs: the README and the skills describe the container and its settings`). The message ends with your own `Co-Authored-By:` line.

### Task 4: Run the `local-ci` skill on the sides the diff selects

- [ ] **Step 1:** Run the `local-ci` skill exactly as written on the range from this plan's base commit (the controller names it in the dispatch) to HEAD. Then, because this step changed the `Dockerfile` and the start-up settings: `npm run container:smoke` → 8 of 8. Report the table. Fix nothing: a failure is the result of this task.
