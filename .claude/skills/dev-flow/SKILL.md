---
name: dev-flow
description: Use at the start of every development task in this repository, before brainstorming, exploring or editing, whenever someone says brainstorm, let's build, add, implement, fix, change, migrate, refactor, or asks for a feature or a bug fix, from a one-line fix to a new feature, and again at every hand-off (spec written, plan written, implementation done, pull request open) to know which gate closes the stage.
---

# Development flow

The superpowers skills drive the work; this skill says, for each stage, which
one drives it, what this repository adds, and which gate must pass before
the next stage. A gate is a stop: the stage's artifact is presented and the
next one does not start until the named check or the named person says so.
Approval of one stage never approves the next. "The human" and "the owner"
below are whoever asked for the work in this session. Personal instructions
(a user-level CLAUDE.md, a memory) may add checks on top of this flow, never
remove a gate from it.

## Stage 0: before anything

- Every new development gets a branch of its own, cut from its **base**:
  `main`, or the branch the human names (an epic branch that collects
  several changes, say). Its pull request goes back into that base
  (Stage 4). `<type>` is the conventional commit type (`feat`, `fix`,
  `chore`, ...):
  `git fetch origin && git switch -c <type>/<short-name> origin/<base>`.
- Another session may be working in the same folder: switching its branch
  under it sends its next commits to yours. When `git status` shows changes
  you did not make, or the human says another session runs, cut the branch
  in a worktree of its own instead
  (`git worktree add <path> -b <type>/<short-name> <base>`) and work there.
- `git status --short --branch` before cutting: uncommitted work there is
  someone's, so ask before carrying it over or leaving it behind. Already on
  a branch that is neither `main` nor the base the human named: ask whether
  the task belongs on it or on a new one.
- Never commit to, push to or merge into `main`: it is the branch the
  hosted website is built from (Vercel), and the owner alone decides what
  reaches it.
- Record `git rev-parse HEAD` right after cutting the branch as the task's
  **start commit**. Gate 3 and `local-ci` measure the task from it.
- Push (`git push -u origin <branch>`) when the human asks or Stage 4 opens
  the pull request. The `CI` workflow runs only on pull requests to `main`
  and pushes to it, so a push of the branch, or a pull request into another
  base, proves nothing by itself.
- The repository has no CLAUDE.md. Its working rules are these skills:
  `local-dev` (running the apps), `local-ci` (the checks), `api-contract`
  (what the two sides and the database must agree on).

## Stage 1: understand and design

**Drives:** superpowers:brainstorming. It classifies the task: spike,
bounded, or architectural, and says so out loud.

**Adds:**
- In this repository a change is architectural when it changes the database
  (a Supabase table, column or policy, or a C# model mapped to a table),
  adds or changes an API route, a ViewModel or a Realtime channel or event, or
  changes source on both sides (`Backend/` and `Frontend/Web/`):
  those need the data decisions a spec records and the backend-then-frontend
  order a plan gives. Bounded is a change inside one side with none of those.
- Specs go in `docs/superpowers/specs/`, plans in `docs/superpowers/plans/`.
- The website is `Frontend/Web` (SvelteKit, pnpm). The old Svelte app and the React app are deleted; the two GitHub workflows that deployed the old apps to Azure are deleted too; the `CI` workflow only checks (see `local-ci`).

**Gate 1:**
- Spike: the human approves the question and the probe.
- Bounded: the human approves the short design in chat.
- Architectural: the spec is written and committed, then reviewed by a fresh
  subagent with the Gate 1 prompt of `references/review-prompts.md`, the
  findings verified and folded in, then the human reviews the spec,
  thoroughly: this is the human's review of the design, since the human
  does not review the plan (Gate 2). Only then does planning start.

## Stage 2: plan (architectural only)

**Drives:** superpowers:writing-plans.

**Adds**, inside the plan:
- Every task that touches an API route, a ViewModel, a Realtime channel or event, a C#
  model mapped to a table or the Supabase schema carries the line: "Follow
  the `api-contract` skill: both sides of the contract in this task's
  commit."
- The last task is always "Run the `local-ci` skill on the sides the diff
  selects", never a hand-written check list.
- Each task's own verification is the side's narrow command
  (`dotnet build ./Backend/Server/`, one test class with
  `dotnet test --filter`, `pnpm check` in `Frontend/Web`), not the whole run: that is the
  last task's job. A command listed under "Known red" in `local-ci` proves
  a task only by showing no failure beyond the listed one.
- Every task commits to the task's branch (Stage 0), and every commit message in the
  plan ends with the `Co-Authored-By:` line for the Claude model in use, the
  one the session's attribution notice gives; never a model name copied from
  an older plan.

**Gate 2:** the plan is reviewed by a fresh subagent with the Gate 2 prompt,
findings verified and folded in, then subagent-driven development starts at
once, in the same turn. The human does not review the plan unless they
explicitly asked to: their thorough review is on the spec (Gate 1), not the
plan. No message asks for approval. A short note says the plan is written and
execution is starting, flags every task that needs the human (a step in the
Supabase dashboard, a secret, a login by emailed link, manual QA) and says
which other tasks run without it.

The execution method is not a question in this repository: it is always
superpowers:subagent-driven-development. This overrides the "Execution
Handoff" at the end of superpowers:writing-plans, since repository
instructions take precedence over a skill. Never ask "subagent-driven or
inline/native?", never offer superpowers:executing-plans, never wait for an
answer before starting.

## Stage 3: implement

**Drives:** superpowers:subagent-driven-development, for every plan, with no
exception; superpowers:executing-plans is not used here. A bounded change
skips the plan and is implemented directly.

**Adds:**
- superpowers:test-driven-development applies where a test project covers
  the code: the game rules in `Backend/Libraries/Engine` have
  `Backend/Test/Engine.Test` (xunit). The server is covered by `Backend/Test/Server.Test`, which replays
  recorded games, compares what the routes answer with stored snapshots and
  does not cover live updates (the database announces them; `scripts/realtime-smoke.mjs` checks that). The Core library and
  the website have no unit tests: there the proof is `pnpm check` and `pnpm build` plus the
  running site (`local-dev`): `node scripts/web-smoke.mjs`, `node scripts/web-play.mjs` and the walk (`pnpm walk`) play it in real browsers.
- The base game's rules also have `Backend/Test/Rules.Test`: one test per
  row of its `CHECKLIST.md` (trait `Rule=<Id>`), expected values from the
  rulebook and the FAQ, never from the engine. A new rule test goes in the
  folder of its rulebook chapter, with its checklist row. A test the engine
  fails carries `Status=KnownBug` and a `KNOWN-BUGS.md` row; CI skips those,
  so after an engine fix run `pnpm rules:coverage` (it lists known-bug tests
  that now pass). To retire a fixed bug: drop the `Status=KnownBug` trait,
  flip the row to `tested`, remove the `KNOWN-BUGS.md` row and any
  `known bug` rows of `COVERAGE-EXCEPTIONS.md` naming it, and run
  `pnpm rules:coverage` until it exits 0.
- An implementer that touches an API route, a ViewModel, a Realtime channel or event, a
  table model or the schema invokes `api-contract`.
- Nobody runs `local-ci` between tasks. A task that needs the human waits
  for them; the tasks that do not depend on it run on without it.

**Gate 3:** a review of the task's commits by a fresh subagent, using the
superpowers:requesting-code-review template plus the repository block of
`references/review-prompts.md`, with Base = the start commit of Stage 0
(never `origin/main` when the branch was cut from another base: that range
holds the base's own work too). In
subagent-driven development this is its final review, dispatched with that
block added; on the bounded path it is dispatched explicitly. Findings
verified and folded in, then `local-ci` on every side the diff selects (the
plan's last task counts when nothing changed since). Then stop and report:
what changed, the `local-ci` table, what was checked in the running app and
what was not.

## Stage 4: pull request (one per branch)

After Gate 3, when the human asks for the pull request.

**Drives:** superpowers:finishing-a-development-branch, after the
`update-branch` skill. Its "run the full test suite" step is the `local-ci`
run on this same HEAD. The answer to its menu is always "push and create a
pull request", never a local merge.

**Adds:**
- Always a **draft**, into the branch's base (Stage 0):
  `gh pr create --draft --base <base>`.
- A pull request into `main` runs the `CI` workflow (jobs `Frontend` and `Backend`), and once Vercel is connected to the repository, it builds a preview of `Frontend/Web`. One into another base runs neither: the `local-ci` run of Gate 3 is its only check.
- Title in conventional commit form. Body ends with
  `🤖 Generated with [Claude Code](https://claude.com/claude-code)`.
- Copilot is never requested (`--reviewer` or otherwise).
- `main`'s protection asks for one approving review, signed commits and the
  two status checks of `CI`'s jobs, `Frontend` and `Backend`.

**Gate 4:** stop. The owner does manual QA on the draft, decides when it is
ready and merges. Merging into `main` deploys to production.

## Stage 5: reviews

**Drives:** `handle-code-review` (`.claude/skills/handle-code-review/`),
when the owner asks, for every review that lands, human or bot. Its verify
step is `local-ci`.

**Gate 5:** the owner merges. Claude never merges, never marks ready without
being asked, never pushes to `main`.

## Quick reference

| Stage | Drives | Repo adds | Gate |
|---|---|---|---|
| 0 | git | a branch per development, cut from `main` (or the base the human names), start commit recorded, never `main` | none |
| 1 | brainstorming | what is architectural here, spec home | human approval; architectural: subagent spec review first |
| 2 | writing-plans | api-contract line, local-ci last task, narrow per-task checks, co-author | subagent plan review, then SDD starts; no human plan review unless asked |
| 3 | subagent-driven-development, always | api-contract inside tasks, TDD only for Engine | subagent review from the start commit, local-ci, report |
| 4 | finishing-a-development-branch | per branch, when asked: update-branch, draft PR into the branch's base | owner QA, owner merges |
| 5 | handle-code-review | verify = local-ci | owner merges |

## Red flags

| Thought | Reality |
|---|---|
| "I'll just commit this on the branch I'm on" | Every new development gets its own branch, cut from `main` or the base the human names. |
| "I'll squash these wip commits before going on" | Rewriting history only risks losing work, and a pushed branch then needs a force push. Leave the commits as they are. |
| "It's one column, so it's bounded" | A column changes the generated types, the C# model and who may read it. That is architectural here, however small. |
| "The spec is short, the subagent review is overkill" | Short specs hide the most assumptions. The review costs one subagent; a wrong table costs a migration. |
| "I reviewed the diff myself, that counts as Gate 3" | The author's review comes first and does not replace the fresh reviewer. Both happen. |
| "writing-plans tells me to ask which execution approach" | Not in this repository: dev-flow overrides it. Subagent-driven, always; start it, don't ask. |
| "The plan is written, I'll wait for the human to approve it" | No human plan review unless they asked for one; their review was the spec. Start SDD in the same turn. |
| "local-ci after each task, to be safe" | It proves nothing mid-plan. The last task runs it once. |
| "It builds, so it works" | Nothing unit-tests the Core library or the website, and the Server's test only replays recorded games and compares snapshots. Start them with `local-dev` and look, or say it was not checked. |
| "The work is done, I'll open the pull request" | Gate 3 first, then the pull request when the human asks: a draft, into the branch's base. One into `main` deploys a preview on opening and production on merge. |
