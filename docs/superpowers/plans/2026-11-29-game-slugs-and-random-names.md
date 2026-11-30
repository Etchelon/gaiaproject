# Game slugs and random game names Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Every game gets a unique slug made by the C# server, the website's game page lives at `/game/<slug>`, and the new-game page opens with a random space-flavoured name the player can keep, redraw or replace.

**Architecture:** A `slug` column (unique index `games_slug_key`) and a `Slug` property in the game document; the slug rule is a pure static class `GameSlugs` used by every game store at creation, with a retry on a slug collision. A new anonymous route `GameBySlug/{slug}` serves the game page; `CreateGame` answers `{ id, slug }`. Random names come from word lists in a SvelteKit server-only module, through a remote query.

**Tech Stack:** .NET (minimal API, xunit), Supabase (Postgres migration, supabase-csharp), SvelteKit/Svelte 5 remote functions, valibot, pnpm.

**Spec:** `docs/superpowers/specs/2026-11-29-game-slugs-and-random-names-design.md` (read it: it holds the slug rule, the page behaviour and the "Calls made" this plan follows).

## Global Constraints

- Branch `feat/game-slugs-random-names` (from `main`). Never commit to, push to or merge into `main`. Do not push.
- Every commit message ends with: `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`
- Slug: accents stripped, lowercase, runs of anything other than `a-z0-9` become one dash, dashes trimmed, base cut to 40 characters (then trailing dashes trimmed), empty base becomes `game`, then `-` and six zero-padded random digits.
- Collision: retry only on Postgres 23505 naming `games_slug_key`, at most 5 attempts in total.
- Random names: Title Case, two or three words, general space-opera words and real star names, no digits, nothing from a franchise or the board game's vocabulary.
- Empty name (after trimming), in either mode: send the last random name, else `Untitled game`.
- No backfill, default or redirect for existing data: the database is treated as empty.
- Never run a Supabase command against the hosted project (no `link`, `db push`, `--linked`).

## Review Focus

1. A move or a rollback on a newly created game keeps its slug (a lost slug makes the next save fail on `not null`) — Task 2, test `SlugSurvivesMoveAndRollback`.
2. A name made only of emoji or non-Latin letters still creates a game, slug `game-NNNNNN` — Task 1, test `EmptyBaseBecomesGame`.
3. Typing before the first random name arrives is never overwritten — Task 4, browser check.
4. Launch with an own name of only spaces sends the last random name — Task 4, browser check.
5. An address with a slug no game has shows the not-found page, not a crash — Task 2 (`GameBySlug` 404 snapshot) and Task 4 browser check.

---

### Task 1: Slug in the database, the game document and every game store

Follow the `api-contract` skill: both sides of the contract in this task's commit.

**Files:**
- Create: `supabase/migrations/<timestamp>_game_slugs.sql` (via `pnpm exec supabase migration new game_slugs`)
- Modify: `Frontend/Web/src/lib/supabase/db.ts` (regenerated, never by hand)
- Create: `Backend/Libraries/Engine/DataAccess/GameSlugs.cs`
- Modify: `Backend/Libraries/Engine/Model/GaiaProjectGame.cs` (property + `Clone()`)
- Modify: `Backend/Libraries/Engine/Logic/GameManager.cs` (`GetGameAtAction` rebuilt game; new `GetGameBySlug`)
- Modify: `Backend/Libraries/Engine/DataAccess/Abstractions/IProvideGameData.cs`
- Modify: `Backend/Libraries/Engine/DataAccess/Rows/GameRow.cs`, `Backend/Libraries/Engine/DataAccess/SupabaseGameDataProvider.cs`
- Modify: `Backend/Test/Server.Test/Fakes/InMemoryGameData.cs`, `Backend/Test/Engine.Test/Logic/ActionHandlers/TestGameDataProvider.cs`
- Modify: `scripts/rls-smoke.mjs` (the game row it inserts gets `slug: "rls-smoke-000000"`)
- Test: `Backend/Test/Engine.Test/DataAccess/GameSlugsTests.cs` (plain, no database), `Backend/Test/Engine.Test/DataAccess/SupabaseGameDataProviderTests.cs` (LocalSupabase), `Backend/Test/Server.Test/InMemoryGameDataTests.cs` (mirrors the Supabase tests)

**Interfaces:**
- Produces: `public static class GameSlugs` in namespace `GaiaProject.Engine.DataAccess` with `public static string New(string name, Func<int> digits = null)` (`digits` returns 0..999999; default uses `RandomNumberGenerator.GetInt32(1_000_000)`) and `public static string Base(string name)` (the part before the digits).
- Produces: `public string Slug { get; set; }` on `GaiaProjectGame`; `Task<GaiaProjectGame> GetGameBySlug(string slug)` on `IProvideGameData` and `GameManager` (null when none).
- Produces: `SupabaseGameDataProvider(Client client, Func<int> slugDigits = null)` (optional second parameter, for the collision test; DI still resolves it to its default), and `InMemoryGameData(Func<int> slugDigits = null)` refusing a repeated slug the same way (draws again, at most 5 attempts, then throws).

- [ ] **Step 1: Migration.** Start the local Supabase stack first (`local-dev` skill); `pnpm supabase:reset` wipes local users and data, which is fine. `alter table public.games add column slug text not null;` and `create unique index games_slug_key on public.games (slug);`. Apply with `pnpm supabase:reset`, then `pnpm supabase:types`; `git diff Frontend/Web/src/lib/supabase/db.ts` shows only `slug` added to `games`.
- [ ] **Step 2: Failing tests for the rule**, `GameSlugsTests`, digits fixed to `() => 482913` unless stated:
  - `TidiesTheName`: `New("Friday Night Clash!")` == `"friday-night-clash-482913"`
  - `StripsAccents`: `New("Galassia È Nostra", () => 7142)` == `"galassia-e-nostra-007142"`
  - `EmptyBaseBecomesGame`: `New("🚀🚀", () => 530981)` == `"game-530981"`; `New("銀河")` and `New("  ")` start with `"game-"`
  - `CutsAt40`: `Base(new string('a', 39) + " bcd")` == `new string('a', 39)` (no trailing dash) and `Base` of a 60-letter word has length 40
  - `SixDigitsByDefault`: `New("x")` matches `^x-[0-9]{6}$`
- [ ] **Step 3:** Run `dotnet test ./Backend/Test/Engine.Test/ --filter FullyQualifiedName~GameSlugsTests` → fails (no `GameSlugs`). Implement `GameSlugs` (`NormalizationForm.FormD`, drop `UnicodeCategory.NonSpacingMark`, lowercase invariant). Run again → passes.
- [ ] **Step 4: The slug in the model.** Add `Slug` to `GaiaProjectGame`, copy it in `Clone()` and in the game `GetGameAtAction` builds (`Slug = currentState.Slug`). `GameRow` gets `[Column("slug")] public string Slug`, filled by `ToRow`.
- [ ] **Step 5: Creation and lookup in the three stores.** `SupabaseGameDataProvider.CreateGame` sets `game.Slug = GameSlugs.New(game.Name, _slugDigits)` and inserts; on a `Supabase.Postgrest.Exceptions.PostgrestException` whose message contains both `23505` and `games_slug_key`, draws a new slug and inserts again, at most 5 attempts, then rethrows; any other failure rethrows at once. `GetGameBySlug` reads the row by `slug`, like `GetGame` by id. `InMemoryGameData.CreateGame` sets the slug the same way; the repeated-slug check and `GetGameBySlug` scan the stored documents (`AllGames().FirstOrDefault(g => g.Slug == slug)`): no separate index, since `CopyFrom`, `Add` and `DeleteGame` also change what is stored. `TestGameDataProvider.GetGameBySlug` returns the game whose `Slug` matches or null. `GameManager.GetGameBySlug` mirrors `GameManager.GetGame` (same post-processing, if any).
- [ ] **Step 6: Collision test (LocalSupabase)** in `SupabaseGameDataProviderTests`: `RetriesOnASlugCollision`: build both games with one `NewGame()` name (unique per run: the local database is shared and never cleaned); create the first with a provider whose digits always answer `1`, then the second with a provider whose digits answer `1`, then `2`; assert the second game's slug ends with `-000002` and both games are stored. Also `GetGameBySlugFindsTheGame`: create, then `GetGameBySlug(game.Slug).Id == game.Id`, and an unknown slug gives null. Run `dotnet test ./Backend/Test/Engine.Test/` (local Supabase running, see `local-dev`): all pass. If a stored-format test lists `GaiaProjectGame`'s stored members, add `Slug` there.
- [ ] **Step 7:** Mirror `RetriesOnASlugCollision` and `GetGameBySlugFindsTheGame` in `InMemoryGameDataTests`. `node scripts/rls-smoke.mjs` passes with the slug added to its row. `dotnet build ./Backend/Server/ --configuration Release` succeeds and `dotnet test ./Backend/Test/Server.Test/ --configuration Release` passes in full (the views do not change until Task 2).
- [ ] **Step 8: Commit** `feat(server): a unique slug for every game, made at creation` with the co-author line.

### Task 2: Slug in the HTTP contract, the game page at /game/[slug]

Follow the `api-contract` skill: both sides of the contract in this task's commit.

**Files:**
- Modify: `Backend/Libraries/ViewModels/GameBaseViewModel.cs` (`Slug`); Create: `Backend/Libraries/ViewModels/CreatedGameViewModel.cs`
- Modify: `Backend/Server/Games/Views/GameInfoViews.cs`, `GameStateViews.cs` (`Slug = game.Slug`)
- Modify: `Backend/Server/Games/GamesService.cs` (`CreateGame` returns the game's id and slug), `GameCommandsEndpoints.cs` (`CreateGame` answers `Ok<CreatedGameViewModel>`; the "Choose a username first." 400 and the missing-body answer unchanged), `GameQueriesEndpoints.cs` (`games.MapGet("GameBySlug/{slug}", GameBySlug)`, anonymous, same body as `Game` but `gameManager.GetGameBySlug`)
- Modify: `Backend/Server/Recording/RecordingFilter.cs` (CreateGame case reads the id from the `CreatedGameViewModel` inside the result)
- Modify: `Backend/Test/Server.Test/GamesTests.cs`, `ReplayTests.cs`, `GameViewsTests.cs` if it compares with recorded views, snapshot files under `Backend/Test/Server.Test/Snapshots/`
- Modify: `Frontend/Web/src/lib/dto/interfaces.ts` (`GameBaseDto.slug: string`, `CreatedGameDto { id: string; slug: string }`), `src/lib/server/api.ts` (`gameBySlug: (slug) => \`api/GaiaProject/GameBySlug/${encodeURIComponent(slug)}\``; remove `game`), `src/lib/remote/game.remote.ts` (`getGame` replaced by `getGameBySlug`), `src/lib/remote/games.remote.ts` (`createGame` returns `CreatedGameDto`)
- Move: `Frontend/Web/src/routes/game/[id]/+page.svelte` → `src/routes/game/[slug]/+page.svelte`
- Modify: `src/routes/+layout.svelte` (route id `/game/[slug]`), `src/lib/components/games/GameCard.svelte` (`href="/game/{game.slug}"`), `src/routes/new-game/+page.svelte` (`goto(\`/game/${slug}\`)` from the command's answer), `src/lib/game-page/GamePage.svelte`, `GameFetchQueue.ts` (comments only: the page's query is `getGameBySlug`)
- Modify: `.claude/skills/api-contract/SKILL.md` section 2 ("through the `getGame` remote function" → `getGameBySlug`); `scripts/walk/common.mjs` comment on `isGameRequest` (regex still matches `getGameBySlug`)

**Interfaces:**
- Consumes: `GameManager.GetGameBySlug`, `GaiaProjectGame.Slug` (Task 1).
- Produces: `CreatedGameViewModel { string Id; string Slug }` / `CreatedGameDto`; route `GET api/GaiaProject/GameBySlug/{slug}`; remote `getGameBySlug(slug: string): RemoteQuery<GameStateDto>`; `createGame(...)` resolving `{ id, slug }`.

- [ ] **Step 1: Failing test** `SlugSurvivesMoveAndRollback` in `GamesTests`: create a game through `CreateGame` on a `SnapshotServer` with `InMemoryGameData` (as `SelectRace` does), read `{ id, slug }` from the JSON answer, assert `slug` matches `^[a-z0-9-]+-[0-9]{6}$`, post the first `SelectRace` as `(await server.GameData.GetGame(id)).ActivePlayerId` and assert `handled == true`, roll back to action 1 as the creator and assert 204, and assert after each that `GET GameBySlug/{slug}` answers 200 with `id` equal to the created id and `slug` unchanged. Run `dotnet test ./Backend/Test/Server.Test/ --filter FullyQualifiedName~SlugSurvivesMoveAndRollback` → fails. Once Step 2 makes it pass, prove it: remove `Slug = Slug` from `Clone()` and see the test fail on the slug; restore; do the same for `GetGameAtAction`'s copy; restore.
- [ ] **Step 2: Backend.** ViewModels, views, `CreateGame` answer, `GameBySlug` route, `RecordingFilter`. Update `GamesTests` where the answer is read as text (the `^[0-9a-f]{24}$` check becomes a check of `id` in the JSON; `SelectRace` and the rotation test read `id` from the JSON). The "created" snapshot keeps `bodyNotStored`. Append (at the end of the `CreateGame` test: its snapshot files are numbered, inserting earlier renumbers them) snapshots for `GameBySlug`: the created game by slug (alias the slug like the id, `bodyNotStored: NewGameView`) and an unknown slug (404).
- [ ] **Step 3: Replay.** In `ReplayTests.CompareViews` only, drop the `slug` member from the actual view before comparing (a comment says why: recorded documents predate slugs). Same in `GameViewsTests` only if it compares with views stored in a recording. Not in `JsonContract.IgnoredProperties`.
- [ ] **Step 4: Snapshots.** `UPDATE_SNAPSHOTS=1 dotnet test ./Backend/Test/Server.Test/ --configuration Release` (ends with the by-design failure), then `dotnet test ./Backend/Test/Server.Test/ --configuration Release` → all pass. Read `git diff Backend/Test/Server.Test/Snapshots`: only `"slug": null` in recorded views and game lists (`GameListsTests/*` too), the created answer's content type, and the new `GameBySlug` files.
- [ ] **Step 5: Website.** DTOs, `api.ts`, remotes, the route move, links. The route reads `page.params.slug`, loads `getGameBySlug(slug)` and the user as today, passes the query and `game` to `GamePage` with `id={game.id}`, and keys the page by the slug. `pnpm check` in `Frontend/Web` → 0 errors.
- [ ] **Step 6:** `rg -n "getGame\b|routes\.game\b|/game/\[id\]" Frontend/Web/src .claude/skills` finds nothing.
- [ ] **Step 7: Commit** `feat!: games are reached by their slug; CreateGame answers the id and the slug` with the co-author line.

### Task 3: Random game names and the new-game page

**Files:**
- Create: `Frontend/Web/src/lib/server/game-names.ts`
- Modify: `Frontend/Web/src/lib/remote/games.remote.ts` (`getRandomGameName`)
- Modify: `Frontend/Web/src/routes/new-game/+page.svelte`

**Interfaces:**
- Consumes: `createGame` resolving `{ id, slug }` (Task 2).
- Produces: `randomGameName(random?: () => number): string` in `game-names.ts`; `getRandomGameName = query(async () => { requireUser(); return randomGameName(); })`.

- [ ] **Step 1: Names.** `game-names.ts`: at least 40 adjectives, 40 nouns and 30 real star names; patterns "<Adjective> <Noun>", "<Noun> of <Star>", "<Adjective> <Star> <Noun>" (two or three words, never four; pick a pattern, then words). Star names are single words with no digits (Vega, Altair, Rigel; not "Alpha Centauri" or "Gliese 581"). Title Case, no digits. Check it with a throwaway run (Node 22.17+) in `Frontend/Web`: import the module with `node --experimental-strip-types`, draw 1000 names, and fail on any name containing a digit or not matching `^[A-Z][a-z]+( [A-Z][a-z]+| of [A-Z][a-z]+){1,2}$`; it must print ok.
- [ ] **Step 2: The query** in `games.remote.ts`, behind `requireUser()`.
- [ ] **Step 3: The page.** State: `mode: 'random' | 'own'`, `lastRandom: string | null`, `gameName`. The query is not awaited at the top level (it would hold back the page); when its `.current` changes, it sets `lastRandom`, and sets `gameName` only in random mode. The field keeps its label "Game name", loses `required` and the "Required" placeholder (placeholder while loading: "Drawing a name…"). Typing in random mode switches to own mode, on the `input` event (Playwright's `fill()`, used by the walk, fires `input` and no key events). A dice button (`aria-label="Draw another name"`, shown only in random mode) calls `getRandomGameName().refresh()`. Under the field an underlined text button: random mode "You can give it a name instead" (clears the field, focuses it, own mode); own mode "Use a random name instead" (`gameName = lastRandom ?? ''`, random mode). `canStart` no longer looks at the name. `start()` sends `gameName.trim() || lastRandom || 'Untitled game'` and goes to `/game/<slug>`.
- [ ] **Step 4:** `pnpm check` and `pnpm build` in `Frontend/Web` → 0 errors.
- [ ] **Step 5: Commit** `feat(web): the new-game page opens with a random game name` with the co-author line.

### Task 4: Scripts and a check in the running app

**Files:**
- Modify: `scripts/api-smoke.mjs`, `scripts/recording-smoke.mjs`, `scripts/realtime-smoke.mjs`, `scripts/web-smoke.mjs`, `scripts/web-play.mjs`, `scripts/walk/12-live.mjs`, `scripts/walk/13-refused.mjs` (CreateGame's answer: `.id` for API calls, `.slug` for `/game/` addresses)
- Modify: `scripts/walk/03-create.mjs` (waits for `/\/game\/[a-z0-9-]+-[0-9]{6}$/`, reads the slug from the address, gets the id from `GameBySlug` with `accessToken('p1')`, writes `game-id.txt` (id) and `game-slug.txt` (slug)); the browser steps of `09-rollback.mjs` and `12-live.mjs` (and `06-round.mjs` if it opens `/game/` with the id) go to the slug from `game-slug.txt` (add a `gameSlug()` helper next to `gameId()` in `common.mjs`)

- [ ] **Step 1:** Update the scripts. Known spots: `walk/06-round.mjs` reads `game-id.txt` itself and opens `'/game/'+gameId` (line ~120: becomes the slug; its `Game/` API call keeps the id); `walk/12-live.mjs` builds the Realtime topic `'realtime:game:'+gameId()` (keeps the id); `web-play.mjs` clicks a link to `"/game/"+gameB` (becomes the slug). Every `/game/` browser address uses a slug; every `api/GaiaProject/` call and Realtime topic uses the id.
- [ ] **Step 2:** Start the apps with the `local-dev` skill. Run `node scripts/api-smoke.mjs`, `node scripts/recording-smoke.mjs` (proves the `RecordingFilter` change: the API in Development records), `node scripts/realtime-smoke.mjs`, `node scripts/web-smoke.mjs`, `node scripts/web-play.mjs`, `pnpm walk` → all pass.
- [ ] **Step 3: Browser check** (Playwright, signed in as a walk player), each with what was seen written in the task report: the new-game page opens with a name and a dice that changes it; "You can give it a name instead" empties and focuses the field; typing then "Use a random name instead" restores the last random name; own mode with only spaces launches a game named after the last random name; the address after launch is `/game/<slug>`; a game card links to its slug; `/game/no-such-game-000000` shows the not-found page. Then, navigating client-side from `/games` to `/new-game` with `page.route(/getRandomGameName/, …)`: delay the name's answer, type a name, release it, and the field still holds the typed text; abort the answer, launch, and the game's heading reads "Untitled game". A failed check is fixed in the file that owns it (`routes/new-game/+page.svelte` or another), in its own commit with the co-author line, then the check runs again.
- [ ] **Step 4: Commit** `test: the smoke and walk scripts follow games by their slug` with the co-author line.

### Task 5: Run the `local-ci` skill on the sides the diff selects

- [ ] **Step 1:** Run the `local-ci` skill with the start commit `69a6549` as the base. Report its table.
