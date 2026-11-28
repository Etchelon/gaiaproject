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
- No secret in the image or in a committed file. The local stack's fixed keys may sit where they already sit (`appsettings.Development.json`); scripts get them at run time from `localKeys()` (which asks the running stack).
- Nothing leaves this machine: no image is pushed, no registry login, no account, no host. The image this step builds is named `gaiaproject-server:smoke`; every container it starts is named `gaiaproject-smoke-<case>` and is removed, by that exact name, when a script or a task ends. **The local Supabase stack's own containers are named `supabase_*_gaiaproject`: never stop, remove or restart them, and never remove containers by a filter that could match them** (`--filter name=gaiaproject` matches them all).
- No new NuGet or npm dependency.
- Do not touch: `.github/workflows/`, `Frontend/`, `supabase/`.
- Supabase commands only against the local stack. Never `link`, `db push`, `--linked`; do not stop or reset the stack.
- Local addresses: API from source `http://localhost:5080`; the container on `http://localhost:5081`; website `http://localhost:3000`; Supabase API `http://127.0.0.1:54321` (from inside a container: `http://host.docker.internal:54321`). Never port 5000.
- A process or container you start is stopped before you finish; ports 3000, 5080 and 5081 are left free. Never run two walks at once.
- This plan starts only once step 5 is finished: `git grep -n -e MapHub -e AddSignalR -e CachedGameDataProvider -- Backend/Server` and `git status --short` both print nothing. If either prints something, stop and report.
- Tasks 1 and 2 follow the `api-contract` skill where it applies (Task 1 adds a route, `/healthz`, which is outside the contract with the website: no website change goes with it, and Task 3 writes that down).
- A task that changes `Backend/` runs both test projects whole (`dotnet test ./Backend/Test/Engine.Test/ -c Release`, `dotnet test ./Backend/Test/Server.Test/ -c Release`): together they take under a minute.
- Do not run the `local-ci` skill inside a task, and do not run or check `caffeinate`.
- The controller pastes this section into every dispatch: it binds every task.

## Review Focus

1. Local development and the existing tests after the allowed addresses leave the code: the walk still signs in and plays from `http://localhost:3000`. → Task 1 steps 6 and 7.
2. A setting that is present but empty (`Database__SecretKey=`, or allowed addresses of `" , "`), which is what a host's form produces for a blank field: treated as missing. → Task 1 tests, Task 2 case 6.
3. Allowed addresses as a person pastes them: spaces after the commas, a trailing slash (`https://a.example, https://b.example/`). A browser sends no slash, so an unnormalised entry refuses the website silently. Spaces and one trailing slash are trimmed. → Task 1 tests.
4. A Supabase project that is asleep or unreachable when the container starts: the server starts anyway and says so in the log, and a project that publishes no sign-in keys gets the same loud line. → Task 1 step 1 (the two probe tests).
5. `PORT` set to something that is not a port number: start-up fails naming `PORT`. → Task 1 tests.

---

### Task 1: The server takes its settings from configuration and fails loudly

**Files:**
- Create: the code that reads and checks the settings, under `Backend/Server/` (names are yours); its tests and their small host in `Backend/Test/Server.Test/`
- Modify: `Backend/Server/Program.cs` (the allowed addresses, the port, the health address, the start-up line and probe), `Backend/Server/Auth/SignIn.cs` (issuer and audience defaults, when HTTPS is required for the sign-in keys), `Backend/Server/appsettings.json` (the log level of the authentication category), `Backend/Server/appsettings.Development.json` (`App:AllowedOrigins` as one comma-separated string with today's entries; the dead `App:Urls:ReactFrontend` goes)

Follow the `api-contract` skill: this task adds the route `/healthz`, which the website never calls; there is no other side to change.

**Interfaces:**
- Consumes: the server as step 5 leaves it (no hub, no cache).
- Produces: the settings of the Global Constraints, every one read through .NET configuration (`builder.Configuration[...]`, `PORT` included, never `Environment.GetEnvironmentVariable`: tests set them per host, and `Section__Key` environment variables then work by themselves); start-up failures as an exception thrown while the server is built, whose message names the setting in both spellings (`Database:SecretKey` and `Database__SecretKey`: Task 2 looks for the second in a container's log); `GET /healthz`.

- [ ] **Step 0:** The precondition of the Global Constraints (step 5 finished, clean tree).
- [ ] **Step 1: The tests first.** `Server.Test` has no way to make a sign-in token (its hosts replace sign-in with `TestAuthHandler`), so this task writes a small host of its own, with no new package (everything below comes with the server's JwtBearer reference):
  - a `WebApplicationFactory<ServerAssembly>` that sets `UseEnvironment(...)` and `UseSetting(...)` per case and does **not** add `TestAuthHandler`;
  - an ECDsa P-256 key made in the test; ES256 tokens signed with `JsonWebTokenHandler` (claims `sub`, `iss`, `aud`, `exp`); the public key given to the server with `services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, o => o.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(config))`;
  - `IProvideUserData` and `IProvideGameData` replaced by `InMemoryUserData` and `InMemoryGameData`, as `ReplayApplication` does; "accepted" is 200 on `api/GaiaProject/UserGames?kind=active`, "refused" is 401;
  - a small `ILoggerProvider` in the test project that keeps the lines, added with `ConfigureLogging`;
  - a start-up failure is asserted on the exception's whole text (`ex.ToString()`): the factory may wrap it;
  - no test calls the internet: a default is read from `IOptionsMonitor<JwtBearerOptions>` where a request would need a real project.

  **New behaviour (these fail today):**
  - `GET /healthz` → 200, body `ok`, without a user.
  - Without `Authentication:ValidIssuer`, a token whose issuer is the project URL + `/auth/v1` is accepted and one with another issuer is refused; without `Authentication:ValidAudience`, audience `authenticated` is accepted.
  - Production, each fails to start with the setting's name in the text: `Database:SecretKey` missing; the same set to `""`; `Database:ProjectUrl` set to `""`, to `not-a-url`, to `http://example.com`; `App:AllowedOrigins` missing, set to `""`, set to `" , "`; an origin `https://a.example/path`; `PORT` set to `abc`.
  - Production, each starts: `Database:ProjectUrl` `http://host.docker.internal:54321` and `http://127.0.0.1:54321`; `https://localhost:9/` (the trailing slash is trimmed: the issuer the options hold is `https://localhost:9/auth/v1`); `App:AllowedOrigins` `https://a.example, https://b.example/` allows a cross-origin request from `https://a.example` and from `https://b.example`, and not from `https://c.example`.
  - Production: a cross-origin request from `http://localhost:3000` is not allowed when the setting does not list it.
  - Production: a token with a wrong issuer is refused, and a captured line of a category starting with `Microsoft.AspNetCore.Authentication` says why (`IDX10205` or "Failed to validate the token"). This must be seen failing with the `appsettings.json` line of step 3 absent.
  - The start-up line: one captured line holds the project address, the issuer, the audience, the sign-in key address and the allowed addresses.
  - The sign-in keys at start, with the probe's document retriever (or HTTP client) taken from the services so a test can replace it: (a) project URL on a port nothing answers on → exactly one error line carrying the spec's meaning ("no sign-in token can be checked…"), and `/healthz` still answers 200; (b) a key set of `{"keys":[]}` → the same line.

  **Guards (these pass today and must keep passing; do not bend them into failing first):**
  - Development with the committed `appsettings.Development.json` values starts, and a cross-origin request from `http://localhost:3000` is allowed.
  - Development with `PORT` set to `abc` starts (the port setting is ignored in Development).
  - The secret key's value is in no captured log line of a start.

  Run them: the new-behaviour tests fail, the guards pass.
- [ ] **Step 2: Implement** the spec's sections 2 and 3 and the port and proxy rules of section 1, the smallest way: read, check, throw with the setting's name; allowed addresses from the setting (split on commas, trim spaces and one trailing slash, drop empties, and an empty result is "missing"); issuer and audience defaults; HTTPS required for the sign-in keys by the spec's rule; `PORT` outside Development, on every interface; `/healthz`. No `UseHttpsRedirection`, no forwarded-headers code.
- [ ] **Step 3: The log.** The start-up line; the sign-in keys fetched once at start without delaying or failing the start; `appsettings.json` raises the `Microsoft.AspNetCore.Authentication` category to Information.
- [ ] **Step 4:** `dotnet build Backend/Backend.sln -c Release` → 0 errors; both test projects → all pass, the new tests included; report the counts before and after; no existing test file changed except to share a helper.
- [ ] **Step 5:** `git grep -n "localhost:3000" -- 'Backend/Server/*.cs'` → nothing (the addresses live in the settings file now).
- [ ] **Step 6: Local development, for real** (a guard: none of this proves the log-level change, which the test of step 1 does). With the API started from source as always: `node scripts/api-smoke.mjs` → all pass; `node scripts/realtime-smoke.mjs` → all pass.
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

- [ ] **Step 1: The script first**, cases 1 to 8. Every container is named `gaiaproject-smoke-<case>` and removed by that name in a `finally`. The **main container** (cases 1 to 5) gets: `Database__ProjectUrl=http://host.docker.internal:54321`, `Database__SecretKey` from `localKeys()`, `Authentication__ValidIssuer=http://127.0.0.1:54321/auth/v1`, `App__AllowedOrigins=https://game.example`, published as `-p 5081:8080`. Every other container gets the same settings with only the one under test changed.
  - Cases 2 and 3 run the two smoke scripts as child processes with `API_BASE_URL=http://localhost:5081` and pass when they exit 0.
  - Case 4 sends requests with an `Origin` header and reads `Access-Control-Allow-Origin`.
  - Case 5 reads the user id inside the container and looks for `appsettings.Development.json` in it.
  - Case 6 starts four short-lived containers (no port published) and, for each, requires that it has exited within 10 seconds, with a non-zero code, and that its log holds the setting's environment spelling (`Database__SecretKey`, `Database__ProjectUrl`, `App__AllowedOrigins`).
  - Case 7, after the main container is removed: `PORT=9090`, published as `-p 5081:9090`; `/healthz` answers on 5081.
  - Case 8, after that: a wrong issuer (`Authentication__ValidIssuer=https://wrong.example/auth/v1`), on 5081. The script notes the log, makes a signed-in request (a user from `createUser`) that is answered 401, and requires that the lines **added since** hold `IDX10205` or "Failed to validate the token" (the start-up line also prints the issuer: it must not be what satisfies the case).
- [ ] **Step 2: Run it** with today's `Dockerfile`: the build fails (it names a deleted project) and the script exits 1 saying so. Keep the output. (The cases' own failures are shown in step 4.)
- [ ] **Step 3: The `Dockerfile` and `.dockerignore`** of the spec's section 1:
  - two stages; `--platform=$BUILDPLATFORM` on the build stage and `ARG TARGETARCH` inside it;
  - the five project files copied first (`Backend/Server`, and `Backend/Libraries/` `Common`, `Core`, `Engine`, `ViewModels`), then `dotnet restore Backend/Server/Server.csproj -a $TARGETARCH` (the project, not the solution: the solution lists the test projects, which are not in the build context);
  - then the sources and `dotnet publish Backend/Server -c Release -a $TARGETARCH --no-restore`;
  - final stage: `WORKDIR`, exec-form `ENTRYPOINT`, `USER $APP_UID`; no setting and no environment name;
  - the build context reduced to what the build needs, without any `appsettings.Development.json`.
- [ ] **Step 4: Run the script** → 8 of 8. Then see these fail for their own reason, restoring each time (keep the outputs):
  - case 4 with `http://localhost:3000` given as the allowed address;
  - case 5 without the `USER` line, and again without the ignore line for the development settings;
  - case 6 with the empty secret key replaced by the real one (the case must notice the container did not exit);
  - case 7 with the port handling of Task 1 switched off in a scratch build;
  - case 8 with the right issuer, and again with the wrong issuer but the `Microsoft.AspNetCore.Authentication` line removed from `Backend/Server/appsettings.json` in a scratch build.
  The scratch changes to Task 1's files are reverted (`git status --short` shows none of them) before the next step.
- [ ] **Step 5: Once, by hand:** `docker buildx build --platform linux/amd64 -t gaiaproject-server:amd64-check .` → succeeds; then remove that image. Report the time it took.
- [ ] **Step 6:** `docker ps -a --filter "name=^gaiaproject-smoke-" --format '{{.Names}}'` → nothing; `docker ps --format '{{.Names}}' | grep -c '^supabase_.*_gaiaproject$'` → the same count as before the task (note it in step 1); ports 5081 and 9090 free; `git status --short` shows only this task's files.
- [ ] **Step 7: Commit** (`feat: a container image of the server, and a smoke script that runs it against the local stack`). The message ends with your own `Co-Authored-By:` line.

### Task 3: Written down: the README and the skills

**Files:** `README.md`; `.claude/skills/local-dev/SKILL.md`, `.claude/skills/local-ci/SKILL.md`, `.claude/skills/api-contract/SKILL.md`, `.claude/skills/dev-flow/SKILL.md` only where it describes what this step changed.

- [ ] **Step 1: README.** Read it whole first. The Azure build badges at its top go (they point at pipelines of the old deployment). Whatever it says about running, building or deploying with Auth0, MongoDB or Azure is replaced by: the three parts (the website's static files, the server's container, a Supabase project); the table of settings of the spec's section 2; how to run everything locally, in a few commands, pointing at the `local-dev` skill for the rest; how to build and try the container (`npm run container:smoke`; `docker buildx build --platform linux/amd64` for a host on another processor); a plain statement that hosting is not decided and that the two GitHub workflows still describe the old Azure deployment. Sections about the game itself, the licence and the credits stay as they are, except a credit for a library the project no longer uses (the MongoDB repository library), which goes.
- [ ] **Step 2: Skills**, the spec's section 5. Find Task 1's settings code with `git show --stat` of its commit. `local-dev` gains the container smoke (port 5081; needs Docker and the stack), and every line of it this step made false is corrected: where the allowed website addresses live (the settings file now, not `Program.cs`), the table of settings (a row for the allowed addresses), "there is no health endpoint", and the start-up error messages; `local-ci` is corrected where it describes the `Dockerfile` or the settings, and names the paths after whose change the container smoke is run by hand (`Dockerfile`, `.dockerignore`, `Backend/Server/Program.cs`, `Backend/Server/appsettings*.json`, the settings code of Task 1), saying it is not one of its own checks; `api-contract` says `/healthz` is outside the contract with the website.
- [ ] **Step 3:** `git grep -n -i -e "Backend/Endpoint" -e "dotnet/sdk:6" -- README.md .claude/skills Dockerfile` → nothing, except a line that says what the GitHub workflows still do and `api-contract`'s pointer to the last commit that had the old server (`ef9d14a`), which stays. Every command the README gives is run once and works, except the ones that stop or reset the stack, which are marked "not run" in the report.
- [ ] **Step 4: Commit** (`docs: the README and the skills describe the container and its settings`). The message ends with your own `Co-Authored-By:` line.

### Task 4: Run the `local-ci` skill on the sides the diff selects

- [ ] **Step 1:** Run the `local-ci` skill exactly as written on the range from this plan's base commit (the controller names it in the dispatch) to HEAD. Then, because this step changed the `Dockerfile` and the start-up settings: `npm run container:smoke` → 8 of 8. Report the table. Fix nothing: a failure is the result of this task.
