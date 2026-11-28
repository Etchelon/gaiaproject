# Frontend/Web

The website on SvelteKit 3 and Svelte 5 (remote functions and `await` in components, both experimental), with
`adapter-node`, Tailwind 4, Bits UI and svelte-sonner. It replaced the old Svelte app; see
`docs/superpowers/specs/2026-11-28-frontend-sveltekit-rewrite-design.md`.

## Run it

Needs the local Supabase (`pnpm supabase:start` at the repository root) and the C# API on http://localhost:5080.

```sh
pnpm install   # only versions published 14 days ago or more (`pnpm-workspace.yaml` at the repository root)
pnpm dev       # http://localhost:3000
pnpm check     # svelte-check
pnpm build     # then: PORT=3000 node --env-file=.env.local build (.env.local sets ORIGIN: the CSRF check compares with it, and the sign-in link's address is built from it, so a production site must set it to its public address)
```

From the repository root, `node scripts/web-smoke.mjs` signs in through the mail catcher and checks the server-side
sign-in, the health address and the manifest against the running site.

## Settings

Declared and validated in `src/env.ts`; the local values are in `.env.local` (public ones only, the same on every
machine). `API_BASE_URL`, the C# server's address, is known to the website's server alone: the browser never calls
the C# server.
