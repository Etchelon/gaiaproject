# Backend modernization, step 2: the replay test

Date: 2026-11-27. Branch: `develop/upgrade`. Follows step 1
(`2026-11-27-backend-step1-playable-on-local-supabase-design.md`), whose
roadmap this implements. Not reviewed by the owner before building: they
asked for the roadmap to be carried on without check-ins, so every decision
here is the author's call and is listed as such at the end.

## Why

Step 3 replaces the whole outer layer of the server (controllers, AutoMapper
mapping, JSON) and step 4 changes how games are stored. The game rules are
about 13,500 lines with a handful of tests, and nothing checks what the
server sends to the website. Before rewriting, the current behaviour has to
be pinned down so that "the new shell behaves like the old one" is a test
result, not a hope.

## Goal

1. Any game played on the developer's machine is recorded automatically:
   every move the website sent, what the server answered, and what each
   player's screen was given afterwards.
2. A test replays a recording against the server through its HTTP API,
   without a database or Supabase, and fails with a readable difference when
   any answer differs from the recording.
3. One recording is in the repository at the end of this step: the opening
   of a two-player game (setup and the first turns of round 1), produced by
   the browser script that walked step 1's goal path. That script moves into
   the repository as a development tool (`npm run walk`), because it is the
   only way to produce a recording without a person, and it doubles as an
   end-to-end check of the whole app.

A full six-round recording needs a person (or a bot that does not exist) to
play a whole game. It is made by the owner's play-through and added
afterwards with one command; step 3 must not be trusted without it.

## Non-goals

- No bot that plays the game by itself.
- No change to the game rules, the routes, the JSON the server sends, or the
  database.
- No browser test suite: the walk is one script, run by hand, and
  `local-ci` does not run it.
- Not pinned by this step, and therefore owed by step 3's spec before the
  old shell is deleted: the `GameStateChanged` push (today it carries
  exactly the `Game/{id}` view of each viewer, which is what is recorded,
  but nothing checks that it stays so), the list routes (`UserGames`,
  `AllGames`), the notes routes and the `Users` routes. `CreateGame` (the
  replay starts from stored documents, so the request is never sent; its
  answer is the game id as text/plain) and `DeleteGame` are not pinned
  either, and the replay goes around `CachedGameDataProvider`.
- The recorder is not a feature for players and never runs outside
  development.

## Design

### 1. The recorder (in `Backend/Endpoint`)

- Switched on by the setting `Recording:Directory`; empty or absent means
  off, and then nothing is registered. `appsettings.Development.json` sets
  it to `../../.recordings`; a relative value is resolved against the
  Endpoint's content root, so that is `.recordings/` at the repository
  root, which `.gitignore` lists.
- One file per game, `<game id>.jsonl`, one JSON object per line, appended
  as the game is played:
  - a `created` line when a game is created: the game id, its creator, the
    players' profiles with every field the `User` model holds (id, username,
    first, middle and last name, avatar, `created_at`: the views show
    `memberSince`), the game document right after creation and the
    initial-state document (both as `GameDocumentSerializer` writes them),
    and the views (below);
  - an `action` line after every request to `Action/{gameId}`, whatever its
    outcome: the acting player's id, the request body as parsed JSON, the
    response status and its body as parsed JSON (a 5xx is recorded as its
    status only), and, when the action was handled, the views;
  - a `rollback` line after every request to `RollbackGameAtAction`: the
    requesting player's id, the action id, the response status and body,
    and, when the status is 204, the views.
- Every line carries a sequence number: its 1-based position in the file
  (`created` is 1). Lines of one game are written under one lock, in the
  order the requests complete.
- "The views" are what `GET api/GaiaProject/Game/{id}` returns at that
  moment to each player and to a visitor who is not signed in, serialised
  with the API's own JSON settings, keyed by player id (`anonymous` for the
  visitor). They are computed from the game as a later GET would read it,
  that is after a round trip through `GameDocumentSerializer` (which turns
  dates into UTC milliseconds), not from the object still in memory.
- Request and response are captured where both exist, around the controller
  action (an MVC filter). Documents and views are read back from storage
  after the action has run, which gives them exactly as a later request
  would see them. A request the framework refuses before the controller runs
  (not signed in, a body that is not JSON) is not recorded.
- Profiles are recorded once, on the `created` line: editing a profile
  while one of its games is being recorded makes that recording unusable.
- A failure to record never breaks the game: it is logged and the request
  goes on.
- Deleting a game leaves its recording alone.

### 2. The replay test (new project `Backend/Test/Endpoint.Test`)

- xunit with `Microsoft.AspNetCore.Mvc.Testing`: the real API is started in
  memory, with three substitutions and one setting. Game storage and user
  storage (`IProvideGameData`, `IProvideUserData`) are in-memory fakes
  filled from the recording; the game fake keeps each document as JSON text
  and reads it back through `GameDocumentSerializer` on every call, as the
  database does. Sign-in is a test scheme that replaces JWT bearer as the
  default scheme, takes the acting player's id from a request header into a
  `NameIdentifier` claim, and yields no identity without the header (the
  anonymous visitor). The recorder is switched off
  (`Recording:Directory` empty), and a test fails if a run writes under
  `.recordings/`. Nothing else is replaced: routing, controllers, mapping
  and JSON are the real ones.
- Faking `IProvideGameData` leaves out the in-memory cache
  (`CachedGameDataProvider`). That is equivalent as long as a handled action
  always clears the cached game and a rejected one never changes it, which
  holds today.
- For every recording under `Backend/Test/Endpoint.Test/Recordings/`
  (`*.jsonl.gz`): put the recorded game and initial-state documents in the
  fake storage; check the views against the `created` line; then, line by
  line, send each recorded request as the recorded player, compare the
  response, and compare the views of every player and of the anonymous
  visitor.
- Comparison is on parsed JSON, ignoring property order, after removing
  what is not part of the contract: values that are wall-clock time by
  nature (known up front: the `timestamp` of game logs and sub-logs, and
  `ended`) and Newtonsoft's `$type` properties, which the website never
  reads and step 3 will stop sending. The list is short, explicit and lives
  in one place in the test; it is completed by comparing a recording with
  its replay, never by comparing two replays. Anything else that differs is
  a failure. The failure message names
  the recording, the line, the viewer and the first JSON path that differs,
  with both values.
- The test project knows the server only through HTTP and the two storage
  interfaces, so step 3 can run the same recordings against the new shell by
  swapping the application under test.

### 3. Recordings in the repository

- `npm run recording:add -- <game id> <name>` (root `package.json`)
  compresses `.recordings/<game id>.jsonl` to
  `Backend/Test/Endpoint.Test/Recordings/<name>.jsonl.gz`.
- The first one, `opening-2p`, is produced by `npm run walk` against the
  API with the recorder on.
- Recordings start from documents in step 1's storage format. Step 4, which
  replaces that format, converts the recordings once, before it drops
  `MongoDB.Bson`; the converted recordings replaying to the same views is
  step 4's check.
- A recording made on one machine replays on any other: it carries the
  players it needs.

### 4. Skills

`local-ci` runs the new test project with the backend side. `local-dev`
says that games played locally are recorded, how one becomes a test, and how
to run the walk. `dev-flow` no longer says the Endpoint has no tests.

## Decisions made without the owner

- The replay goes through HTTP rather than calling the engine directly: it
  is the only boundary both the old and the new shell share, and it is what
  the website depends on.
- The recorder keeps the views, not the stored game document after each
  action: the views are what must not change in step 3, and the document
  format is exactly what step 4 changes. Rule changes still show, because
  the views carry the board, the players, the resources and the log.
- Recordings are compressed JSON lines in git (an opening is a few hundred
  kilobytes compressed; a full game an estimated one to three megabytes).
- Recording is on by default in development.
- The walk script and a pinned Playwright become part of the repository's
  development tools.
- The owner's review of this spec is skipped at their own request ("keep
  going until the end of the roadmap or until you need me").
- Rejected actions are recorded and replayed too: they pin the validation
  messages.

## Left to the builder

- The classes of the recorder and how the view mapping is shared between
  `GamesWorkerService` and the recorder.
- The exact list of ignored JSON paths beyond the known ones.
- Whether `Program` needs a `public partial class Program` line for the
  test host, how test settings reach `Program.cs` early enough (it reads
  configuration before `Build()`), and how recordings reach the test's
  output folder.
