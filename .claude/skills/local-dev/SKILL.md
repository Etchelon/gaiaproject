---
name: local-dev
description: Use when starting, running, restarting or stopping the Gaia Project apps on this machine (the .NET API, the website), when /run or a check of a change needs the real app rather than a build, when someone asks to bring up the local environment, when the API fails at startup, or when the local Supabase stack has to be started, stopped or reset.
---

# Local dev

Three things run, started separately: the local Supabase (login and
database, in Docker), the API and the website (`Frontend/Web`, SvelteKit: it needs a Node host, it is not static files). All plain HTTP. No script
starts all three.

## What answers where

| Service | URL | Started by |
|---|---|---|
| Supabase API | http://127.0.0.1:55321 | `pnpm supabase:start`, from the repository root (Docker must run) |
| Supabase Studio | http://127.0.0.1:55323 | the same |
| Mailpit (sign-in mails) | http://127.0.0.1:55324 | the same |
| API | http://localhost:5080 | `dotnet run --project Backend/Server --launch-profile Server`, from the repository root |
| Website | http://localhost:3000 | `pnpm dev`, in `Frontend/Web` (or the production build, see Start) |

Postgres listens on 127.0.0.1:55322. The ports are fixed: the API's CORS
list (`App:AllowedOrigins` in `Backend/Server/appsettings.Development.json`) names `http://localhost:3000`, and the
website's `.env.local` names `http://localhost:5080`. The API is not on 5000
because macOS AirPlay Receiver listens there. The stack's ports are 553xx, not
Supabase's default 543xx, so it runs beside another project's local Supabase
on the defaults; to change them, search the repository for the old number (outside `docs/`)
and change every hit in one commit. Only one checkout can run the
stack at a time. `pnpm supabase:status` prints the stack's addresses and
keys; `pnpm supabase:stop` stops it. A change of `supabase/config.jsonc` (the redirect list, a template
entry) reaches the stack only through one `pnpm supabase:stop` and `pnpm supabase:start` (the data is kept).

## What the apps read

| Setting | Where | Committed |
|---|---|---|
| `Database:ProjectUrl`, `Database:SecretKey` | `Backend/Server/appsettings.Development.json` | yes: the local stack's keys are the same on every machine |
| `Authentication:ValidIssuer` (`<project url>/auth/v1`), `Authentication:ValidAudience` | `Backend/Server/appsettings.Development.json` | yes |
| `App:AllowedOrigins`: the website addresses allowed to call the API, one comma-separated string | `Backend/Server/appsettings.Development.json` | yes |
| `API_BASE_URL` (the C# server, known to the website's server alone), `PUBLIC_SUPABASE_URL`, `PUBLIC_SUPABASE_PUBLISHABLE_KEY` (the local publishable key), `ORIGIN` (the public address, for the CSRF check when the build runs with `node --env-file=.env.local build`) | `Frontend/Web/.env.local`; declared and validated in `Frontend/Web/src/env.ts`, which refuses to start when one is missing | yes (public values only) |

No user secret is needed. A hosted project's key never goes into a file,
and an agent never invents a value to get past a missing one. Agents may
run local Supabase commands, `pnpm exec supabase db reset` (`pnpm supabase:reset`)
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
   - `node_modules` exists at the repository root and in `Frontend/Web`; otherwise
     `pnpm install --frozen-lockfile` at the root (strictly from the lockfile, no question needed;
     pnpm refuses versions younger than 14 days, never loosen that).
2. **When a check fails for any other reason,** report it as it is.
   Installing the .NET SDK or starting Docker waits for the human.
3. **Start Supabase:** `pnpm supabase:start`, from the repository root. It
   returns when the stack is up (the first run pulls images);
   `pnpm supabase:status` confirms it. A stack already running is fine.
4. **Start the API** as one background task (in Claude Code: Bash with
   `run_in_background`): `dotnet run --project Backend/Server --launch-profile Server`.
   It is ready when
   `curl -s -o /dev/null "http://localhost:5080/api/GaiaProject/AllGames?kind=active"`
   exits 0 (or `curl -s http://localhost:5080/healthz` prints `ok`). Wait
   with an until-loop run as a second background task that also exits when
   the API's task ends or after three minutes (the first start compiles
   everything), not with a foreground `sleep`.
5. **Start the website** as another background task:
   `cd Frontend/Web && pnpm dev`, or, for the production build the proofs below use,
   `cd Frontend/Web && pnpm build && PORT=3000 node --env-file=.env.local build`. It is ready when
   `curl -s http://localhost:3000/healthz` prints `ok`; it takes a
   second or two.
6. **Report** the URLs. Sign-in is a link sent by email: it lands in Mailpit
   (http://127.0.0.1:55324), where an agent or the human opens it. Two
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
http://127.0.0.1:55321/auth/v1/.well-known/jwks.json: <reason>; no sign-in
token can be checked until they load ...`: it is not a start-up failure, only
that signed-in requests are refused until the keys load, which they do on the
first such request after the stack is up. With the stack up the line is
`<n> sign-in key(s) loaded from ...` instead.

## Recordings and the walk

- Every game played against the local API is recorded, one line per request,
  to `.recordings/<game id>.jsonl` (git-ignored). The setting is
  `Recording:Directory` in `appsettings.Development.json`; outside
  Development nothing is recorded.
- `pnpm recording:add <game id> <name>`, from the repository root,
  turns a local recording into the replay test
  `Backend/Test/Server.Test/Recordings/<name>.jsonl.gz`. It refuses a
  name that exists.
- Local games saved before a change of the stored game format cannot be
  read: the game lists fail as a whole. Run `pnpm supabase:reset` and
  delete `.recordings/*.jsonl`.
- Do not edit a profile while its game is being recorded: profiles are
  recorded once, when the game is created.
- The website's proofs, from the repository root, each needs the local Supabase, the API on
  http://localhost:5080 and the website on http://localhost:3000 running (the walk checks `/healthz` first;
  `WALK_APP_URL` and `WEB_URL` name another address). `node scripts/web-smoke.mjs` (26 checks: sign-in
  by the mailed link, the server-rendered pages, the live game page) and `node scripts/web-play.mjs` (two
  browsers play the game page) are the quick ones.
- `pnpm walk` plays the opening of a
  two-player game in two headless browsers, with the 7 live-update checks. It prints `walk: game <id>` as soon as the
  game is created (so that a walk stopped later still names it), then `walk: 12 steps` and `walk: game <id>` again at
  the end, and writes screenshots to `.walk/` (git-ignored).
- `WALK_SEATS=<2|3|4>` (default 2; another value exits 2, and since `common.mjs` checks it on import, `solo.mjs` exits 2
  on a bad value too): the walk's game has that many seats, one headless browser
  each (`p1` to `p4`, signed in as `walk<n>-<ts>@example.com` and named `alice`, `bob`, `carol`, `dave` and the same
  `<ts>`); the form adds each other player in turn, `WALK_SETUP` sends all of them, and the game read back must have
  that many players (an ERROR otherwise). Each round call watches every seat: after a move, every other seat's page must
  show it without a reload (no navigation, and within 20 s its status changed or it fetched the game again), else an
  ERROR line naming the seat and the step. With 3 or 4 seats the walk prints `walk: live checks and the refused move run
  with 2 seats only` and skips the `LIVE=1` round, `12-live.mjs` and `13-refused.mjs` (`06-round.mjs` with `LIVE=1` and
  more than 2 seats exits 2). `scripts/fixtures/setups/lost-fleet-3p.json` (Xenos, Lantids, Bescods; the extension's
  Shuttles side, `"extensionSide":1`) and `lost-fleet-4p.json` (Xenos, Terrans, Bescods, Hadsch Hallas; `"extensionSide":0`)
  dictate the rule tests' 3- and 4-player boards (`Boards.LostFleet(3)`, `(4)`) with all four ships' pieces, e.g.
  `WALK_SEATS=3 WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-3p.json node scripts/walk/walk.mjs`.
  The page offers a rollback in the rounds only, so a walk whose turns end still in the setup phase (3 or 4 seats with
  few `STEPS`) prints `walk: rollback skipped, the game is still in its setup phase (the page offers it in the rounds
  only)` instead of running `09-rollback.mjs`.
- The openings of 3 and 4 seats (slice 9a, games AM to AR; `WALK_API_URL`/`WALK_APP_URL` as needed, each run as
  `timeout 15m node scripts/walk/walk.mjs`, one at a time):
  - `WALK_SEATS=4 WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-4p.json STEPS=16`: the dictated
    4-player board (`map: 224 hexes, 28 tiles checked`, side 0), exit 0; the recording `opening-4p-lost-fleet` came from it.
  - `WALK_SEATS=3 WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-3p.json STEPS=14`: the dictated
    3-player board (`map: 203 hexes, 25 tiles checked`), the extension's Shuttles side (1) and the Lantids' 3-player tile
    on the page, exit 0; the recording `opening-3p-lost-fleet` came from it. Both recordings hold the walk's rollback.
  - `WALK_SEATS=4 WALK_EXPANSION=lost-fleet STEPS=4`: 4 seats by the form, a random board and side (not recorded).
  - `WALK_SEATS=3 STEPS=4` and `WALK_SEATS=4 STEPS=4`: base games of 3 and 4 seats by the form, on the base shapes 3 and 4
    (`map: 152 hexes` and `map: 190 hexes`; not recorded). These three end in the setup phase and skip the rollback.
  - `WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-2p.json STEPS=12`: the two-seat walk, whose
    12 steps and replay-reload round pass and whose live check 2 fails as on main (exit 1; not recorded).
- Right after its other page checks the walk checks the board on the tab "Map" (`checkMapOnPage` in
  `scripts/walk/common.mjs`), base or Lost Fleet, scoped to the main map (the `.map` inside `.main-view`, never a
  minimap): one `[data-hex-id]` for each hex of the API's `boardState.map`, each id once; every hex inside the map's box
  (1 pixel of tolerance); no two hex centres closer than half the smallest hex width (tiles laid over each other or
  stacked at 0,0 fail); every `img` inside a `.sector` loaded, none with `undefined` in its address; in a Lost Fleet game
  `Sectors/DeepSpace/` 8 times (6 on the 1- and 2-player boards) and `Sectors/Interspace/` once per interspace sector.
  It waits up to 10 s; a miss is an ERROR line naming the first bad hex, else it logs `map: <n> hexes, <s> tiles
  checked`, and it takes `.walk/p1-11-map.png`.
- `WALK_API_URL` (default http://localhost:5080): the API the walk calls.
- `WALK_EXPANSION=lost-fleet`: the walk creates a Lost Fleet game, and checks its mark on the game page and on its card.
  When the game is created it also checks the research board: the game read back has no Q.I.C. action in a Lost Fleet
  game and three in a base game, and the page has a `[data-colonization-overlay]` (on the map's minimap of the board)
  exactly in a Lost Fleet game. Both walks (`pnpm walk` and `pnpm walk:solo`) check the ships' pieces of the game
  read back: in a Lost Fleet game every ship holds a `federationToken` (43 to 50), all different, and every ship but
  the Twilight (ship 0) a `techTiles` stack with `total` 4 and a `type` of 9 to 11, all different (the named ones
  with a setup that names `ships`); a base game has no `ships` key. A miss stops the walk. Both walks also check the
  scoring board extension and the adjusted Economy tile of the game read back: in a Lost Fleet game `boardState.extension`
  has an `advancedTile` that none of `boardState.researchBoard.tracks[].advancedTileType` holds and a `side` that is the
  one a setup names (`extensionSide`), else 0 (the 25 VP side) with 2 seats or solo and 0 or 1 (the Shuttles side, drawn)
  with 3 or 4; and `boardState.researchBoard.economyTile` is 0 or 1 (the named ones with a setup that names `economyTile` or
  `extraAdvancedTile`); a base game has neither key. A miss stops the walk. Then on the page (`pnpm walk` after its page
  checks, `pnpm walk:solo` once when the rounds begin): in a Lost Fleet game the tab "Research Board" holds exactly one
  `[data-economy-tile="<the API's side>"]` and the tab "Scoring Board" exactly one `[data-scoring-extension]`, it with
  `data-side="<the API's side>"`, with one `[data-extension-tile="<the API's tile>"]` inside; in a base game none of the three exists. A miss is an ERROR line.
  Then back to "Map". Both walks also check the Twilight's artifacts of the game read back (`checkArtifacts` in
  `scripts/walk/common.mjs`): in a Lost Fleet game of 2 to 4 players the Twilight (ship 0) holds `artifacts` with one entry
  per player, none null, different, each an `ArtifactType` of 0 to 12 (the named ones, in order, with a setup that names `artifacts`); in
  a solo Lost Fleet game (no Twilight, LF p.11) no ship has the key; no other ship and no player has it; a base game has
  no `ships`. A miss stops the walk. `pnpm walk` then checks them on the page, in a Lost Fleet game only, after its
  other page checks (`checkArtifactsOnPage`): the tab "Ships" holds one drawn `[data-artifact="<n>"]` for each artifact
  the API lists and no other, else an ERROR line; then back to "Map".
  Both walks also check the tiles of the game read back (`checkTiles` in `scripts/walk/common.mjs`): a base game holds no
  round booster above 9, no round scoring tile above 9, no final scoring tile above 5 and no advanced tech tile above 14;
  with a setup that names `roundBoosters`, `roundScoringTiles`, `finalScoringTiles` or `advancedTiles`, the game holds that
  list in that order. A miss stops the walk. Then the tiles' pictures (`checkTilePicturesOnPage`; `pnpm walk` after its
  other page checks, `pnpm walk:solo` once when the rounds begin), on the tabs "Map", "Research Board" and "Scoring Board"
  (only what is drawn counts): every `img` whose address holds `/Boards/` has loaded and no address holds `undefined`; in a
  Lost Fleet game no address ends with `TECtyp.webp`, `ADVtyp.webp` or `FINtyp.webp`, and the page shows `TECtypLF.webp`,
  `ADVtypLF.webp` or `FINtypLF.webp` when the game holds the standard tile 2, the advanced tile 11 or the final tile 2 (the
  revised components, LF p.3); in a base game no address holds `typLF`. A miss is an ERROR line; else the walk logs
  `tile pictures: <n> checked`. Then back to "Map".
- `WALK_SETUP=<path of a JSON file holding a setup>`: the walk creates the game by the API with that setup (factions
  and tiles as named; the API takes it in Development only) instead of by the form, e.g.
  `scripts/fixtures/setups/base-2p.json` (Xenos for the creator, Terrans for the other player). In a solo Lost Fleet
  game the setup key `automaShip` is the `Spaceship` number (1 Rebellion, 2 T F Mars, 3 Eclipse) of the ship the
  Automa starts on, its tile action side up; without it the ship is drawn at random.
  `scripts/fixtures/setups/lost-fleet-solo-planets.json` names 3. In a Lost Fleet game the setup key `ships` dictates
  the pieces on the ships: one entry per ship of the game, all ships or none, each with `ship` (0 Twilight,
  1 Rebellion, 2 T F Mars, 3 Eclipse), `techTile` (9, 10 or 11; absent for the Twilight) and `federationToken`
  (43 to 50); without it they are drawn at random. Both Lost Fleet fixtures name them. In a Lost Fleet game only, the
  setup key `economyTile` is the side of the adjusted Economy tile (0 the power side, 1 the VP side) and
  `extraAdvancedTile` the advanced tile on the scoring board extension (an `AdvancedTechnologyTileType` number, none of
  `advancedTiles` when that is named too); without them they are drawn at random. `lost-fleet-2p.json` names the power
  side, `lost-fleet-solo-planets.json` the VP side, both the tile 3; `scripts/fixtures/setups/lost-fleet-solo-power.json`
  is `lost-fleet-solo-planets.json` with the power side, nothing else changed. In a Lost Fleet game with the Twilight
  only (not the solo game), the setup key `artifacts` lists the artifacts laid on the Twilight's places, in order: as
  many `ArtifactType` numbers (0 to 12) as players, all different; without it they are drawn at random.
  `lost-fleet-2p.json` names `[1,4]` (3 credits and 3 ore; the asteroid mine).
  Two fixtures put all sixteen new tiles of the Lost Fleet and the three revised pictures on a page:
  `scripts/fixtures/setups/lost-fleet-2p-tiles.json` is `lost-fleet-2p.json` with `"roundScoringTiles":[12,11,10,3,4,5]`,
  `"finalScoringTiles":[7,8]`, `"roundBoosters":[10,11,12,13,0]` and `"advancedTiles":[15,16,17,18,19,20]` (the three new
  round tiles, the deep space and distance final tiles, the four new boosters, the six new advanced tiles);
  `scripts/fixtures/setups/lost-fleet-solo-tiles.json` is `lost-fleet-solo-planets.json` with
  `"roundScoringTiles":[10,11,12,0,1,2]`, `"finalScoringTiles":[6,2]` (the asteroid tile, legal on its map of 8 asteroids,
  and the revised planet-type tile), `"roundBoosters":[0,1,2,3,13]`, `"standardTiles":[2,0,1,3,4,5,6,7,8]` (the revised
  planet-type standard tile), `"advancedTiles":[15,16,17,18,19,20]` and `"extraAdvancedTile":11` (the revised planet-type
  advanced tile on the extension).
- Three more variables aim the walk (any `WALK_SEATS`; `pnpm walk`, `pnpm walk:full`; `scripts/walk/06-round.mjs` reads the
  first and the last): `WALK_START_HEXES=<id,id,...>`: in the setup, the first hex of the list among the clickable ones
  (their `data-hex-id`) is clicked (each player is offered only hexes of its own planet type, so one list serves both
  players); `WALK_PREFER=artifacts` (the only value the walk (any `WALK_SEATS`) knows; another one exits 2): every round call
  prefers `end turn,examine,explore,colonize,research,charge` in place of `end turn,colonize,research,charge`, an
  "Explore" aims at the Twilight (the hex whose `spaceship` is 0) when it is offered, a whole game examines and
  explores before its other moves, and "Examine an artifact" takes the first artifact offered on the Ships view; each
  round call then logs `artifacts: p1 <n>, p2 <m>` (the length of each player's `state.artifacts`, read from the API;
  `, p3 <k>` and `, p4 <l>` with more seats), and the walk prints `walk: artifacts: p1 <n>, p2 <m>` after the first one.
  `WALK_EXPECT_ARTIFACT=1` with `WALK_PREFER=artifacts` makes a round call fail with an ERROR line when all are 0 (without `WALK_PREFER=artifacts` the walk exits 2). An artifact taken in round 1:
  `WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-2p.json WALK_START_HEXES=1-7,3-16,1-8,2-10,3-18
  WALK_PREFER=artifacts WALK_EXPECT_ARTIFACT=1 STEPS=20 node scripts/walk/walk.mjs` (the Xenos first, the Terrans
  second, on the starting hexes of the rule tests' board, from which the Terrans reach the Twilight on `I1-0` with
  their starting Q.I.C.); the recording `2p-artifact-lost-fleet` came from it. The same with `WALK_FULL=1` in place of
  `WALK_EXPECT_ARTIFACT=1 STEPS=20` plays a whole game with the artifacts (not recorded).
- `EXPANSION=lost-fleet`: `node scripts/web-play.mjs` makes its first game a Lost Fleet one.
- Beside another checkout's apps on 5080 and 3000 (the same local Supabase), run this checkout's on 5090 and 3010, each
  as a background task, and put `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010` (walk) or
  `API_BASE_URL=http://localhost:5090 WEB_URL=http://localhost:3010` (web-play) in front of the robot:

  ```bash
  dotnet run --project Backend/Server --launch-profile Server -- --urls http://localhost:5090
  cd Frontend/Web && pnpm build && PORT=3010 ORIGIN=http://localhost:3010 API_BASE_URL=http://localhost:5090 node --env-file=.env.local build
  ```

  The robot signs in on the website it drives, whatever address the mailed link names.
- Three scripts beside the walk need more than the stack, all run from the
  repository root: `node scripts/api-smoke.mjs` (18 cases) and
  `node scripts/realtime-smoke.mjs` (9 cases: the private channel, presence
  and the `changed` the database announces, run with the website's own `@supabase/supabase-js`) need the local Supabase and the
  API on http://localhost:5080; `node scripts/recording-smoke.mjs` (6 cases)
  needs the same with the API run from source (`dotnet run`), since it reads
  the development recorder's files in `.recordings/`.
- `pnpm walk:full` plays the same game on to its end instead (a few moves
  per player a round, then a pass; about 15 minutes), with one rollback
  mid-game, and prints `walk: ENDED after round 6: <scores>`; its turns are
  logged live to `.walk/full.log`. The recording `full-2p-basic` came from it.
- `pnpm walk:solo` (`scripts/walk/solo.mjs`) plays a solo game in one headless browser: one player signs in,
  creates a game against the Automa on the form (Automa faction Random, factions Random, the level of
  `WALK_AUTOMA_DIFFICULTY`, below), plays the setup and 8
  turns of the rounds (`STEPS`; one more when the last is a race action or a mine tile of the Tinkeroids, so that the move it owes is played and checked),
  the server playing the Automa's turns, and prints `walk:solo: 8 steps` and
  `walk:solo: game <id>` (also in `.walk/game-id.txt`). It takes the walk's variables (`WALK_API_URL`,
  `WALK_APP_URL`, `WALK_EXPANSION=lost-fleet`, `WALK_TIMEOUT_MIN`); its turns are logged live to `.walk/solo.log`.
  More variables aim it: `WALK_SETUP=<file>` creates the game by the API with that setup (one faction, the player's) instead
  of by the form; `WALK_AUTOMA_FACTION=<Race number>` is the Automa's faction in that game (random without it; it may not
  have the player's colour); `WALK_PICK=<raceId>` (with `WALK_SETUP`) has the player pick its faction in the dialog
  instead (see the new factions below); `WALK_START_HEXES=<id,id,...>` names the hexes the player's starting structures go on, in
  order, when they are offered; `WALK_PREFER` takes a comma-separated list: `new-planets` picks, among the hexes
  offered for a mine, an asteroid hex first, then a protoplanet hex, and at the end prints `walk:solo: new planets: <a>
  asteroid mines, <p> protoplanet mines` (the player's mines on those hexes, read from the API); `ships` chooses
  "Explore" whenever it is offered, before the other actions, clicks a ship's hex, and at the end prints `walk:solo:
  ships: <n> explored` (the player's shuttles on ships, read from `boardState.ships` through the API);
  `ship-actions` chooses "Spaceship action" whenever it is offered, before exploring and the other actions, clicks an
  offered space on the Ships view (the first of `WALK_SHIP_SPACES=<ship>-<space>,...` that is offered, else the first
  offered; the ship is its `Spaceship` number, e.g. `2-3` for the T F Mars' credit action), confirms, makes the move the
  space owes (the next move made on the page, from the actions sheet's "should ..." or at once), and at the end prints
  `walk:solo: ship actions: <n> used, <m> with a follow-up move` (the spaces it clicked itself and saw in that ship's
  `usedActions` right after its own move, and the owed moves it made; the spaces the Automa covers are in the same
  `usedActions` and are not counted). `WALK_EXPECT_ASTEROID=1` makes the walk exit 1 when the player has no mine on
  asteroids, `WALK_EXPECT_SHUTTLE=1` when the ships' `<n>` is 0, `WALK_EXPECT_SHIP_ACTION=1` when the ship actions' `<n>`
  is 0, `WALK_EXPECT_SHIP_FOLLOW_UP=1` when `<m>` is 0 and `WALK_EXPECT_AUTOMA_EXPLORED=<k>` when the Automa
  explored fewer than `<k>` ships. `ship-pieces`: while the player has a shuttle on a ship whose tile it does not own
  and "Upgrade" is offered (after "Explore" with `ships`), it chooses the upgrade, aims at its own trading station,
  else the first building offered, and among the buildings then offered presses "Research Lab", else "Trading Station"
  (this choice between commands is made in a short walk too); asked for a tech tile or a federation token with a
  ship's on offer (the status ends "(the Ships view has more)"), it opens the tab "Ships", clicks the clickable layer
  in `[data-ship-tech-tile="<n>"]` (`<n>` is `WALK_SHIP_TILE=<9|10|11>` when that tile is clickable, else the
  first clickable) or in `[data-ship-federation-token]`, confirms, and makes the moves the page then asks for with
  its usual choices; with `WALK_SHIP_TILE` its "Explore" aims at the ship holding that tile first. Whenever "Give up
  the mine" is offered, the walk builds the given mine ("should colonize a planet") when it is offered, else gives
  it up. At the end it prints `walk:solo: ship pieces: <t> tech tiles, <k> federation tokens, <m> given mines built`
  (the player's tiles 9 to 11 and tokens 43 to 50 from the API, and the mines a move added while "Give up the mine"
  was offered). `WALK_EXPECT_SHIP_TILE=1` makes the walk exit 1 when `<t>` is 0, `WALK_EXPECT_GIVEN_MINE=1` when
  `<m>` is 0. `extension`: asked for a tech tile (the status bar holds "Select technology tile"), it opens the tab
  "Scoring Board"; when the layer inside `[data-extension-tile]` is clickable it clicks it, clicks the first clickable
  standard tile of its own that the page then asks for, confirms and makes the research step with its usual choice; when
  it is not clickable it chooses as without this value (a ship's tile first with `ship-pieces`).
  `booster-action`: "Use Round Booster" is chosen whenever it is offered, before the other preferences, and confirmed;
  the move it owes follows at once (among the hexes offered, the first whose `requiredQics` is 0 in the game read from the
  API, else the first offered; then Confirm). With `GaiaProjectActionGainPower` (13) the walk then reads the game: the hex
  must be a Gaia planet holding the player's Gaiaformer and the player's power tokens in the Gaia area what they were
  before (an ERROR line otherwise). At the end it prints `walk:solo: booster actions: <n>` (the times the player's booster
  was seen used right after its own move); `WALK_EXPECT_BOOSTER_ACTION=1` makes the walk exit 1 when `<n>` is 0.
  `WALK_BOOSTER=<n>` (a `RoundBoosterType` number, 0 to 13): the player takes that booster whenever it is among those
  offered (known by its picture), in the setup and when passing, else the first offered as without it; when the rounds
  begin the walk prints `walk:solo: booster <n>`, the booster the player holds.
  `WALK_STARTING_VPS=<n>` is the `startingVPs` of a game created with `WALK_SETUP` (10 without it; set without
  `WALK_SETUP` the walk exits 2). At the end of a Lost Fleet game it prints `walk:solo: boards: economy tile <power|vp>,
  Economy level <n>, income <v> VP, extension tile <there|taken>` (from the API: `researchBoard.economyTile`, the player's
  `researchAdvancements.economy` and `income.points`, 0 without the key, and whether `boardState.extension` still has its
  `advancedTile`). In a Lost Fleet game the walk checks the research board twice on its tab
  "Research Board", then goes back to "Map"; a miss is an ERROR line, so the walk fails. When the rounds begin: three
  `[data-automa-ship-tile]`, as many with `data-side="actions"` as the API's `automaShipTiles` have `actionSide`, and
  one visible `[data-colonization-overlay]`. At the end of the walk (an ended game too), where a tile the Automa turned
  and its power tokens can be seen: tile by tile, the side and the number of `[data-automa-ship-mark]` are the API's
  `actionSide` and `marked` at that moment (the page gets a few seconds to catch up). It prints
  `walk:solo: automa tiles: <a> action side up, <m> spaces marked` (the API's numbers) and
  `walk:solo: automa: <n> ships explored` (the ships with an Automa shuttle in `boardState.ships`; 1 is the one of
  the setup). When the rounds begin it also opens the tab "Ships": as many `[data-ship-tech-tile]` and
  `[data-ship-federation-token]` as the API lists stacks (with tiles left) and tokens, else an ERROR line; then back to
  "Map". A hex's clickable shape carries its id (`data-hex-id`). A mine on asteroids in round 1:
  `WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-planets.json WALK_AUTOMA_FACTION=11
  WALK_START_HEXES=1-7,3-16 WALK_PREFER=new-planets WALK_EXPECT_ASTEROID=1 STEPS=12 pnpm walk:solo` (the Terrans against
  the Geodens, on the map of `Boards.LostFleet(1)`); the recording `solo-asteroid-lost-fleet` came from it.
  `WALK_FULL=1 pnpm walk:solo` plays on until the game is over (a few minutes) and prints
  `walk:solo: ENDED after round 6: <scores>`. The recording `opening-solo-lost-fleet` came from
  `WALK_EXPANSION=lost-fleet pnpm walk:solo` before the ships existed, `opening-2p-lost-fleet` from
  `WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-2p.json pnpm walk` (the walk by the form
  could not find the other player: the player search reads at most 1000 profiles, and the local database held more). A shuttle on a ship in round 1: the same command as the asteroid one with
  `WALK_PREFER=ships WALK_EXPECT_SHUTTLE=1 STEPS=8` in place of its last three variables; the recording `solo-explore-lost-fleet` came from it.
  Ship actions with their owed moves: the asteroid command with `WALK_PREFER=ships,ship-actions WALK_SHIP_SPACES=2-3,1-2,3-3
  WALK_EXPECT_SHUTTLE=1 WALK_EXPECT_SHIP_ACTION=1 WALK_EXPECT_SHIP_FOLLOW_UP=1 STEPS=14`; the recording
  `solo-ship-action-lost-fleet` came from it. The Automa's tiles turned and marked: the asteroid command with
  `WALK_AUTOMA_FACTION=14` (the Itars) in place of 11 and `WALK_EXPECT_AUTOMA_EXPLORED=2 STEPS=18` in place of its last three
  variables (with more steps the game may end before them, which fails the walk); the recording
  `solo-automa-ships-lost-fleet` came from it. A ship's tile with its research step and its given mine: the asteroid
  command with `WALK_PREFER=ships,ship-pieces WALK_SHIP_TILE=10 WALK_EXPECT_SHUTTLE=1 WALK_EXPECT_SHIP_TILE=1
  WALK_EXPECT_GIVEN_MINE=1 STEPS=14` in place of its last three variables; the recording `solo-ship-tile-lost-fleet`
  came from it. A solo game on the Economy tile's power side: `WALK_EXPANSION=lost-fleet
  WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-power.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=1-7,3-16 STEPS=8
  pnpm walk:solo` (its boards line reads "economy tile power"); the recording `solo-economy-power-lost-fleet` came from
  it. The recordings `opening-2p-lost-fleet` (by the command above with `lost-fleet-2p.json`, the power side: its 12
  steps pass; its live check 2 fails, as it does on main), `solo-explore-lost-fleet`, `solo-ship-action-lost-fleet`,
  `solo-automa-ships-lost-fleet` and `solo-ship-tile-lost-fleet` were made again once the scoring board extension and the
  Economy tile existed, so every recorded game with ships holds both; `opening-solo-lost-fleet` and
  `solo-asteroid-lost-fleet` are older and hold neither. The extension's tile in a whole game: the asteroid command with
  `WALK_STARTING_VPS=25 WALK_FULL=1 WALK_PREFER=ships,ship-actions,ship-pieces,extension` in place of its last three
  variables (not recorded); its boards line tells whether the tile was taken. `opening-2p-lost-fleet` was made again,
  by the same command, once the artifacts existed (its 12 steps pass, its live check 2 fails as on main), so both
  recorded 2-player games hold the Twilight's artifacts (`[1,4]`); the solo recordings hold none (the solo game has no
  Twilight). The artifacts taken in a recorded game: `2p-artifact-lost-fleet` (the command of the two-player walk's
  variables above, with `WALK_API_URL`/`WALK_APP_URL` as needed: its 20 steps pass, each player takes an artifact,
  `walk: artifacts: p1 1, p2 1`; its live check 2 fails as on main).
  The new tiles in recorded games (`WALK_API_URL`/`WALK_APP_URL` as needed): `opening-2p-tiles-lost-fleet` came from
  `WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-2p-tiles.json node scripts/walk/walk.mjs`
  (its 12 steps pass and its picture check, `tile pictures: 41 checked`; its live check 2 fails as on main), and
  `solo-tiles-lost-fleet` from `WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-tiles.json
  WALK_AUTOMA_FACTION=11 WALK_START_HEXES=1-7,3-16 WALK_BOOSTER=13 WALK_PREFER=booster-action WALK_EXPECT_BOOSTER_ACTION=1
  STEPS=8 node scripts/walk/solo.mjs` (the Terrans take `GaiaProjectActionGainPower` and use it on their first turn on the
  Transdim planet 1-10, the one they reach without a Q.I.C.; it prints `walk:solo: booster 13` and `walk:solo: booster
  actions: 1`). The Automa takes its booster first, by the place its setup card names: about one game in five it takes
  13, the walk prints another booster and fails for `WALK_EXPECT_BOOSTER_ACTION=1`; run it again (a new game draws the
  card anew). The same solo command with `WALK_FULL=1 WALK_PREFER=booster-action,ships,ship-actions` in place of
  `WALK_PREFER=booster-action WALK_EXPECT_BOOSTER_ACTION=1 STEPS=8` plays a whole game with the new tiles (not recorded);
  its final scoring ranks the asteroid tile and the revised planet-type tile.
- The base factions' changes of the Lost Fleet (LF p.8, p.11). Both walks check the game read back right after creating it,
  before any income is paid (`checkFactions` in `scripts/walk/common.mjs`, every player with a state, the Automa's included):
  in a Lost Fleet game the Ivits (7) have `resources.power.bowl1` 2 and `bowl2` 2, the Bescods (9) `resources.knowledge` 3,
  the Lantids (2) `income.powerTokens` 1 and `lantidsInstituteTile` of the game's seats (the API's players, the Automa
  counted, as the engine counts them): 0 (the solo/2-player side) with 2 seats or solo, 1 (the 3-player side) with 3, and
  no such key with 4, the Gleens (5) a `raceActionSpace` with `kind` "race" and `type` 5; in a base game the Ivits
  2 and 4, the Bescods 1, the Lantids 0 and no such key, the Gleens `raceActionSpace` null, and no player has the key
  `lantidsInstituteTile`. A miss stops the walk; else it logs `factions: <n> checked` (the players with a state). Then
  `pnpm walk`, after its other page checks (`checkFactionsOnPage`; `pnpm walk:solo` once when the rounds begin): with the
  Gleens or the Space Giants in a Lost Fleet game the tab "Ships" holds exactly one `[data-exploration-action="5"]` or
  `[data-exploration-action="18"]` for each of them; with the Lantids their player area, opened by a click on their box,
  holds, by the same seat rule, exactly one `[data-lantids-institute="0"]` with 2 seats or solo, exactly one
  `[data-lantids-institute="1"]` with 3, and none with 4 (none in a base game); a base game has neither anywhere. A miss is an
  ERROR line; then the area is closed and the tab is "Map" again.
  The solo walk knows two more values of `WALK_PREFER`: `race-action` chooses the special action of the Gleens (the actions
  sheet's entry ending with `+2 Range`) or of the Space Giants (ending with `Mine with 2 free steps`) whenever it is
  offered, before the other preferences, confirms it and makes the move it owes at once. For the Gleens: with `ships` the
  owed exploration, on a ship the plain "Explore" did not offer before the action, else the first ship offered; without it
  the first owed move on the first hex offered; it logs `race action: explored <hex> (<beyond|within> the usual range)`,
  then checks in the game read back that the player's `rangeBoost` is gone and `raceActionSpace.isAvailable` is false, and
  that the tab "Ships" shows an action token in `[data-exploration-action]` (an ERROR line otherwise). For the Space Giants:
  the owed mine on the first hex offered; it logs `race action: the Space Giants' mine on <hex> (planet <type>, ore
  <before> -> <after>)` (the ore when the action was chosen and after the mine), then checks in the game read back that
  the player's mine stands on that hex, `tempTerraformingSteps` is absent or 0, `raceActionSpace.isAvailable` is false and
  the planet is neither asteroids nor a Gaia planet, that on a standard planet the ore fell by exactly 1 (the mine's own
  ore: both steps are free; not compared when the player chose "Conversions" in between), and that the tab "Ships" shows
  an action token in `[data-exploration-action="18"]` (an ERROR line otherwise). A walk that stops after the action and
  before the move it owes ends with an ERROR line. At the end it prints `walk:solo: race actions: <n>`;
  `WALK_EXPECT_RACE_ACTION=1` makes the walk exit 1 when `<n>` is 0. `xenos-power`: once a round, on the player's first
  turn with ore and no owed move, it chooses "Conversions", clicks `[data-conversion="xenos-power"]` once and confirms, then checks in the game read back that the
  ore fell by 1 and `resources.power.bowl3` rose by 1 (an ERROR line otherwise); the exchange is a free action, not one of
  the `STEPS`, and the turn is played after it as usual. At the end it prints `walk:solo: xenos exchanges: <n>`;
  `WALK_EXPECT_XENOS_EXCHANGE=1` makes the walk exit 1 when `<n>` is 0.
  Six fixtures name these factions, each its base fixture with only `factions` changed:
  `scripts/fixtures/setups/lost-fleet-2p-factions.json` and `base-2p-factions.json` (from `lost-fleet-2p.json` and
  `base-2p.json`): `[2,5]`, the Lantids and the Gleens; `lost-fleet-2p-ivits-bescods.json` and `base-2p-ivits-bescods.json`
  (from the same two): `[7,9]`, the Ivits and the Bescods; `lost-fleet-solo-gleens.json` and `lost-fleet-solo-xenos.json`
  (from `lost-fleet-solo-planets.json`): `[5]` the Gleens and `[6]` the Xenos. The commands (`WALK_API_URL`/`WALK_APP_URL` as
  needed):
  `WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-2p-factions.json node scripts/walk/walk.mjs`
  (game L: its 12 steps pass; its live check 2 fails as on main), the recording `opening-2p-factions-lost-fleet`;
  `WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-gleens.json WALK_AUTOMA_FACTION=11
  WALK_START_HEXES=1-8,2-10 WALK_PREFER=race-action,ships WALK_EXPECT_RACE_ACTION=1 WALK_EXPECT_SHUTTLE=1 STEPS=8
  node scripts/walk/solo.mjs` (game M: the Gleens use their action and explore the Rebellion, 3 spaces from `2-10`, which
  only the action's 2 bring in reach: `beyond the usual range`), the recording `solo-gleens-lost-fleet`;
  `WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-xenos.json WALK_AUTOMA_FACTION=11
  WALK_START_HEXES=1-8,2-10,3-18 WALK_PREFER=xenos-power WALK_EXPECT_XENOS_EXCHANGE=1 STEPS=8 node scripts/walk/solo.mjs`
  (game N: the Xenos' exchange), the recording `solo-xenos-lost-fleet`. `base-2p-factions.json`, `base-2p-ivits-bescods.json`
  and `lost-fleet-2p-ivits-bescods.json` with `node scripts/walk/walk.mjs` (`WALK_EXPANSION=lost-fleet` with the last) run
  the other branches of the check (not recorded); the game M command with `WALK_FULL=1
  WALK_PREFER=race-action,ships,ship-actions` in place of `WALK_PREFER=race-action,ships WALK_EXPECT_RACE_ACTION=1
  WALK_EXPECT_SHUTTLE=1 STEPS=8` plays a whole game with the Gleens (not recorded).
- The four new factions of the Lost Fleet (LF p.7, p.8, p.13: 15 the Darkanians, 16 the Tinkeroids, 17 the Moweyds, 18 the
  Space Giants). The draws, the pickers, the auction and the solo player's random faction offer all four: the Darkanians
  and the Space Giants since part 7b, the Moweyds since part 7c and the Tinkeroids since part 7d. The setup key
  `terraformingRow` dictates the terraforming board's row of colours (LF p.8): the seven standard `PlanetType` numbers
  (0 Terra, 1 Swamp, 2 Desert, 3 Oxide, 4 Titanium, 5 Volcanic, 6 Ice), each once; without it the row is drawn. Four fixtures,
  each its base fixture with only these keys changed or added: `scripts/fixtures/setups/lost-fleet-solo-darkanians.json`
  (`"factions":[15]`), `lost-fleet-solo-moweyds.json` (`"factions":[17]`, `"terraformingRow":[0,1,2,3,4,5,6]`) and
  `lost-fleet-solo-space-giants.json` (`"factions":[18]`), from `lost-fleet-solo-planets.json`; `lost-fleet-2p-new-factions.json`
  (`"factions":[16,17]`, `"terraformingRow":[0,1,2,3,4,5,6]`), from `lost-fleet-2p.json`.
  `checkFactions` (both walks, the game read back right after creating it) also checks each new faction's starting values:
  the Darkanians 15 credits, 7 ore, 3 knowledge (the last three provisional: their board's picture is cut), 2 Q.I.C., power
  4 / 2, level 1 in Navigation and Economy; the Tinkeroids 15, 4, 2, 1 Q.I.C., 4 / 2, Science 1; the Moweyds 15, 6, 5
  (provisional), 2 Q.I.C., 4 / 4, Gaia Project 1; the Space Giants 15, 6, 3, 2 Q.I.C., 4 / 4, Navigation 1; every other area
  at 0. The Space Giants have a `raceActionSpace` with `kind` "race" and `type` 18 (their special action, LF p.11), the other
  new factions none. The Tinkeroids and the Moweyds have `threeStepPlanetTypes`, 3 different standard types holding the home type of every
  base faction in the game (the Automa's included); no other player has the key. The Tinkeroids have `tinkeringTiles`
  `[0,1,2,3,4,5]` and no `currentTinkeringTile` (LF p.2, p.13); no other player has either key. Its line stays
  `factions: <n> checked`.
  `checkStartingStructures` (`scripts/walk/common.mjs`) runs once per walk on the first read of the game in the rounds,
  before any move of round 1 (`pnpm walk`: the first call of `06-round.mjs`; `pnpm walk:solo`: the first turn in the
  rounds): each new faction has exactly one structure on the map, on asteroids (15, 16) or a protoplanet (17, 18), a
  planetary institute for 16 and a mine for the others; the Moweyds have exactly one shuttle, on the T F Mars (ship 2), and no
  other new faction has one; their points are still the starting VP. It prints `starting structures: <n> checked` (the new
  factions in the game; 0 in any other game) and stops the walk on a miss; a two-player walk whose steps end before the
  rounds logs `starting structures: not checked, the rounds did not begin`. `pnpm walk`'s `checkFactionsOnPage` also opens
  each new faction's player area: exactly one drawn `[data-faction-board="<raceId>"]` and, for 16 and 17, exactly three
  drawn `[data-three-step-type]`, the API's types in its order (none for 15 and 18); a miss is an ERROR line.
  The commands (`WALK_API_URL`/`WALK_APP_URL` as needed; the Automa plays the Geodens, neither pink nor turquoise):
  `WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-darkanians.json WALK_AUTOMA_FACTION=11
  WALK_START_HEXES=I2-0 STEPS=8 node scripts/walk/solo.mjs` (game R: the Darkanians' mine on the asteroids `I2-0`, after the
  Automa's two mines), the recording `solo-darkanians-lost-fleet`;
  `WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-moweyds.json WALK_AUTOMA_FACTION=11
  WALK_START_HEXES=I4-0 STEPS=8 node scripts/walk/solo.mjs` (game S: the Moweyds' mine on the protoplanet `I4-0`, their
  shuttle on the T F Mars, three-step types Volcanic, Terra, Swamp), the recording `solo-moweyds-lost-fleet`;
  `WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-2p-new-factions.json WALK_START_HEXES=I2-0,I4-0
  node scripts/walk/walk.mjs` (game T: the Tinkeroids' institute on `I2-0` and the Moweyds' mine on `I4-0`; its 12 steps
  pass, its live check 2 fails as on main), the recording `opening-2p-new-factions-lost-fleet`. Not recorded: the game R
  command with `lost-fleet-solo-space-giants.json`, `WALK_START_HEXES=I4-0` and `STEPS=6` (the Space Giants' start), and
  with `WALK_FULL=1 WALK_PREFER=new-planets,ships` in place of `STEPS=8` (a whole game with the Darkanians).
  `WALK_PICK=<raceId>` (`solo.mjs`, with `WALK_SETUP` only, else exit 2; 15 to 18, else exit 2): the game is created with
  `factionSelectionMode: 1` and the setup without its `factions` key, so the creation check compares no dictated faction.
  In the dialog "Select a race" the walk clicks the avatar whose `aria-label` is the faction's name (`Darkanians`,
  `Tinkeroids`, `Moweyds`, `SpaceGiants`), checks that `[data-race-board]` has loaded `Boards_original/<name>.webp` (an ERROR line otherwise), logs
  `picked: <name>, board Boards_original`; then it checks that the dialog's `[data-terraforming-board]` holds seven
  `[data-terraforming-space]` whose `data-planet-type`, in order, are the API's `boardState.terraformingRow` (a missing row
  is a miss too), logs `terraforming board: 7 spaces checked` (an ERROR line otherwise) and confirms. On the first read of the game after the pick, still in the setup,
  the player's `raceId` must be the one asked for (the walk fails otherwise), and `checkFactions` runs then, once. Without
  `WALK_PICK` the dialog's first avatar is clicked. The commands of part 7b (`WALK_API_URL`/`WALK_APP_URL` as needed; the
  Automa plays the Geodens):
  `WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-space-giants.json WALK_AUTOMA_FACTION=11
  WALK_START_HEXES=I4-0 WALK_PREFER=race-action WALK_EXPECT_RACE_ACTION=1 STEPS=10 node scripts/walk/solo.mjs` (game U:
  the Space Giants dictated, their action and its mine), the recording `solo-space-giants-lost-fleet`; the same with
  `WALK_PICK=18` (game V: the Space Giants picked in the dialog, then their action; not recorded);
  `WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-darkanians.json WALK_PICK=15
  WALK_AUTOMA_FACTION=11 WALK_START_HEXES=I2-0 STEPS=6 node scripts/walk/solo.mjs` (game X: the Darkanians picked in the
  dialog; not recorded); `WALK_EXPANSION=lost-fleet STEPS=4 node scripts/walk/solo.mjs` (game Y: by the form, factions at
  random, which may deal a new faction; not recorded); and the game U command with `WALK_FULL=1
  WALK_PREFER=race-action,new-planets` in place of `WALK_PREFER=race-action WALK_EXPECT_RACE_ACTION=1 STEPS=10` (game W: a
  whole game of the Space Giants using their action; not recorded). A picked game is never recorded: its views hold the
  `SelectRace` offer, which changes as factions become pickable.
  The board view carries the terraforming board's row (`boardState.terraformingRow`, part 7c) in every Lost Fleet game
  that laid one, and the Moweyds' starting shuttle is logged "Starts the game with an Exploration Shuttle on the T F Mars."
  So the four recordings whose games hold a row, `solo-darkanians-lost-fleet` (R), `solo-moweyds-lost-fleet` (S),
  `opening-2p-new-factions-lost-fleet` (T) and `solo-space-giants-lost-fleet` (U), were made again in 7c by the same
  commands; their views hold the row, and S's and T's logs hold the start's line.
  Game T's turn order is drawn at random, and the new faction first in turn order takes the first cubes left on the row
  (LF p.8), so a new recording of T can hold the Tinkeroids' and the Moweyds' three-step types swapped.
  Both walks check the board on the page too (`checkTerraformingBoardOnPage` in `scripts/walk/common.mjs`, run by
  `checkFactionsOnPage`: `pnpm walk` after its other page checks, `pnpm walk:solo` once when the rounds begin): in a Lost
  Fleet game the tab "Ships" holds one drawn `[data-terraforming-board]` whose seven `[data-terraforming-space]` carry the
  API's row in order. Every Lost Fleet game the robot creates has a row, so a Lost Fleet game whose API view has no
  `boardState.terraformingRow`, or whose tab "Ships" has no board, is an ERROR line; a base game has neither the key nor a
  board. It logs `terraforming board on Ships: checked`.
  The Moweyds' power rings (LF p.13, part 7c): the solo walk's `WALK_PREFER=ring` upgrades until the player's planetary
  institute stands (when "Upgrade" is offered and the player can pay it, aimed at its trading station, else its mine; among
  the buildings then offered, "Planetary Institute", else "Trading Station"), then chooses "PI - Power Ring" before every
  other preference, on the first hex offered. After the ring it checks in the game read from the API that the player's
  `planetaryInstituteActionSpace.isAvailable` is false, that the building on the hex has `powerRing: true` and a
  `powerValue` 2 higher than before the click, and that no other building gained `powerRing`; on the page, exactly one
  `[data-power-ring="<hex>"]` on the map and the action token on the Moweyds' `[data-institute-action="17"]` in their player
  area (an ERROR line otherwise). It logs `institute: built in round <r>` once and `power ring: on <hex> (<building type>,
  power value <before> -> <after>), rings <n>` for each ring, keeps `.walk/solo-ring-map.png` (the hex),
  `solo-ring-page.png` and `solo-ring-board.png` (the Moweyds' board), and at the end prints `walk:solo: power rings: <n>,
  institute built in round <r>`. `WALK_EXPECT_RING=1` makes the walk exit 1 when no ring was placed. The commands
  (`WALK_API_URL`/`WALK_APP_URL` as needed; the Automa plays the Geodens):
  `WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-moweyds.json WALK_AUTOMA_FACTION=11
  WALK_START_HEXES=I4-0 WALK_PREFER=ring WALK_EXPECT_RING=1 STEPS=14 node scripts/walk/solo.mjs` (game AA: the Moweyds
  dictated, their institute and a ring), the recording `solo-moweyds-ring-lost-fleet`; the same with `WALK_PICK=17`
  (game AB: the Moweyds picked in the dialog, the terraforming board checked there, then a ring; not recorded); and the
  game AA command with `WALK_FULL=1 WALK_PREFER=ring,new-planets` in place of `WALK_PREFER=ring WALK_EXPECT_RING=1
  STEPS=14` (game AC: a whole solo game of the Moweyds placing rings; not recorded).
  The Tinkeroids' tinkering tiles (LF p.13, part 7d): at the start of each round, after the incomes and the Gaia phase, the
  Tinkeroids choose one tile of the round's group in the dialog "Choose a tinkering tile" (the tiles as pictures, each a
  `button[aria-pressed]` with `data-tinkering-tile`, and a Confirm); in rounds 3 and 6 the last tile of the group is placed
  for them with no dialog. Both walks see the dialog and, by default, take its first tile and confirm. The solo walk checks
  every dialog: no dialog opens in rounds 3 and 6; the tile clicked shows `aria-pressed="true"`; its `[data-tinkering-tile]`
  values in order are the API's `pendingDecision.tiles`; after Confirm the API's
  player has the tile as `currentTinkeringTile` and no more in `tinkeringTiles`, and the Tinkeroids' board shows
  `div.tinkering-tile[data-tinkering-tile="<n>"]`; before the choice of a round after the first the player holds no
  `currentTinkeringTile` (an ERROR line otherwise). It logs `tinkering tile: round <r> chose <name>` (the `TinkeringTileType`
  name), and in rounds 3 and 6 `tinkering tile: round <r> placed <name>` from the API. On the player's first turn of a round
  in its Actions (no `SortIncomes` or `ChooseTinkeringTile` decision pending), a round with no `currentTinkeringTile` while its
  group (tiles 0-2 for rounds 1-3, 3-5 for rounds 4-6) still holds one in `tinkeringTiles` is an ERROR line; at the end of a
  whole game a round whose tile was never seen chosen or placed is an ERROR line too. It keeps `.walk/solo-tinkering-dialog.png`
  (the first dialog, a tile pressed), `solo-tinkering-board.png` (the board after the choice) and `solo-tinkering-board-page.png` (the page, the tiles left under the board).
  `WALK_PREFER=tinkering` (`solo.mjs`): in the dialog `WALK_TINKERING_FIRST=power` (the default) takes `ChargeFourPower` (1) in
  rounds 1-3 and `ThreeKnowledge` (4) in rounds 4-6, `WALK_TINKERING_FIRST=mine` the mine tile of the group (0 or 3), when it
  is offered, else the first tile offered (another value exits 2); in the actions "PI - Tinkering: <tile>" comes before every
  other preference, and a mine tile's owed mine is built on the first hex offered. After the action (and its mine) it checks
  in the game read from the API that the player's `planetaryInstituteActionSpace.isAvailable` is false and that the tile gave
  what it shows (a mine tile one mine more; `ChargeFourPower` 4 power charged, area I emptied first, RB p.9; `OneQic` and
  `TwoQic` 1 and 2 Q.I.C.; `ThreeKnowledge` 3 knowledge, at most 15, RB p.10), and on the page the action token on the
  Tinkeroids' `[data-institute-action="16"]`; it logs `tinkering: <name> used in round <r>` (an ERROR line on a miss), keeps
  `solo-tinkering-used.png` (the board with the token) and at the end prints `walk:solo: tinkering tiles: <n> used`.
  `WALK_EXPECT_TINKERING=1` makes the walk exit 1 when no tile action was used. `WALK_EXPECT_TINKERING_DIALOG=1` (`walk.mjs`):
  once the API's game shows the Tinkeroids' tile of round 1 chosen (their state's `currentTinkeringTile`, which p1's token
  sees for either seat), the first round call must already hold a step `dialog "Choose a tinkering tile"` on the
  Tinkeroids' player's page, else an ERROR line (also when the steps end before the tile is chosen) and
  the walk exits 1; it prints `walk: tinkering dialog: ...`. The fixture `scripts/fixtures/setups/lost-fleet-solo-tinkeroids.json`
  is `lost-fleet-solo-moweyds.json` with `"factions":[16]`. The commands (`WALK_API_URL`/`WALK_APP_URL` as needed; the
  Automa plays the Geodens):
  `WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-tinkeroids.json WALK_AUTOMA_FACTION=11
  WALK_START_HEXES=I2-0 WALK_PREFER=tinkering WALK_TINKERING_FIRST=power WALK_EXPECT_TINKERING=1 STEPS=10 node
  scripts/walk/solo.mjs` (game AD: the Tinkeroids dictated, the choice and the tile's action), the recording
  `solo-tinkeroids-lost-fleet`; the same with `WALK_PICK=16` (game AE: the Tinkeroids picked in the dialog, then the tile;
  not recorded); `WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-2p-new-factions.json
  WALK_START_HEXES=I2-0,I4-0 WALK_EXPECT_TINKERING_DIALOG=1 node scripts/walk/walk.mjs` (game AH: game T's command, the
  two-player walk meets the dialog; its live check 2 fails as on main; not recorded).
  `WALK_PREFER=institute` (`solo.mjs`, any faction): until the player's planetary institute stands, "Upgrade" is chosen
  whenever it is offered and the player can pay it (6 credits and 4 ore from a trading station, 6 credits and 2 ore from a
  mine), aimed at its trading station, else its mine; among the buildings then offered it presses "Planetary Institute",
  else "Trading Station". It logs `institute: built in round <r>` once and at the end prints `walk:solo: institute: built in
  round <r>` (or `not built`).
  `WALK_EXPECT_DARKANIANS_GAIN=1` (`solo.mjs`, the Darkanians, any `WALK_PREFER`; LF p.13): once their institute stands,
  "Colonize" is chosen before the other preferences (even after a refused one) whenever the API's "Colonize" offer holds a
  hex of a space sector or a deep space tile (the sector's `tileKind` absent or 1; an interspace tile, 2, whose hexes' ids
  start with `I`, is no sector) holding no planet of theirs (none of their buildings but a Gaiaformer, a satellite or a space
  station) that they can pay as their resources stand, with no conversion (the hex's `requiredQics`; 1 terraforming step on
  a standard planet and 3 on a protoplanet at their `terraformingCost`; the mine's 2 credits and 1 ore, none on asteroids;
  another planet is left alone), and the mine aims at that hex. After such a mine it checks, within 10 s, that the game's
  `gameLogs` hold the player's entry `gains 2 credits, 1 knowledge (Planetary Institute)` with an `actionId` later than the
  game's last before the click, or else that the credits the mine left are 2 higher (at most 30; knowledge is no measure, it
  stops at 15). It logs `darkanians institute: +2 credits +1 knowledge on <hex>` (an ERROR line on a miss) and
  at the end prints `walk:solo: darkanians institute gains: <n>`; the walk exits 1 when `<n>` is 0. The whole games of part
  7d's last task, each not recorded (`WALK_API_URL`/`WALK_APP_URL` as needed; the Automa plays the Geodens):
  `WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-tinkeroids.json WALK_AUTOMA_FACTION=11
  WALK_START_HEXES=I2-0 WALK_FULL=1 WALK_PREFER=tinkering,new-planets WALK_TINKERING_FIRST=mine WALK_EXPECT_TINKERING=1
  timeout 45m node scripts/walk/solo.mjs` (game AF: a whole game of the Tinkeroids using their tiles: the mine tiles in
  rounds 1 and 4, the other four by the dialog's order or placed in rounds 3 and 6);
  `WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-darkanians.json WALK_AUTOMA_FACTION=11
  WALK_START_HEXES=I2-0 WALK_FULL=1 WALK_PREFER=institute,new-planets WALK_EXPECT_DARKANIANS_GAIN=1 timeout 45m node
  scripts/walk/solo.mjs` (game AG: a whole game of the Darkanians with their institute's gain).
- The Automa's level (slice 8; LF p.12, Automa spec §1). `WALK_AUTOMA_DIFFICULTY=<0..4>` (`solo.mjs`; an `AutomaDifficulty`
  number: 0 Automalein, 1 Automa, 2 Automaechtig, 3 Ultoma, 4 Alptrauma; 1 without it; another value exits 2) is the level
  sent by the API with `WALK_SETUP`, else clicked on the form in the radiogroup "Difficulty" (by its exact label), after "The
  Lost Fleet" and the two "Random". On the form the walk then reads the hints of all five levels (each radio's
  `aria-describedby`, then the text of that id), within 10 s, each word for word: in a Lost Fleet game its table
  `LF_HINTS`, each saying `starts at <n> VP` with the level's VP ("Easier: one card fewer, starts at 0 VP", "Standard,
  starts at 15 VP", "One more card, starts at 20 VP", "Two more cards, starts at 25 VP", "Two more cards and +1 VP on every
  gain, starts at 10 VP"), in a base game its table `BASE_HINTS` ("Easier: one card fewer, starts at 0 VP",
  "Standard", "One more card", "Two more cards", "Two more cards and +1 VP on every gain"); it logs `difficulty hint: 5
  checked`, then takes the form's screenshot `.walk/solo-01-new-game-form.png`. Right after the game is created, before any
  move, it checks the Automa's `automa.difficulty` and `state.points` against its table `STARTING_VP` (base `[0,10,10,10,10]`,
  Automa spec §1; Lost Fleet `[0,15,20,25,10]`, LF p.12) and logs `automa start: <level>, <n> VP checked`. A miss of either
  is an ERROR line, so the walk fails. At the end of a whole game it prints, for information only, `walk:solo: automa final
  tiles: <tile> <count>, <tile> <count>` and `walk:solo: automa structures: {...}` (the Automa's structures on the map by
  kind), and logs both tiles' counts and display VP for the player and the Automa (`final tiles: ...`; the view ranks the
  seats without the neutral player, so these VP can differ from those the end of the game gave). Two fixtures, each
  `lost-fleet-solo-tiles.json` with only `finalScoringTiles` changed (the same map of 8 asteroids):
  `scripts/fixtures/setups/lost-fleet-solo-automa.json` `[6,8]` (the asteroid tile on top, the distance tile at the bottom)
  and `lost-fleet-solo-automa-deep.json` `[7,8]` (the deep space tile on top, the distance tile at the bottom). The commands
  (`WALK_API_URL`/`WALK_APP_URL` as needed; the Automa plays the Geodens in AI and AJ):
  `WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-automa.json WALK_AUTOMA_FACTION=11
  WALK_AUTOMA_DIFFICULTY=3 WALK_START_HEXES=1-7,3-16 STEPS=10 timeout 15m node scripts/walk/solo.mjs` (game AI: Ultoma, 25
  VP, the asteroid and distance tiles), the recording `solo-automa-lost-fleet` (its first view holds the Automa at 25 VP
  and the final tiles 6 and 8; its Automa turns reach no new tiebreak: no mine, and its one mine-to-trading-station upgrade
  comes before any institute);
  `WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-automa-deep.json WALK_AUTOMA_FACTION=11
  WALK_AUTOMA_DIFFICULTY=2 WALK_START_HEXES=1-7,3-16 WALK_FULL=1 WALK_PREFER=new-planets,ships timeout 45m node
  scripts/walk/solo.mjs` (game AJ: a whole game at Automaechtig, 20 VP, with the deep space and distance tiles; not
  recorded); `WALK_EXPANSION=lost-fleet WALK_AUTOMA_DIFFICULTY=3 STEPS=2 timeout 15m node scripts/walk/solo.mjs` (game AK:
  by the form, the Lost Fleet's hints and 25 VP; not recorded); `WALK_AUTOMA_DIFFICULTY=3 STEPS=2 timeout 15m node
  scripts/walk/solo.mjs` (game AL: by the form, a base game, the base hints and 10 VP; not recorded).
- `pnpm container:smoke`, from the repository root, builds the server image
  (`docker build Backend`, tagged `gaiaproject-server:smoke`) and runs it against the local stack: it needs
  Docker and the running Supabase stack, uses port 5081 (and 9090 inside one
  container), names its containers `gaiaproject-smoke-<case>` and removes them
  by name. Never remove containers by a filter on `gaiaproject`: it matches the
  stack's own `supabase_*_gaiaproject`.

The website's adapter is chosen by the `VERCEL` variable: set (Vercel's build sets it), `Frontend/Web/vite.config.ts` uses `@sveltejs/adapter-vercel`; unset, `adapter-node`.
Local proofs (`web-smoke`, `web-play`, `pnpm walk`) always run against the Node build, never `VERCEL=1`; the Vercel build is proven by `VERCEL=1 pnpm build` producing `.vercel/output` (see the README).

## Stop

Stop the background tasks this session started. Then check that ports 3000,
5080 and 5081 are free; a process still listening there whose folder is in
this checkout was left behind by this session, and killing it is fine.
The Supabase stack stays up unless the human asks for
`pnpm supabase:stop`.

## Not covered

The old Svelte app, its Capacitor builds and the React app are deleted. The website has no
offline mode: it is installable (manifest and a minimal service worker), and needs the server to work.
