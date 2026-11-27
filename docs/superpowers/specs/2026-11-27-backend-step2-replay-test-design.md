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
   the browser script that walked step 1's goal path.

A full six-round recording needs a person (or a bot that does not exist) to
play a whole game. It is made by the owner's play-through and added
afterwards with one command; step 3 must not be trusted without it.

## Non-goals

- No bot that plays the game by itself.
- No change to the game rules, the routes, the JSON the server sends, or the
  database.
- No browser tests in the repository: the walk script stays a development
  aid outside it.
- The recorder is not a feature for players and never runs outside
  development.

## Design

### 1. The recorder (in `Backend/Endpoint`)

- Switched on by the setting `Recording:Directory`. It is set in
  `appsettings.Development.json` to a git-ignored folder `.recordings/` at
  the repository root, and absent everywhere else: without the setting
  nothing is recorded and nothing is registered.
- One file per game, `<game id>.jsonl`, one JSON object per line, appended
  as the game is played:
  - a `created` line when a game is created: the game id, its creator, the
    players' profiles (id, username, first and last name, avatar: everything
    the views show about a user), the game document right after creation and
    the initial-state document (both as `GameDocumentSerializer` writes
    them), and the views (below);
  - an `action` line after every action request, accepted or rejected: its
    sequence number, the player's id, the request body exactly as the
    website sent it, the response body exactly as the API returned it, and,
    when the action was accepted, the views;
  - a `rollback` line when a game is rolled back to an earlier action
    (`RollbackGameAtAction`): the action id, then the views.
- "The views" are what `GET api/GaiaProject/Game/{id}` would return at that
  moment for each player and for a visitor who is not signed in, serialised
  with the API's own JSON settings, keyed by player id (`anonymous` for the
  visitor).
- A failure to record never breaks the game: it is logged and the request
  goes on.
- Deleting a game leaves its recording alone.

### 2. The replay test (new project `Backend/Test/Endpoint.Test`)

- xunit with `Microsoft.AspNetCore.Mvc.Testing`: the real API is started in
  memory, with three substitutions: game storage and user storage are
  in-memory fakes filled from the recording, and sign-in is a test scheme
  that takes the acting player's id from a request header. Nothing else is
  replaced: routing, controllers, mapping and JSON are the real ones.
- For every recording under `Backend/Test/Endpoint.Test/Recordings/`
  (`*.jsonl.gz`): put the recorded game and initial-state documents in the
  fake storage; check the views against the `created` line; then, line by
  line, send each recorded request as the recorded player, compare the
  response, and compare the views of every player and of the anonymous
  visitor.
- Comparison is on parsed JSON, ignoring property order, after removing the
  values that are wall-clock time by nature (log timestamps and the like).
  The list of ignored paths is short, explicit and lives in one place in the
  test; anything else that differs is a failure. The failure message names
  the recording, the line, the viewer and the first JSON path that differs,
  with both values.
- The test project knows the server only through HTTP and the two storage
  interfaces, so step 3 can run the same recordings against the new shell by
  swapping the application under test.

### 3. Recordings in the repository

- `npm run recording:add -- <game id> <name>` (root `package.json`)
  compresses `.recordings/<game id>.jsonl` to
  `Backend/Test/Endpoint.Test/Recordings/<name>.jsonl.gz`.
- The first one, `opening-2p`, is produced by running the step 1 walk script
  against the API with the recorder on.
- A recording made on one machine replays on any other: it carries the
  players it needs.

### 4. Skills

`local-ci` runs the new test project with the backend side. `local-dev`
says that games played locally are recorded and how one becomes a test.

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
- Rejected actions are recorded and replayed too: they pin the validation
  messages.

## Left to the builder

- How the views are computed inside the recorder without a second database
  read, and where it hooks into `GamesWorkerService`.
- The exact list of ignored JSON paths, found by replaying the first
  recording twice.
- Whether `Program` needs a `public partial class Program` line for the
  test host, and how the Supabase client registration is kept from touching
  the network in tests.
