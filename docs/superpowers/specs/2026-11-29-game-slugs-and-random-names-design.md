# Game slugs and random game names: design

Date: 2026-11-29. Status: reviewed once by a fresh reviewer (findings folded in); waiting for the owner's review.

## Intent

Creating a game should not stop on "think of a name". The new-game page opens with a random, readable,
space-flavoured name already filled in; the player can keep it, draw another, or type their own. Game pages are
reached by a readable address made from the name (`/game/friday-night-482913`) instead of the 24-character id.

Why: less friction when starting a game, and addresses people can read and share.

## Goals

- The game name is optional for the player: the page always has a name to send.
- Names may repeat: a player can call every game "Friday Night".
- Every game gets a unique slug, made by the C# server when the game is created, and the website's game page lives
  at `/game/<slug>`.

## Non-goals

- Hiding the game id. It stays in the website's background traffic (moves, notes, live updates) and in the C#
  server's routes. Only the address in the browser bar changes.
- Renaming games, or changing a slug after creation.
- Any data migration, backfill or redirect of old `/game/<id>` addresses: the app has no real users or games yet.

## Anti-goals

- A player ever seeing a "name taken" or "slug taken" error.
- The browser downloading the word lists.

## Approaches considered

1. **Unique names, checked by the C# server** (first idea): a server route hands out unused names; the database
   refuses a repeated name, typed or random. Dropped: it stops a player reusing a name they like.
2. **Unique slugs, names free** (chosen): the name is free text; the slug is the name tidied plus six random digits,
   and only the slug is unique. The database guarantees it; the server quietly retries in the rare collision.
3. **Slugs everywhere** (every C# route takes the slug): rejected. The id is not secret, and moves, notes, rollback,
   delete and the live-update channel all key on it today; only the address needed to change.

The random name generator: first planned as a C# route, then moved to the website's server side (a SvelteKit remote
query) once uniqueness moved to the slug: no C# route, no word lists in the browser.

## The design

### Database (Supabase migration)

- `public.games` gains `slug text not null` with a unique index on it.
- Written for an empty table: no default, no backfill (owner's decision; a hosted database holding throwaway test
  games has them deleted before the push).
- No new grant or policy: the server reads and writes `games` with the secret key, the website never reads it directly.
- `Frontend/Web/src/lib/supabase/db.ts` regenerated in the same commit.

### C# server

- **Slug rule.** From the game name: strip accents (Unicode decomposition, drop combining marks), lowercase, every run
  of characters other than `a-z` and `0-9` becomes one dash, dashes trimmed at both ends, cut to 40 characters at
  most (then trailing dashes trimmed again). An empty result becomes `game`. Then `-` and six random digits,
  zero-padded (`000000` to `999999`). Examples: "Friday Night Clash!" → `friday-night-clash-482913`;
  "Galassia È Nostra" → `galassia-e-nostra-007142`; "🚀🚀" → `game-530981`.
- **Where the rule lives.** A pure static class `GameSlugs` next to `GameIds`
  (`Backend/Libraries/Engine/DataAccess`): the slug rule, with the six digits from an injectable random source so the
  collision test can force a repeat.
- **Where it is used.** Every game store makes the slug when it creates the game, next to the id:
  `SupabaseGameDataProvider.CreateGame` (which calls `GameIds.New()` today), the Server.Test store
  `Fakes/InMemoryGameData.cs` (which also refuses a repeated slug, as the database does) and the Engine.Test store
  `TestGameDataProvider`.
- **Where it is stored.** In both the `slug` column (`GameRow`, written by `ToRow`) and the game document (a
  settable `Slug` property on `GaiaProjectGame`), since every view is built from the document.
- **It must survive every rebuilt game object.** Two places copy a game field by field and must copy `Slug`:
  `GaiaProjectGame.Clone()` (every move goes through it) and the game `GameManager.GetGameAtAction` rebuilds for a
  rollback. Otherwise the next save writes a null slug and fails on `not null`. A Server.Test check creates a game,
  makes one move and one rollback, and asserts the slug is unchanged.
- **Collision.** The unique index is named `games_slug_key`. When the insert fails with Postgres error 23505 naming
  that index, draw new digits and insert again, up to 5 attempts; after that the error surfaces as today's unhandled
  failure (500). Any other insert error, including a repeated id, is not retried.
- **Lookup route.** New anonymous route `GET api/GaiaProject/GameBySlug/{slug}` in the same group as `Game/{id}`,
  same authorization and answer (the `GameStateViewModel` for the viewer the token picks, 404 when no game has that
  slug). `GetGameBySlug` is added to `IProvideGameData`, `GameManager`, `SupabaseGameDataProvider`,
  `InMemoryGameData` and `TestGameDataProvider`. `Game/{id}` stays: the tests and the smoke scripts use it.
- **Views.** `GameStateViewModel` and `GameInfoViewModel` (through their shared base) gain `Slug`, filled in
  `Backend/Server/Games/Views`.
- **CreateGame answer.** Today plain text with the id. It becomes JSON `{ "id": "...", "slug": "..." }`:
  `CreatedGameViewModel { Id, Slug }` in `Backend/Libraries/ViewModels`, mirrored by `CreatedGameDto` in
  `lib/dto/interfaces.ts`. The website goes to the slug; the scripts keep the id for their API calls.
- **The development recorder.** `Backend/Server/Recording/RecordingFilter.cs` recognises a created game only from a
  plain-text answer; its CreateGame case reads the id from the `CreatedGameViewModel` instead. Without this, new
  recordings silently lose their "created" line and cannot be replayed.
- **Game name.** Unchanged: free text, stored as sent. No uniqueness.

### Website (Frontend/Web)

- **Contract.** `GameBaseDto` gains `slug: string`; `createGame` in `games.remote.ts` becomes
  `api.post<CreatedGameDto>` and returns `{ id, slug }`; a new `routes.gameBySlug` in `lib/server/api.ts`.
  `routes.game` is removed: no remote function reads `Game/{id}` any more (the scripts call it directly).
- **Random names.** A server-only module under `src/lib/server/` holds the word lists and builds a name; a remote
  query `getRandomGameName` in `games.remote.ts`, behind `requireUser()` (the page is signed-in only), returns one
  name. The browser never receives the lists.
  - Lexicon: general space-opera words and real star names (Vega, Altair, Rigel...), nothing from a franchise or the
    board game's own vocabulary.
  - Shape: Title Case, two or three words, from a few patterns such as "<Adjective> <Noun>" ("Silent Quasar") and
    "<Noun> of <Star>" ("Drift of Vega"). No digits: uniqueness is the slug's job.
  - Enough words that the same name rarely comes up twice in a row (tens of words per list).
- **New-game page**, the Details panel:
  - The name field opens holding a random name. The page does not await the query (that would hold back the whole
    page): the field shows a quiet placeholder and stays usable, and is filled from the query's `.current` once it
    arrives. If the query fails, the field stays empty and launching still works (see the empty case).
  - A name that arrives while in own-name mode only becomes the last random name: it never overwrites typing.
  - A dice button next to the field draws another random name with `getRandomGameName().refresh()` (calling the
    query again would return the cached name); shown only in random mode.
  - Under the field, an underlined text button. Random mode: "You can give it a name instead": clears the field,
    focuses it, switches to own-name mode. Own-name mode: "Use a random name instead": puts back the last random name
    and switches to random mode.
  - Typing in the field while in random mode switches to own-name mode (the field now holds the player's name).
  - The empty case, in either mode: a name that is empty after trimming sends the last random name; if there is none
    (still loading, or the query failed), "Untitled game". This also covers a Launch press before the first name
    arrives.
  - "Launch game" no longer needs a name. The `createGame` remote command still requires a non-empty name: the page
    always sends one.
- **Game page route** moves from `routes/game/[id]` to `routes/game/[slug]`. `getGame` is replaced by
  `getGameBySlug(slug)` (reading `GameBySlug`); the route passes that query to `GamePage`, so the fetch queue's
  refreshes after a live ping also go to `GameBySlug`. The route hands `game.id` to everything that uses the id
  today (`GamePage`'s `id` prop, the fetch queue, the live-update channel, notes, moves, rollback) and keys the page
  by the slug. The live updates keep the topic `game:<id>`: unchanged.
- **Unknown slug.** `GameBySlug` answers 404, which `api.ts` turns into `error(404)` and `+error.svelte` shows,
  exactly as an unknown id does today.
- **Stale text.** Comments naming `getGame` or `Game/{id}` as the page's source are updated:
  `GameFetchQueue.ts`, `GamePage.svelte`, `game.remote.ts`, and section 2 of the `api-contract` skill.
- **Links.** `GameCard` links to `/game/{game.slug}`; after "Launch game" the page goes to `/game/<slug>`;
  `routes/+layout.svelte` checks the new route id `/game/[slug]`.

### Tests and scripts

- **Snapshots.** The new game's body is already left out of the stored snapshot, and views of games the tests create
  are not stored either; every stored view comes from a recording and gains a fixed `"slug": null`. What changes:
  the "created" snapshot's content type (text to JSON); `GamesTests` where it reads the answer as text (the
  `^[0-9a-f]{24}$` check and the two places that use the answer as the game id); an alias for the slug in the path of
  any new `GameBySlug` snapshot. Snapshot files updated in the same commit, by the update run then a normal run.
- **Recordings stay untouched.** Recorded games hold game documents without a slug, so their views answer
  `slug: null` while the stored views have no such member; the person-played recordings (`full-2p-*`) cannot be
  re-recorded. The `slug` member is ignored only where a test compares answers with views stored in a recording
  (`ReplayTests.CompareViews`, and `GameViewsTests` if it does the same), never in `JsonContract`'s shared ignore
  list, which the strict snapshot comparison also uses.
- **Unit tests.** The slug rule (accents, punctuation runs, the 40-character cut, the empty case, six zero-padded
  digits) in a plain Engine.Test class, with no database. The retry on a collision runs against the local database,
  next to `SupabaseGameDataProviderTests` (`LocalSupabase` category).
- **Scripts.** Those that read CreateGame's answer as a plain id (api-smoke, recording-smoke, realtime-smoke,
  web-smoke, web-play, walk/12, walk/13) read `.id` from the JSON, and those that open the game page in a browser go
  to `/game/<slug>`. `walk/03-create.mjs` waits for `/game/<slug>`, reads the slug from the address, gets the id
  from `GameBySlug` with p1's token, and writes the id to `game-id.txt` (read by the API calls of 08 and 09) and the
  slug to a new `game-slug.txt` (read by the browser steps of 09 and 12). `rls-smoke.mjs` adds
  `slug: "rls-smoke-000000"` to the game row it inserts.

## Constraints

- `api-contract` skill: the HTTP contract (route, ViewModels, CreateGame's answer) and the database contract
  (column, C# row model, `db.ts`) change on both sides in the same commit.
- Work branches from `main` as one draft pull request; the owner merges and runs `supabase db push` on the hosted
  project.

## Calls made by Claude (open to correction)

- Random names read as plain words without digits ("Quasar Drift"), since the slug now carries the digits.
- Slugs keep only `a-z` and `0-9` after removing accents; other scripts fall back to `game-NNNNNN`.
- Slug base cut at 40 characters; six digits, zero-padded; up to 5 attempts on a collision.
- `CreateGame` answers JSON `{ id, slug }` rather than only the slug, to keep the scripts' API calls on the id.
- The name query requires a signed-in user.
- A new `GameBySlug/{slug}` route rather than letting `Game/{id}` accept either.
- Typing in random mode switches to own-name mode; an empty own name falls back to the last random name, then to
  "Untitled game".

## Left to the builder

- Exact word lists and name patterns, within the lexicon above.
- The dice button's icon and the text buttons' styling, matching the page.
