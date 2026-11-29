# Game slugs and random game names: design

Date: 2026-11-29. Status: approved in conversation, pending the owner's review of this document.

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
- **Where.** The slug is made when the game is created, next to where the id is made today
  (`SupabaseGameDataProvider.CreateGame`, which calls `GameIds.New()`). It is stored in both the `slug` column
  (`GameRow`) and the game document (a settable `Slug` property on `GaiaProjectGame`), so every place that loads
  a game from its document has it, and rollback and replay keep it.
- **Collision.** When the insert fails because the slug exists (unique violation), draw new digits and insert again,
  up to 5 attempts; after that the error surfaces as today's unhandled failure (500). Any other insert error is not
  retried.
- **Lookup route.** New anonymous route `GET api/GaiaProject/GameBySlug/{slug}`, same authorization and answer as
  `Game/{id}` (the `GameStateViewModel` for the viewer the token picks, 404 when no game has that slug). Needs a
  data-provider method to find a game by slug. `Game/{id}` stays: the tests and the smoke scripts use it.
- **Views.** `GameStateViewModel` and `GameInfoViewModel` (through their shared base) gain `Slug`, filled in
  `Backend/Server/Games/Views`.
- **CreateGame answer.** Today plain text with the id. It becomes JSON `{ "id": "...", "slug": "..." }` (a new
  ViewModel), so the website can go to the slug and the scripts keep the id for their API calls.
- **Game name.** Unchanged: free text, stored as sent. No uniqueness.

### Website (Frontend/Web)

- **Contract.** `GameBaseDto` gains `slug: string`; the `createGame` remote command returns `{ id, slug }`; a new
  `routes.gameBySlug` in `lib/server/api.ts`.
- **Random names.** A server-only module under `src/lib/server/` holds the word lists and builds a name; a remote
  `query` returns one name per call. The browser never receives the lists.
  - Lexicon: general space-opera words and real star names (Vega, Altair, Rigel...), nothing from a franchise or the
    board game's own vocabulary.
  - Shape: Title Case, two or three words, from a few patterns such as "<Adjective> <Noun>" ("Silent Quasar") and
    "<Noun> of <Star>" ("Drift of Vega"). No digits: uniqueness is the slug's job.
  - Enough words that the same name rarely comes up twice in a row (tens of words per list).
- **New-game page**, the Details panel:
  - The name field opens holding a random name. While it loads, the field shows a quiet placeholder and stays
    usable; if the query fails, the field is simply empty and launching still works (see the empty case).
  - A dice button next to the field draws another random name (a fresh call of the query); shown only in random mode.
  - Under the field, an underlined text button. Random mode: "You can give it a name instead": clears the field,
    focuses it, switches to own-name mode. Own-name mode: "Use a random name instead": puts back the last random name
    and switches to random mode.
  - Typing in the field while in random mode switches to own-name mode (the field now holds the player's name).
  - The empty case: in own-name mode with an empty field, the game is created with the last random name; if there is
    none (the query failed), with "Untitled game".
  - "Launch game" no longer needs a name. The `createGame` remote command still requires a non-empty name: the page
    always sends one.
- **Game page route** moves from `routes/game/[id]` to `routes/game/[slug]`. It loads the game with
  `getGame(slug)` (renamed or re-pointed to `GameBySlug`), then hands `game.id` to everything that uses the id
  today (`GamePage`'s `id` prop, the fetch queue, the live-update channel, notes, moves, rollback). The live
  updates keep the topic `game:<id>`: unchanged.
- **Links.** `GameCard` links to `/game/{game.slug}`; after "Launch game" the page goes to `/game/<slug>`;
  `routes/+layout.svelte` checks the new route id `/game/[slug]`.

### Tests and scripts

- **Snapshots.** CreateGame's answer and every game view gain the slug; the slug's digits are random, so snapshot
  tests need them made predictable (an injectable random source, or an alias the way `snapshots.Alias` already
  handles the created game id). Snapshot files updated in the same commit.
- **Recordings stay untouched.** Recorded games hold game documents without a slug, so their views answer
  `slug: null`; the person-played recordings (`full-2p-*`) cannot be re-recorded. The replay comparison ignores the
  `slug` member of the views (one documented exception), instead of re-recording.
- **Unit tests** for the slug rule (accents, punctuation runs, the 40-character cut, the empty case, six digits) and
  the retry on a collision, in `Engine.Test` next to `SupabaseGameDataProviderTests`.
- **Scripts** that read CreateGame's answer as a plain id (`scripts/*.mjs`, `scripts/walk/*.mjs`) read `.id` from
  the JSON; those that open the game page in a browser go to `/game/<slug>`; `walk/03-create.mjs` (which types a
  name and reads the id from the address) is updated to the new page.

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
- A new `GameBySlug/{slug}` route rather than letting `Game/{id}` accept either.
- Typing in random mode switches to own-name mode; an empty own name falls back to the last random name, then to
  "Untitled game".

## Left to the builder

- Exact word lists and name patterns, within the lexicon above.
- How the snapshot tests make the slug predictable.
- The dice button's icon and the text buttons' styling, matching the page.
