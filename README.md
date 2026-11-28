# Gaia Project

Full implementation of the Gaia Project board game as a web app.

The app is optimized for desktop and also works nicely on mobile but it's not optimal: the game has lots of information to show but there's not much space on a mobile screen for all of those :)
The app requires authentication and currently users can only be invitated as it seems it's not legal to provide a free implementation of this game because of digital copyrights acquired by Digidiced. For more details on what another implementer went through see [this thread](https://forum.boardgamers.space/topic/53/site-is-now-publicly-available) [and this other thread](https://forum.boardgamers.space/topic/94/big-news-on-bgs-and-digidiced) :)

## Gameplay

Currently you can play by inviting users to your game, no public queues have been implemented.
It is possible to play with 2 to 4 people, the automa is not available.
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

No secret or user setting is needed: the local stack's keys are the same on every machine and are in the files. Sign-in is a link sent by email, which lands in Mailpit (http://127.0.0.1:54324). The `local-dev` skill (`.claude/skills/local-dev/SKILL.md`) has the rest: ports, start-up errors, recordings and the scripted walk.

Tests: `dotnet test ./Backend/Test/Engine.Test/ -c Release` and `dotnet test ./Backend/Test/Server.Test/ -c Release`. `node scripts/api-smoke.mjs`, `node scripts/realtime-smoke.mjs` and `node scripts/recording-smoke.mjs` (the server must run from source) need the stack and the server on port 5080. The website has `pnpm check` and `pnpm build` (in `Frontend/Web`), `node scripts/web-smoke.mjs` and `node scripts/web-play.mjs`, and `pnpm walk` (`pnpm walk:full` plays a whole game): those need the stack, the server and the website running.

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

## Hosting

Where the server and the website will be hosted is not decided. The two GitHub workflows in `.github/workflows/` still describe the old Azure deployment: the backend one builds a project that no longer exists, and the website one still builds the deleted `Frontend/ProjectSvelte` and deploys it to Azure Static Web Apps on a push to main. Neither knows `Frontend/Web`.

## Free Software and assets used in this project

The dependencies used in this project are obviously listed in the various .csproj and package.json files, but I'd like to explicitly list other valuable assets that I've used to build this app and thank their creators:

-   In the website, I'm using wherever possible the real assets of the game.
    For most of the game components, I've used the assets found in [this amazing project](https://github.com/stones314/GaiaMapGenerator/) by BGG user [Steinar Nerhus](https://boardgamegeek.com/user/Stones)
-   The faction boards were not among the assets provided, so I used the amazing work by [Aaron Cotton (Olagarro)](https://boardgamegeek.com/thread/2197795/gaia-project-graphic-overhaul-work-progress)
-   For the Scoring Board and Research Board, I've scanned the components of my copy of the game and, since I have 0 skills in image editors, had them refined by the very kind BGG user [bokuteki](https://boardgamegeek.com/user/bokuteki)

That should be all, enjoy!
