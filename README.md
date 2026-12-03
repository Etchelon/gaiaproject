# Gaia Project

Full implementation of the Gaia Project board game as a web app.

The app is optimized for desktop and also works nicely on mobile but it's not optimal: the game has lots of information to show but there's not much space on a mobile screen for all of those :)
The app requires authentication and currently users can only be invitated as it seems it's not legal to provide a free implementation of this game because of digital copyrights acquired by Digidiced. For more details on what another implementer went through see [this thread](https://forum.boardgamers.space/topic/53/site-is-now-publicly-available) [and this other thread](https://forum.boardgamers.space/topic/94/big-news-on-bgs-and-digidiced) :)

## Gameplay

Currently you can play by inviting users to your game, no public queues have been implemented.
It is possible to play with 2 to 4 people, or alone against the Automa.
Faction selection can be free, random or you can choose to have an auction, in which case the factions can either be chosen by players or determined randomly.
With 3 players, the map is always X shaped with 8 sectors, to make it a bit stricter and maintain the tension high.

![Game setup](https://i.imgur.com/MH4YXkq.png "Game setup")

The game page is heavily inspired by Boardgame Arena, with the board taking most of the space and player information and logs on the right, with the difference that the board elements are grouped in tabs instead of being stacked vertically, so there is no need to scroll to access different boards. Actions and the state of the active player is placed in a status bar above the board.

![Game page](https://i.imgur.com/LFe5oCN.png "Game Page")

## Architecture

Three parts:

-   **The website**: a SvelteKit app (`Frontend/Web`, Svelte 5, built with `adapter-node`). It is rendered on a server, so it needs a Node host, not a static one. Its server is the only thing that calls the .NET server; the browser talks to it and, for live updates, to Supabase. It is installable (a web app manifest) and has no offline mode.
-   **The server**: a .NET 11 web API (`Backend/Server`) that runs in a container (`Backend/Dockerfile`, built with `Backend/` as the context). It speaks plain HTTP only and keeps nothing in memory.
-   **A Supabase project**: sign-in, the database and the live updates (the browser listens to Supabase directly).

## The Lost Fleet expansion

The expansion is being built on the branch `epic/implement-lost-fleet`. Where it stands and what comes next:
`docs/superpowers/lost-fleet-handover.md`.

## License

This software is provided under the MIT license, and you can freely download and use it if you want, keeping in mind the aforementioned limitations regarding public distribution of the app. I'm in no way responsible of how you will use this software.

## Settings of the server

The server reads its settings from .NET configuration: in a container each is an environment variable (`Section__Key`), locally they are in `Backend/Server/appsettings.Development.json`. Each value is trimmed of surrounding white space. A missing or malformed required setting stops the server at start, with a message that names it.

| Setting | Meaning | Required |
|---|---|---|
| `Database__ProjectUrl` | the Supabase project's address, without a path (`https://<ref>.supabase.co`) | yes |
| `Database__SecretKey` | the project's secret key (the server writes games with it) | yes |
| `App__AllowedOrigins` | the website addresses allowed to call the server, one string, separated by commas | yes |
| `Authentication__ValidIssuer` | who signs the sign-in tokens | no: defaults to the project URL followed by `/auth/v1` |
| `Authentication__ValidAudience` | the audience of the tokens | no: defaults to `authenticated` |
| `Recording__Directory` | where the development recorder writes | no: unset means no recorder |
| `PORT` | the port to listen on, outside Development only | no: unset, the base image's `ASPNETCORE_HTTP_PORTS` (8080) decides. When set, it replaces that setting, so a host that also sets `ASPNETCORE_URLS` overrides it |

The image holds no setting and no secret. The server answers `GET /healthz` (and `HEAD`) with 200 `ok` (no database access), for hosts that check the container is up, and `GET /healthz/db` (and `HEAD`) with 200 `ok` after one real read of the database, or 503 when that read fails; the website never calls either. The second is what the database's keep-awake job pings (see below).

## Run it locally

You need Node JS, the .NET 11 SDK and Docker. From the repository root:

```
pnpm install                                               # the repository's tooling and the website (pnpm, only versions 14 days old or more)
pnpm supabase:start                                        # the local Supabase stack (in Docker)
dotnet run --project Backend/Server --launch-profile Server   # the server, on http://localhost:5080
cd Frontend/Web && pnpm dev                                # the website, on http://localhost:3000
```

No secret or user setting is needed: the local stack's keys are the same on every machine and are in the files. Sign-in is a link sent by email, which lands in Mailpit (http://127.0.0.1:55324). The `local-dev` skill (`.claude/skills/local-dev/SKILL.md`) has the rest: ports, start-up errors, recordings and the scripted walk.

Tests: `dotnet test ./Backend/Test/Engine.Test/ -c Release` and `dotnet test ./Backend/Test/Server.Test/ -c Release`. `node scripts/api-smoke.mjs`, `node scripts/realtime-smoke.mjs` and `node scripts/recording-smoke.mjs` (the server must run from source) need the stack and the server on port 5080. The website has `pnpm check` and `pnpm build` (in `Frontend/Web`), `node scripts/web-smoke.mjs` and `node scripts/web-play.mjs`, and `pnpm walk` (`pnpm walk:full` plays a whole game): those need the stack, the server and the website running.

The base game's rules have their own tests in `Backend/Test/Rules.Test`: one test (or more) per row of its `CHECKLIST.md`, tied to the row by `[Trait("Rule", "<Id>")]`, with expected values taken from the rulebook and the FAQ, never from the engine's output. A new rule test goes in the folder of its rulebook chapter (namespace `Rules.Test.<Folder>`), with a new or existing checklist row. A test the engine fails carries `[Trait("Status", "KnownBug")]` and has a row in `KNOWN-BUGS.md`; CI skips those tests, so after an engine fix run `pnpm rules:coverage`, which lists the known-bug tests that now pass. To retire a fixed bug: drop the test's `Status=KnownBug` trait, set its checklist row to `tested`, remove its `KNOWN-BUGS.md` row and any `known bug` rows of `COVERAGE-EXCEPTIONS.md` that name it, then run `pnpm rules:coverage` until it exits 0.

## The container

```
pnpm container:smoke
```

builds the image (`docker build Backend`, tagged `gaiaproject-server:smoke`, about 400 MB), starts containers on port 5081 against the local Supabase stack, runs `api-smoke` and `realtime-smoke` against one of them, checks `/healthz/db` (a real read of the local database), and checks the settings rules, the port, the non-root user and the refusals. It needs Docker and the running local stack; its containers are named `gaiaproject-smoke-<case>` and are removed by name at the end (Ctrl-C included). The image it replaces is removed when it was built by the script (it carries the label `gaiaproject.smoke`).

To build for a host on another processor than yours (most hosts are amd64):

```
docker buildx build --platform linux/amd64 -t <name> Backend
```

add `--load` to keep the image locally.

## Shipping a change

Once the server, the website and the database are set up (the sections below), a change goes live in this order, each step from a clean checkout of the branch being shipped:

1. `pnpm supabase:push`, when the change has a new migration: it lists the migrations the hosted project lacks and asks before applying them (`--yes` skips the question, `--dry-run` only lists them).
2. `pnpm server:deploy`, when the change touches `Backend/`: it builds and deploys a new image to the Cloud Run service, keeping the service's settings, then checks `/healthz/db` answers 200.
3. Merge the pull request: Vercel builds and deploys the website from `main`.

The database goes first because the new server reads the new columns, and the server before the website because the new website calls the new server. Both scripts refuse to run with uncommitted changes, so what goes up is always a commit.

## Deploying the server to Google Cloud Run

Prepared and written from the documentation, **not run**: no Google Cloud account was available when this was written (`gcloud` was not installed on the machine). Every command below was checked against the current Google Cloud documentation (the pages on deploying from source, on secrets, on billing settings and the `gcloud run deploy` reference), not executed. Values you must supply are in `<angle brackets>`. Run everything from the repository root.

**1. Install the gcloud CLI and sign in.** On macOS (use `google-cloud-cli-darwin-x86_64.tar.gz` instead on an Intel machine; `uname -m` tells which you have):

```
curl -O https://dl.google.com/dl/cloudsdk/channels/rapid/downloads/google-cloud-cli-darwin-arm.tar.gz
tar -xf google-cloud-cli-darwin-arm.tar.gz
./google-cloud-sdk/install.sh        # answer Y to the PATH question, then open a new terminal
gcloud init                          # opens a browser to sign in, then asks for the project (create one with a billing account first)
gcloud auth list                     # check
```

Cloud Run needs a Google Cloud project with billing enabled (a card), even when the usage stays inside the free allowance.

**2. Choose a region next to the Supabase project's.** The server reads the database on almost every request, so the distance between the two matters more than the distance to the players. The project's region is in the Supabase dashboard (Project Settings, General). Pick the Cloud Run region in the same city or country from https://cloud.google.com/run/docs/locations (for a Supabase project in `eu-central-1`, Frankfurt, that is `europe-west3`).

```
gcloud config set project <project id>
gcloud config set run/region <region>
gcloud services enable run.googleapis.com cloudbuild.googleapis.com artifactregistry.googleapis.com secretmanager.googleapis.com
```

The first deploy from source also creates an Artifact Registry repository named `cloud-run-source-deploy` in that region by itself. If the deploy fails with a permission error on the build, grant the build account its role (it can take a couple of minutes to apply):

```
gcloud projects add-iam-policy-binding <project id> \
  --member=serviceAccount:<project number>-compute@developer.gserviceaccount.com \
  --role=roles/run.builder
```

(`gcloud projects describe <project id> --format='value(projectNumber)'` prints the project number.)

**3. Store the Supabase secret key in Secret Manager.** The key is the project's secret key (Supabase dashboard, Project Settings, API Keys), never the publishable one. It never goes into a file of this repository.

```
gcloud secrets create supabase-secret-key --replication-policy=automatic
printf '%s' '<the Supabase secret key>' | gcloud secrets versions add supabase-secret-key --data-file=-
```

Give the service's account access to it. A Cloud Run service runs as the project's default Compute Engine account unless you pass `--service-account` to the deploy:

```
gcloud secrets add-iam-policy-binding supabase-secret-key \
  --member=serviceAccount:<project number>-compute@developer.gserviceaccount.com \
  --role=roles/secretmanager.secretAccessor
```

**4. Deploy from source.** `--source Backend` makes Google Cloud build `Backend/Dockerfile` with `Backend/` as the context (the same image `docker build Backend` makes). Public access is needed because the website's server calls this address without a Google sign-in; the game's own checks (Supabase sign-in tokens) still apply to each route.

```
gcloud run deploy gaiaproject-server \
  --source Backend \
  --region <region> \
  --allow-unauthenticated \
  --min-instances 0 \
  --max-instances 2 \
  --memory 512Mi \
  --cpu-throttling \
  --set-env-vars 'Database__ProjectUrl=https://<project ref>.supabase.co,App__AllowedOrigins=<the website address, for example https://gaia.example.com>' \
  --set-secrets 'Database__SecretKey=supabase-secret-key:latest'
```

`--cpu-throttling` is request-based billing (CPU only while a request is being served), `--min-instances 0` lets the service scale to zero, and `--max-instances 2` is a small cap. Cloud Run sets `PORT` itself; the server listens on it. Answer `y` if it offers to enable an API. The website's address goes into `App__AllowedOrigins` exactly as a browser writes it: scheme and host, no path and no trailing slash. For several addresses, put them in a file instead of the command line (`--env-vars-file`, YAML) since commas separate the variables. To change one variable later: `gcloud run services update gaiaproject-server --update-env-vars <NAME>=<value>`. The secret is read when an instance starts, and `latest` follows new versions; after storing a new version, deploy again.

**5. Read back the address and check it.**

```
gcloud run services describe gaiaproject-server --region <region> --format='value(status.url)'
curl -i <service address>/healthz        # 200 ok, touches nothing
curl -i <service address>/healthz/db     # 200 ok after one real read of the database; 503 if the read fails
```

On Cloud Run itself `/healthz` answers 404: Google keeps some addresses ending in "z" for itself and the request never reaches the server (found on the first real deploy). Use `/healthz/db` there, which is also what the keep-awake job calls; `/healthz` still works locally and on other hosts. A 503 on `/healthz/db` means the project address or the secret key is wrong, or the database is paused: the detail is in the service's log (`gcloud run services logs read gaiaproject-server --region <region>`). The website's own settings (Vercel) name the service: `API_BASE_URL=<service address>`.

**6. Start the keep-awake job.** The migration `supabase/migrations/..._keep_awake.sql` schedules a database job that, every 10 minutes, sends one GET to the address stored in the Vault secret `keep_awake_url`. With no such secret it does nothing. In the Supabase dashboard's SQL editor (never in a file of this repository) run:

```sql
select vault.create_secret('<service address>/healthz/db', 'keep_awake_url');
```

To change the address later: `select vault.update_secret((select id from vault.secrets where name = 'keep_awake_url'), '<new address>/healthz/db');`. To stop the pings: `delete from vault.secrets where name = 'keep_awake_url';`. `select * from cron.job_run_details order by start_time desc limit 5;` shows the job's runs, and `select status_code, error_msg from net._http_response order by created desc limit 5;` what the service answered.

**What the hosted Supabase project needs before any of this works.** None of it is applied by the repository's config file to a hosted project:

-   The migrations of `supabase/migrations/` applied to it (including the keep-awake one, which enables `pg_cron` and `pg_net`).
-   Asymmetric JWT signing keys (the server checks sign-in tokens with the project's published keys; a project still on the old shared secret has every signed-in request refused, and the server's start-up log line says so).
-   Realtime on (private channels only, so "allow public access" can stay off).
-   An email sender of your own (Supabase's built-in one allows only a few emails an hour and is for testing).
-   The sign-in email template of `supabase/templates/magic_link.html` pasted into the dashboard (Authentication, Email Templates, Magic Link), and the website's addresses set as Site URL and redirect addresses (Authentication, URL Configuration).

**What is not guaranteed.** Cloud Run may still remove an idle container at any time, and with `--min-instances 0` the first request after a quiet spell waits for a start (a few seconds); the ping every 10 minutes makes this less likely, it does not rule it out. Whether these pings count as activity for Supabase's pause rule on a free project is **not confirmed**: Supabase says free projects pause after about a week of inactivity and does not say what counts. Check the project's page now and then, and unpause it from the dashboard if needed.

## Deploying the website to Vercel

Prepared and written from the documentation, **not run**: nothing was deployed and no Vercel account was used. What was proven on a development machine: `VERCEL=1 pnpm build` in `Frontend/Web` produces the Vercel build output (`.vercel/output`, one Node.js function in `dub1`), and the plain `pnpm build` still produces the Node build. Values you must supply are in `<angle brackets>`. The server (Cloud Run, above) should be up first: the website's setting `API_BASE_URL` is its address.

**How the build picks the adapter.** `Frontend/Web/vite.config.ts` uses `@sveltejs/adapter-vercel` when the environment variable `VERCEL` is set (Vercel's build sets it) and `@sveltejs/adapter-node` everywhere else, so the local proofs and `node build` are unchanged. The function runs on Node.js in the region `dub1` (Dublin), next to the Supabase project in `eu-west-1` and the server in `europe-west1`. Change the region in `vite.config.ts` if the Supabase project or the server is elsewhere. Hobby plans have one function region, which is enough.

**1. Import the repository.** Vercel, Add New, Project, import the GitHub repository, then set:

| Setting (Project Settings, Build and Deployment) | Value |
|---|---|
| Framework Preset | SvelteKit (detected) |
| Root Directory | `Frontend/Web` |
| Include files outside the root directory in the Build Step | on (the default; the lock file and `pnpm-workspace.yaml` are at the repository root, one level up from the Root Directory) |
| Install Command, Build Command, Output Directory | the defaults (no override): Vercel finds `pnpm-lock.yaml` and runs `pnpm install`, then the framework's build (`vite build`) |
| Node.js Version | any: the `engines.node` range (`>=22.17`) in `package.json` overrides the dropdown, and Vercel maps that range to its newest offered major (26.x at the time of writing). The function runtime follows the build's Node, so it is `nodejs26.x` too |

**2. Environment variables, before the first deploy.** Project Settings, Environment Variables.

| Name | Value in production | Needed |
|---|---|---|
| `ENABLE_EXPERIMENTAL_COREPACK` | `1` | at build. Without it Vercel does not read `packageManager` and picks the pnpm for the lock file's format: `lockfileVersion: 9.0` means **pnpm 9 or 10** (Vercel's package-manager page), while this repository needs pnpm 12.4.2 (`packageManager`, `engines.pnpm >=12.4.2`, `engine-strict=true` in `Frontend/Web/.npmrc`, and the 14-day release-age rule in `pnpm-workspace.yaml`). The install would fail on the engine check. Do not remove the pin, the guard or the rule to get past it. |
| `PUBLIC_SUPABASE_URL` | the Supabase project's address, `https://<ref>.supabase.co` | build and run time |
| `PUBLIC_SUPABASE_PUBLISHABLE_KEY` | the project's publishable key (`sb_publishable_...`; public by design, never the secret key) | build and run time |
| `API_BASE_URL` | the Cloud Run service address (`gcloud run services describe gaiaproject-server --region <region> --format='value(status.url)'`), no trailing path | build and run time |

Give the three settings to **Production and Preview** (a preview needs them as much as production). They are not `static`, so the running function reads them from its environment when it starts, but the build also needs all three: SvelteKit runs the app to analyse it during `vite build` and validates them (`Frontend/Web/src/env.ts`); with one missing the build stops with `env_invalid` (seen locally). A changed variable reaches a deployment only after a new build. Do **not** set `ORIGIN`: that variable is adapter-node's.

**3. Production branch.** Vercel deploys the repository's default branch (`main`) to production and every other branch to a preview. To deploy production from `develop/upgrade` instead, change the project's production branch (in the dashboard: Settings, Environments, Production, Branch Tracking; the exact wording was not confirmed from the documentation) before the first deploy.

**4. Deploy, then tell Supabase and the server the address.** Note the production address (`https://<project>.vercel.app` or your own domain).

-   Supabase dashboard, Authentication, URL Configuration: **Site URL** = `https://<site>`; **Redirect URLs** = `https://<site>/auth/confirm`. The sign-in link's address is built from the address the request came to (`<origin>/auth/confirm`), so it must be listed for every address sign-in is started from. For previews add the pattern `https://*-<team-or-account-slug>.vercel.app/**` (Supabase's documented example for Vercel previews; `*` and `**` are its wildcards). Without it, a sign-in started on an unlisted preview does not return to that preview.
-   The sign-in template (`supabase/templates/magic_link.html`) must be in the dashboard (Authentication, Email Templates, Magic Link), see "What the hosted Supabase project needs" above.
-   The server must accept the website: one command, with the website's address as the browser writes it (scheme and host, no trailing slash). For several addresses the `^@^` prefix makes `@` the separator instead of the comma:

```bash
gcloud run services update gaiaproject-server --region <region> \
  --update-env-vars '^@^App__AllowedOrigins=https://<site>@https://<other-address>'
```

**5. Check.** Open `https://<site>/healthz` (prints `ok`), then sign in with an address you own: the mail's link must open `https://<site>/auth/confirm?...` and end signed in.

**Not confirmed from the documentation or on a live deployment.** That Vercel's install really uses pnpm 12.4.2 through Corepack on its Node 26 image (the page names pnpm 12 as supported and Corepack with `ENABLE_EXPERIMENTAL_COREPACK`, but Node stopped bundling Corepack after Node 24); that Corepack finds the `packageManager` pin in the repository root when the install runs from `Frontend/Web`; that the request's address on a Vercel function is the site's real address (the adapter passes Vercel's request through unchanged and SvelteKit takes the origin from `request.url`; this is why `ORIGIN` is not needed). If the first build fails at the install step, the build log says which pnpm ran; a fallback to try is Install Command `npx pnpm@12.4.2 install --frozen-lockfile` and Build Command `npx pnpm@12.4.2 build`.

## Hosting

The server runs on Google Cloud Run and is deployed by hand (see above); the website is built for Vercel, which builds `Frontend/Web` itself once it is connected to the repository. Neither is deployed by GitHub. The `CI` workflow (`.github/workflows/ci.yml`) checks every pull request to `main` and every push to it: the website's install, type check and build (job `Frontend`), and the backend build with the Engine and Server tests (job `Backend`). The tests that need a local Supabase (`Category=LocalSupabase`, `scripts/rls-smoke.mjs`) run only on a developer's machine.

## Free Software and assets used in this project

The dependencies used in this project are obviously listed in the various .csproj and package.json files, but I'd like to explicitly list other valuable assets that I've used to build this app and thank their creators:

-   In the website, I'm using wherever possible the real assets of the game.
    For most of the game components, I've used the assets found in [this amazing project](https://github.com/stones314/GaiaMapGenerator/) by BGG user [Steinar Nerhus](https://boardgamegeek.com/user/Stones)
-   The faction boards were not among the assets provided, so I used the amazing work by [Aaron Cotton (Olagarro)](https://boardgamegeek.com/thread/2197795/gaia-project-graphic-overhaul-work-progress)
-   For the Scoring Board and Research Board, I've scanned the components of my copy of the game and, since I have 0 skills in image editors, had them refined by the very kind BGG user [bokuteki](https://boardgamegeek.com/user/bokuteki)

That should be all, enjoy!
