# Review prompts for the dev-flow gates

Every gate reviewer is a fresh `general-purpose` subagent on the `opus` model,
dispatched with `Agent`, read-only, with no memory of the authoring session.
It gets the prompt below with the placeholders filled, nothing else from the
conversation. The reviewer reports; the author verifies each finding before
acting on it (superpowers:receiving-code-review): a finding is folded in
when it is right, answered when it is wrong, brought to the human when it is
a judgment call. At Gate 2 a judgment call does not hold back execution: the
author takes the reading closest to the spec, says so in the note that starts
subagent-driven development, and goes on.

## Gate 1: spec review

```
You review a design spec before any plan or code exists. Repository:
<repo path>, branch <branch>. Read the spec at <spec path>, the skills
.claude/skills/dev-flow/SKILL.md and .claude/skills/api-contract/SKILL.md,
and the code the spec touches. Read-only: change no file. Do all of the
review yourself, never dispatch a subagent.

Report, most severe first, each with file:line of the spec or the code and a
concrete rewrite:
1. Contradictions with the code as it is (a name, a flow, a table, a route
   or an [Authorize] rule the spec assumes wrongly).
2. Contradictions with the api-contract skill: a side of a contract the spec
   changes without naming the other side.
3. Requirements that can be read two ways.
4. Missing pieces a plan would have to invent: error paths, the empty and
   the not-found case, who is allowed (each endpoint's authorization and Supabase
   row level security), what the app shows while waiting.
5. Scope: anything in the spec that the stated goal does not need, and
   anything the goal needs that the spec leaves out.
End with what you verified and found correct.
```

## Gate 2: plan review

```
You review an implementation plan before it is executed by fresh subagents,
one per task, that see only their task. Repository: <repo path>, branch
<branch>. Read the plan at <plan path>, its spec at <spec path>, the skills
.claude/skills/dev-flow/SKILL.md, .claude/skills/api-contract/SKILL.md and
.claude/skills/local-ci/SKILL.md, and the code the tasks touch. Read-only:
change no file. Do all of the review yourself, never dispatch a subagent.

Report, most severe first, each with the task number and a concrete fix:
1. A task that cannot be done as written: a file, symbol or command that
   does not exist, a step that depends on a later task.
2. A step whose verification does not prove the step (a test that passes
   without the change, a command that exits 0 on failure, a build offered as
   proof of behaviour).
3. Spec requirements no task implements, and tasks the spec does not need.
4. Repo rules the plan skips: a task touching an API route, a ViewModel, a
   Realtime channel or event, a C# model mapped to a table or the Supabase schema without
   the `api-contract` line; a last task other than running `local-ci`; a
   commit message without the co-author line; a task that commits outside
   the branch of `dev-flow`'s Stage 0 or touches `main`.
5. Anything a subagent seeing only its task would misunderstand.
End with what you verified and found correct.
```

## Gate 3: review of the task's commits

Use the template of superpowers:requesting-code-review
(`code-reviewer.md`), with **Base** = the start commit recorded at Stage 0
of `dev-flow` (`origin/main` would hand the reviewer the base's own work
too, when the branch was cut from another base),
and append this block to "What to Check":

```
**This repository:**
- Nothing generates or checks the contract between the two sides. When an
  API route, a ViewModel, an enum the app reads or a Realtime channel or event changed:
  the matching change in Frontend/Web/src/lib/dto/ and in the website's
  server-only API module and remote functions (Frontend/Web/src/lib/server/api.ts, src/lib/remote/) is in this range, with the same names, casing and enum order
  (`api-contract` skill).
- When the Supabase schema changed: Frontend/Web/src/lib/supabase/db.ts
  is regenerated in this range, never edited by hand, and every C# model
  with [Table]/[Column] attributes matches the column names.
- No secret in a committed file: the local Supabase stack's fixed keys may
  sit in appsettings.Development.json and Frontend/Web/.env.local; a hosted project's
  secret (service-role) key never appears in any committed file.
- Every commit carries the co-author line.
- No `[Fact(Skip = ...)]`, TODO placeholder, stub that returns a made-up
  value, or commented-out registration left behind by this range.
- For a rejected finding of an earlier gate, the reason still holds.
```
