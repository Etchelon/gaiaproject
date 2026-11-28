# Backend modernization, step 6: the server in a container

Date: 2026-11-28. Branch: `develop/upgrade`. Sixth and last step of the
roadmap in `2026-11-27-backend-step1-playable-on-local-supabase-design.md`.
The first half (a container that runs anywhere) is not reviewed by the owner
before building, on their instruction of 2026-11-27 ("keep going until the
end of the whole macro-plan, or until you need me"). The second half
(putting it on the internet) needs the owner and is only listed here.

## Why

The owner wants the game available to their community without an Azure
account ("possibly containerize the server app for deployment... somewhere.
Not sure where"). After step 5 the server keeps nothing in memory and speaks
plain HTTP only (live updates go from the browser straight to Supabase), so
it fits any host that runs a container, including the ones that put it to
sleep when nobody plays.

What is in the repository today cannot be deployed: the `Dockerfile`
builds `Backend/Endpoint` (deleted in step 3) on .NET 6, the allowed
website addresses are written in the code (all local), and a missing
setting shows up as "every request is refused" rather than as an error at
start.

## Goal

- `docker build` at the repository root makes an image of
  `Backend/Server` on .NET 11, and a container of it, given a handful of
  environment variables, serves the game against a Supabase project.
- Proven on this machine: the container, pointed at the local Supabase
  stack, passes the same smoke scripts as the server run from source.
- Everything a host needs to know is written down in one place.

## Non-goals (this half)

- Choosing a host, creating accounts, a hosted Supabase project, sign-in
  email delivery, a domain: the owner's (second half, below).
- The website's own hosting and its build pipeline.
- The two GitHub workflows (both deploy to Azure on a push to `main`).
  They are not touched here: what replaces them depends on the host. They
  are flagged for the owner, since merging to `main` would run them.
- A smaller or faster image (trimmed, ahead-of-time compiled, "chiseled").
  The Supabase client and the stored-game format lean on reflection;
  trimming is a risk without a need.

## Anti-goals

- A secret in the image or in a committed file. The image holds no
  setting; the secret key arrives as an environment variable at run time.
- A container that starts and then refuses everybody because a setting is
  missing or wrong, with nothing in its log saying which.
- Local development changing: `dotnet run` with the Development profile
  behaves exactly as today, with no new variable to set.

## Approaches

1. **A plain two-stage `Dockerfile`, settings through environment
   variables (chosen).** Every host named below either builds a
   `Dockerfile` from the repository or runs an image built from one.
2. **The .NET SDK's own container build (`dotnet publish` with
   `PublishContainer`), no `Dockerfile`.** One file fewer, but hosts
   that build from the repository look for a `Dockerfile`, and the build
   then needs the .NET SDK wherever it runs.
3. **A trimmed, self-contained binary on a minimal image.** Smaller and
   quicker to wake, at the risk named in the non-goals.

## Design

### 1. The image

- `Dockerfile` at the root, rewritten. Build stage on
  `mcr.microsoft.com/dotnet/sdk:11.0`: the project files of
  `Backend/Server` and of the libraries it references are copied and
  restored first (so a code change does not download the packages again),
  then the sources, then `dotnet publish Backend/Server -c Release`.
  Final stage on `mcr.microsoft.com/dotnet/aspnet:11.0`, running as the
  image's unprivileged user, not root.
- The map data file the Engine reads next to the executable must be in the
  published output (the proof below fails if it is not: no game can be
  created without it).
- `.dockerignore`, rewritten: the build needs `Backend/` only, without
  `bin/`, `obj/` and the test projects. Everything else stays out of
  the build context (the website, `node_modules`, `.git`, the walk's
  screenshots, local recordings, `supabase/`, `docs/`).
- **Port.** The server listens on 8080 in the container (the base image's
  default). Hosts that choose the port themselves pass it in `PORT`: when
  `PORT` is set the server listens on it instead. Plain HTTP: the host
  terminates HTTPS in front of it.

### 2. Settings

All through .NET's configuration, so each is an environment variable in
the container (`Section__Key`) and a line of
`appsettings.Development.json` locally:

| Setting | Meaning | Required |
|---|---|---|
| `Database__ProjectUrl` | the Supabase project's address | yes |
| `Database__SecretKey` | the project's secret key (the server writes games with it) | yes |
| `App__AllowedOrigins` | the website addresses allowed to call the server, separated by commas | yes outside Development |
| `Authentication__ValidIssuer` | who signs the sign-in tokens | no: defaults to the project URL followed by `/auth/v1` |
| `Authentication__ValidAudience` | the audience of the tokens | no: defaults to `authenticated` |
| `Recording__Directory` | where the development recorder writes | no: unset means no recorder |
| `PORT` | the port to listen on | no: 8080 |

- The list of allowed addresses that is in the code today moves, unchanged,
  to `appsettings.Development.json`, so local development is as before.
- **Start-up fails, naming the setting,** when a required one is missing or
  empty, when `Database__ProjectUrl` is not an absolute http or https
  address, or when an allowed origin is not one. The message goes to the
  log and the process exits with a non-zero code.
- The explicit issuer stays possible because the local container needs it:
  it reaches the local stack at `http://host.docker.internal:54321`,
  while the tokens that stack signs name `http://127.0.0.1:54321/auth/v1`.

### 3. A health address

`GET /healthz` answers 200 with the text `ok`, for anyone, without
touching the database. Hosts call it to know the container is up; it is
also what a "keep awake" ping would call.

### 4. Proof, on this machine

One script (`scripts/container-smoke.mjs`, run as
`npm run container:smoke`) that builds the image, starts a container on
port 5081 against the local Supabase stack, and stops and removes it at the
end whatever happened:

1. `/healthz` answers 200 within 30 seconds of the start.
2. `api-smoke` passes whole against the container (`API_BASE_URL`).
3. `realtime-smoke` passes whole against the container.
4. A request from an allowed website address gets the cross-origin
   permission header; one from another address does not.
5. The process in the container does not run as root.
6. A container started without `Database__SecretKey` exits within 10
   seconds with a non-zero code and a log line that names the setting; the
   same for `App__AllowedOrigins`.
7. With `PORT=9090` the server answers on 9090.

The image's size is printed. The development recorder is off in the
container, so `recording-smoke` is not part of this.

In-process tests (`Server.Test`): the health address; the defaults of the
issuer and the audience; each start-up failure, by message.

### 5. Written down

- `README.md`: its sections on running and deploying describe Auth0,
  MongoDB and Azure. They are replaced by: the three parts (the website's
  static files, the server's container, a Supabase project), the table of
  settings above, how to run it all locally (pointing at the commands the
  `local-dev` skill keeps), how to build and try the container, and a
  plain statement that hosting is not decided yet.
- Skills: `local-dev` (the container smoke; port 5081), `local-ci`
  (the container smoke is run when `Dockerfile`, `.dockerignore` or
  `Backend/Server` start-up code changes; it needs Docker and the stack).

## The second half: what the owner has to decide or do

Listed so that nothing is forgotten; none of it is built in this step.

1. **Where the container runs.** It is stateless, HTTP only, and wakes in a
   few seconds, so "sleeps when idle" hosts fit. To compare when deciding:
   Google Cloud Run (free allowance, sleeps to zero, needs a Google Cloud
   account with a card), Render (a free web service that sleeps after 15
   idle minutes and wakes slowly), Koyeb, Fly.io and Railway (a few euros a
   month), or a small rented server with Docker (most control, most
   upkeep). Prices and free allowances change: check them on the day.
2. **A hosted Supabase project.** Its database gets the migrations of
   `supabase/migrations/` (a `supabase db push`, which the working rules
   of this branch forbid without the owner). Free projects are paused after
   a week without activity, which matters for a game played around a yearly
   tournament.
3. **Sign-in emails.** Supabase's built-in sender is for testing (a few
   emails an hour). Real use needs an email service plugged into the
   project, and the project's allowed redirect addresses set to the
   website's.
4. **Who may sign up.** Today anyone with the address can. Invitation
   only, or an allow-list for the community, is a choice.
5. **The website's hosting.** It is static files and uses `#/` routes, so
   GitHub Pages, Cloudflare Pages or Netlify all serve it as it is. Its
   production settings are three addresses and the publishable key.
6. **The GitHub workflows and `main`.** Both existing workflows deploy to
   Azure on a push to `main`; `main`'s protection asks for two checks
   that no workflow produces. Before the migration is merged they are
   replaced by a check workflow (build, tests) and whatever the chosen host
   needs.
7. **Leftovers on the website** (for its own wishlist): the Auth0 settings
   and code that nothing uses any more.

## Decisions the owner may want to revisit

- **The standard ASP.NET image, not a minimal one.** Larger (about 230 MB)
  but ordinary; a switch to the "chiseled" image is one line.
- **The issuer defaults to the project's own address.** One setting fewer
  for a hosted project; an explicit value still wins.
- **Start-up is strict.** A missing allowed-origins list stops the server
  outside Development instead of serving nobody silently.
- **The README is rewritten in part.**

## Left to the builder

- The names of the code that reads and checks the settings.
- Whether the container smoke shells out to `docker` directly or through
  a small helper; how it waits for the container.
- The exact wording of the README.
