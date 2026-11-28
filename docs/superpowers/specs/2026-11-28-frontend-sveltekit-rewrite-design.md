# The website, rewritten on SvelteKit

Date: 2026-11-28. Branch: `develop/upgrade`. The owner's website wishlist,
after the backend roadmap. Written, planned and built without the owner's
review, on their instruction of 2026-11-28: "when we're done deciding
everything, I want you to do everything autonomously (including the spec),
because it's a rather mechanical job … try to minimize checks between steps
to keep token consumption at a minimum". The decisions taken on their
behalf are listed at the end.

## What the owner asked for (their words)

"an installable PWA (no offline mode for obvious reasons) which uses
SvelteKit in the most idiomatic way possible, according to its latest and
greatest features (remote functions, async Svelte 5 constructs), with SSR
where it makes sense. Latest packages everywhere (with a 14 days age gating
on NPM dependencies, to parry the worst supply chain attacks), bundle size
minimized, remove unnecessary dependencies like lodash nowadays. Fix known
page faults. Kill the old React app. Kill Auth0." For the look: "a small
component kit" in place of Ionic.

## Facts this design rests on

`docs/superpowers/specs/2026-11-28-frontend-facts.md` is a brief of the
current documentation (versions, APIs, sources), researched on the day. It
is binding for names, versions and configuration; where a builder's memory
of Svelte or SvelteKit disagrees with it, the brief and the linked
documentation win (the framework is newer than what models remember). The
points that shape the design:

- SvelteKit 3.4, Svelte 5.59, Vite 8, Tailwind 4, Node 22.17 or newer.
  Kit 3 has no `svelte.config.js`, `#lib` instead of `$lib`,
  `$app/state` instead of `$app/stores`, environment variables in
  `src/env.ts`.
- Remote functions and `await` in components are still **experimental**
  (two flags). The owner asked for them by name; they are used, and their
  use is kept behind a thin layer of our own files so a change of their API
  touches few places.
- TypeScript stays on 6.x: SvelteKit 3 does not accept 7 yet. This is the
  one stated exception to "latest everywhere".
- Supabase's server-side sign-in: `@supabase/ssr`, cookies, `getClaims()`,
  the publishable key, and a magic link that carries a `token_hash`
  verified by a route of ours (a link opened in another browser than the
  one that asked for it then still works).
- pnpm enforces a minimum release age strictly (`minimumReleaseAge`, in
  minutes) and checks the lock file too.
- A manifest with 192 and 512 pixel icons over HTTPS makes a site
  installable; SvelteKit's own service-worker support is enough.
- Bits UI (headless, Svelte 5, server-renderable) plus svelte-sonner for
  toasts is the small kit.

## Goal

A new website in `Frontend/Web` that does everything the current one does
for a player, built as the wishlist says; then the current website
(`Frontend/ProjectSvelte`, with its Android and iOS folders and Auth0) and
the old React app (`Frontend/Portal`) are deleted.

## Non-goals

- No redesign: today's layout, colours and assets, as close as a different
  component kit allows.
- No offline mode, no push notifications, no notifications feature (still
  off on the server).
- No change to the C# server, its routes or the database, except what a
  game-flow fault of stage 6 strictly needs (and then only after stopping,
  see there).
- No hosting, no container for the website, no GitHub workflow change (the
  two Azure workflows are the owner's, with "go live").
- No translation, no new feature.

## Anti-goals

- A player's hidden information reaching a browser it should not: every
  read goes through the C# server with the caller's own token, as today.
- A page that silently stops updating (the rules won in backend step 5 are
  carried over, not re-discovered).
- "Idiomatic" used as licence to add machinery: no state library, no data
  library, no CSS-in-JS, no utility belt.

## Approaches

1. **A new app beside the old one, moved over stage by stage, the old one
   deleted at the end (chosen).** The old site keeps working until the new
   one passes the same two-browser play script; any stage can be the last
   one of a session and leave the repository working.
2. **Upgrade in place** (Svelte 3 → 4 → 5 with the migration tools, then
   SvelteKit). Keeps history per file, but the migrated code is Svelte 3
   thinking in Svelte 5 syntax (stores, a hash router, client-only data),
   the opposite of "most idiomatic", and the site is broken for most of it.
3. **One big-bang rewrite in place.** Nothing works until everything does.

## Design

### 1. Shape

- `Frontend/Web`: SvelteKit 3 with `adapter-node`, Svelte 5 in runes
  mode, TypeScript 6 strict, Tailwind 4, Bits UI, svelte-sonner. Both
  experimental flags on.
- **The browser talks to the website's own server only** (and to Supabase
  for sign-in and live updates). The website's server talks to the C#
  server. The C# server's address is a private setting of the website's
  server (`API_BASE_URL`); the browser never learns it.
- Settings in `src/env.ts`: public `PUBLIC_SUPABASE_URL`,
  `PUBLIC_SUPABASE_PUBLISHABLE_KEY`; private `API_BASE_URL`. Local values
  in an uncommitted-secret-free `.env` (the local stack's public values
  only). `GET /healthz` answers `ok`.

### 2. Data: remote functions

- Every read is a `query`, every write a `command` or a `form`, in
  `*.remote.ts` files grouped by area (games, game, users, profile).
  Arguments are validated with a Standard Schema validator (valibot).
- One server-only module calls the C# server: it takes the request's
  validated access token, sends it as a bearer token, maps a 401, 403 and
  404 from the C# server to SvelteKit's `error()`/`redirect()`, and is the
  only place that knows the C# routes. **Every remote function checks the
  signed-in user itself** (a guard in `hooks` does not cover remote
  functions).
- The types of what the C# server answers (`src/dto` today) move over as
  they are; the `api-contract` skill keeps applying to them.
- Pages read their data with `await` on queries in components and
  `$derived`; mutations refresh the queries they change (single-flight
  where the documentation offers it). No `load` function unless a page
  needs something only a load can do (a redirect before render), and no
  `+server` endpoints except `/healthz` and the sign-in callback.
- A `<svelte:boundary>` with a pending snippet is placed around slow parts,
  never around a page's main content (the server would then render only
  the placeholder).

### 3. Sign-in

- `hooks.server.ts` builds the Supabase server client from the request's
  cookies and puts the verified user (`getClaims()`) in `locals`.
- Sign-in page: an email form (a `form` remote function) asks Supabase for
  a magic link. The local email template (`supabase/templates/`, declared
  in `supabase/config.jsonc`) sends a link to `/auth/confirm` with the
  `token_hash`; that route verifies it, sets the cookies and redirects.
  Sign-out is a form.
- The profile (username, names, avatar) is read and saved through the
  website's server with the user's own Supabase rights (row level security
  as today); the "first login: choose a username" flow is kept.
- Pages that need a signed-in user redirect to the sign-in page on the
  server. Being thrown to "unauthorized" because a token could not be read
  for a moment (a known fault) cannot happen: the server refreshes the
  session; a failed call shows an error in place and can be retried.

### 4. Pages

Same pages and addresses as today, as real paths instead of `#/` ones
(`/`, `/login`, `/profile`, `/games`, `/new-game`, `/game/[id]`,
`/unauthorized`, and the not-found page): home, the user's games and all
games (the infinite list becomes "load more" on a paged query), new game,
profile, the game page. All are rendered on the server first. The game
page's first paint is the server-rendered board for the viewer; its
interaction starts when the page's code arrives.

### 5. The game page

- **Rendering** (`game-board`, logs, turn order, status bar, the desktop
  and mobile layouts): components ported one for one, props and snippets
  instead of stores and slots, `$derived` instead of selector functions.
- **Workflows** (the step-by-step building of a move, 30 files on rxjs
  subjects): ported to plain classes holding `$state`, same states and
  transitions, no rxjs.
- **Live updates**: the browser's Supabase client (session in cookies; it
  gives Realtime the token itself) joins the private channel `game:<id>`
  with presence, exactly by the rules of
  `2026-11-28-backend-step5-realtime-design.md`, section 3: the channel is
  re-made by us after an error (1, 2, 5, then every 10 seconds), a failed
  session read is not "signed out", nothing survives leaving the page, a
  tab switch does not re-fetch. "Fetch the game" there means: refresh the
  game query; an equal view does not disturb a half-built move; the
  player's own action refreshes it too, so the mover never depends on the
  channel.
- **Dialogs, menus, radio groups, tabs, the side menu**: Bits UI
  primitives styled with Tailwind; toasts: svelte-sonner.

### 6. Installable, online only

- `manifest.webmanifest` (name, short name, start URL, standalone display,
  theme and background colours, icons 192 and 512, one maskable), the
  matching `<meta>` and Apple touch icon, made from `AppIcons.zip`.
- `src/service-worker`: present (some browsers want one before they offer
  to install) and deliberately minimal: it caches nothing that changes and
  never answers a page or a data request from a cache. With the network
  gone, the site says so plainly instead of pretending.

### 7. Packages

- pnpm for the whole repository (one workspace: the root's tools and
  `Frontend/Web`), with a minimum release age of 14 days, strict
  (`minimumReleaseAge: 20160`, `minimumReleaseAgeStrict: true`,
  `minimumReleaseAgeIgnoreMissingTime: false`). "Latest" means the newest
  version at least 14 days old. `package-lock.json` files go when their
  last user goes.
- Not carried over: lodash (the platform's own array and object functions),
  luxon (`Intl.DateTimeFormat` and `Intl.RelativeTimeFormat`), rxjs,
  Ionic and ionicons (icons become inline SVG components of the few used),
  Capacitor, Auth0, svelte-spa-router, sass (Tailwind 4 and plain CSS), the
  Rollup plugins.
- A dependency is added only when it replaces more code than it brings.
  The expected list: `@sveltejs/kit`, `@sveltejs/adapter-node`, `svelte`,
  `vite`, `@sveltejs/vite-plugin-svelte`, `typescript`, `svelte-check`,
  `tailwindcss` and its Vite plugin, `bits-ui`, `svelte-sonner`,
  `valibot`, `@supabase/supabase-js`, `@supabase/ssr`. Anything beyond it
  is named, with its reason, in the stage's report.

### 8. Size

- The built client code is measured at the end of each stage that adds
  pages (per route, compressed) and reported; the game page's code loads
  only on the game page.
- The images under `public/assets` (49 MB today) are converted to a
  modern format at sensible sizes where that loses nothing visible; the
  font is served as woff2.

### 9. Known faults

Fixed by construction or explicitly: the invisible layer over the second
player's "sort incomes" box; the ripple error (gone with Ionic); the
notification timer that multiplies at every return to the tab; the throw to
"unauthorized" during a sign-in hiccup. Last, the two game-flow faults: a
terraform action or booster the player cannot pay for leaves them stuck,
and colonize offers planets the player cannot afford. If either needs a
change of the game rules on the C# server, the builder stops and reports
instead.

### 10. Proof

There are no unit tests of the website today and this job does not build a
test suite; its proofs are:

- `svelte-check` with 0 errors and a clean build, at every stage;
- for the foundation: a script that signs in through the local mail
  catcher and finds the user's name in the server-rendered HTML;
- **the two-browser play script (`pnpm walk`), ported to the new site with
  all its 12 steps and 7 live-update checks, and one whole game
  (`walk:full`)**: the same script that proved the backend steps;
- the backend's own checks untouched and passing (`Engine.Test`,
  `Server.Test`, `api-smoke`, `realtime-smoke`);
- one review of the whole job by a fresh reviewer at the end.

## Stages (each leaves the repository working)

1. Foundation: the project, the package rules, sign-in, the shell, the
   home, sign-in and profile pages, the installable shell.
2. Lists and new game.
3. The game page, read-only and live.
4. The game page, interactive: workflows, dialogs, actions, rollback,
   notes.
5. Switch-over: the play script on the new site; the old site, the React
   app, Auth0, Capacitor, the old lock files deleted; skills and README.
6. The known faults.
7. Size, images, a last pass over versions, and the standard checks.

## Decisions taken for the owner (reversible; say the word)

- **Experimental features are used** as asked; their API may still change
  under us with a SvelteKit update.
- **The Android and iOS folders are deleted** with the old site (the
  question was asked and the owner went away before answering; the
  assumption had been stated and not contradicted). They stay in git
  history.
- **The two game-flow faults are in scope**, last, with the stop rule.
- **Started at once**, at 86% of the week's usage: the job may stop
  between stages and continue in a later session.
- **The browser no longer calls the C# server.** Its "allowed website
  addresses" setting stays required and becomes a formality; removing it is
  a backend change left for "go live".
- **pnpm replaces npm** in the repository.
- **Real paths replace `#/` addresses**: static hosting (GitHub Pages) is
  no longer possible; the website needs a host that runs Node.
- **No per-stage reviews and no review of this document or the plan**, on
  the owner's instruction; one review at the end.
- **TypeScript 6, not 7.**
- **"Load more" replaces the infinite scroll** on the games list.
