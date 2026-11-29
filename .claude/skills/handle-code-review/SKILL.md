---
name: handle-code-review
description: Systematically process every comment on a pull request — triage, fix what's valid, commit, run the same checks CI runs, push, then reply to every comment with either a dismissal reason or the fix SHA and resolve the thread. Use this skill whenever the user says to "handle the code review", "check the CR", "address review comments", "process Copilot's review", "go through the review", "respond to the reviewer", or any variation of working through PR feedback — regardless of reviewer (human, Copilot, CodeRabbit, etc.). Also use it when the user references a specific review bot by name or points at a PR and says "deal with this".
---

# Handle a Code Review

Process every comment on the current PR: triage, fix, commit, verify, push, reply, resolve. Leave nothing unanswered.

## Core stance

Reviewers — especially bots like Copilot or CodeRabbit — sometimes flag non-issues, and sometimes catch things the implementer missed. Their value is an outside perspective, not an infallible one. Read every comment on its merits. Don't rubber-stamp, don't reflexively defer. Disagree when the code is right; fix when the code is wrong; ask the user when it's a judgment call.

## Default tooling — use `gh` CLI

All GitHub interactions in this skill go through the `gh` CLI (`gh pr view`, `gh api ...`, `gh api graphql ...`). Do not use the web UI, do not scrape HTML, do not shell out to `curl` against the GitHub REST API, and do not reach for an MCP GitHub server unless `gh` itself is unavailable or the user explicitly asks for something else.

Reasons:
- `gh` is already authenticated to the right account for this machine — other paths may authenticate as a different user or not at all.
- `gh api` gives you both REST and GraphQL in one consistent tool, including auto-pagination via `--paginate`.
- Commands are reproducible and pasteable — the user can re-run anything you show them.

If `gh` returns an auth error, surface it to the user (they may need to run `gh auth login`) rather than silently switching tools.

## Phase 1 — Discover

1. Detect the PR from the current branch:
   ```
   gh pr view --json number,headRefName,baseRefName,url,headRepositoryOwner,headRepository
   ```
   If no PR is associated with the branch, stop and tell the user.

2. Fetch every review artifact the PR has:
   - Inline review comments (file-and-line): `gh api repos/{owner}/{repo}/pulls/{num}/comments --paginate`
   - Review summaries (top-level Approve / Request-changes bodies): `gh api repos/{owner}/{repo}/pulls/{num}/reviews --paginate`
   - PR-level conversation: `gh api repos/{owner}/{repo}/issues/{num}/comments --paginate`

3. Fetch thread IDs via GraphQL so you can resolve threads later. See `references/github-api.md` for the exact query — REST doesn't expose thread IDs.

4. Narrow to the set you actually need to respond to. Drop:
   - Replies you (or the PR author) already posted (check `user.login` and `in_reply_to_id`)
   - Threads already marked `isResolved`
   - Pure approvals with no actionable body
   - Automated status comments from CI/deployment bots

## Phase 2 — Triage

For each remaining comment, decide: **valid**, **invalid**, or **ambiguous**.

- **Valid** — the comment identifies a real issue. Apply the fix.
- **Invalid** — the comment is wrong. The reviewer misread the code, the bot hallucinated, the suggestion would regress behavior, or the "issue" is a deliberate choice documented elsewhere. Dismiss with a reason.
- **Ambiguous** — a judgment call: style preference, scope question, tradeoff with no clearly better answer. Don't decide alone. Ask the user.

Before touching code, present the triage to the user. Group comments by decision with one-line summaries and short rationale — especially for the ones you're planning to dismiss. The user may flip your call on a few of them. That's expected and cheap; a bad fix or a wrongly-dismissed real bug is expensive.

## Phase 3 — Fix

Apply code changes for the valid bucket. Keep each fix scoped to what the comment is actually about — resist the urge to pile on unrelated refactors while you're in there. If a comment points at a symptom of a deeper bug, fix the root cause, but surface that decision to the user so they know the scope grew.

If applying a fix makes another comment moot (e.g., a structural change obsoletes a nitpick elsewhere), note it — that comment becomes a dismiss with reason "resolved by the broader fix in <file>".

## Phase 4 — Commit

Make one bundled commit for all fixes, locally, before verifying: the `local-ci` skill refuses a dirty tree. Commit on the pull request's own branch (`develop/upgrade` for the migration's pull request), never on a new one. Commit message should describe the change in the code, not the review mechanics. Prefer "fix race in token refresh" over "address Copilot feedback". Follow the project's commit conventions (check recent `git log -3`, which shows the trailers too) and end with the co-author line the session's attribution gives.

## Phase 5 — Verify locally

Run the `local-ci` skill (`.claude/skills/local-ci/`) with the pull request's base as its base: it runs what the `CI` workflow runs plus the tests that need a local Supabase, on the sides the diff selects. Don't skip checks because they're slow.

Do not push until every check is `pass` or `fail (known)`, as `local-ci` defines it. If a check fails, fix the root cause in a further commit. Don't disable the check, don't add `--no-verify`, don't push with a "will fix in follow-up" — hooks and checks exist for a reason, and bypassing them creates the exact kind of issue future reviews will catch.

## Phase 6 — Push

Push to the PR branch. Then capture the new commit SHA — you'll need it for replies:
```
git rev-parse HEAD
```

## Phase 7 — Reply and resolve

For every comment you triaged, post a reply and resolve the thread. This is the step that closes the loop for the reviewer.

**Fixed comments** — reply with the commit SHA (short form is fine):
> Fixed in `abc1234`.

Add a sentence of context if the fix isn't self-explanatory from the diff.

**Dismissed comments** — reply with a respectful, specific reason:
> Deferring this — `foo` is already non-null by the time we reach this branch (see the guard on line 42), so the additional check would be dead code.

Don't write "working as intended" with no explanation. The reviewer (especially if it's a human) deserves to know *why* you disagreed. A bot doesn't care, but a future reader of the PR does.

Use the right endpoint:
- Inline review comments → reply via `/pulls/{num}/comments/{comment_id}/replies` (preserves threading)
- PR-level (issue) comments → post via `/issues/{num}/comments`
- Review summary bodies → respond in the PR-level conversation; there's no per-summary reply endpoint

After replying, resolve each inline thread via the GraphQL `resolveReviewThread` mutation. PR-level comments don't have threads to resolve — the reply itself closes the loop. See `references/github-api.md` for exact calls.

## Phase 8 — Report

Summarize for the user in a few lines:
- Total comments processed
- Count fixed / dismissed / deferred to user
- The commit SHA and the PR URL

Call out anything surprising: a bot that made the same mistake three times, a pattern of comments that suggests a broader refactor is warranted, a disagreement the user might want to revisit.

## Edge cases

- **No PR on the branch.** Stop and tell the user. Don't guess. While the migration runs there is usually none: work lands on `develop/upgrade` without a pull request, and the only one is the migration's own, opened at Stage 4 of `dev-flow`.
- **Many comments (20+).** Ask the user whether to triage everything up front, or to batch it (e.g., file-by-file).
- **Comments on stale commits.** GitHub marks these "outdated" — usually the underlying issue either got fixed by unrelated changes or still stands. Check the current code before deciding; don't blindly dismiss as stale.
- **GitHub "suggested change" blocks.** Apply these via normal file edits — don't try to commit the suggestion through the web UI since you're not in a browser.
- **The PR isn't yours.** You're still processing comments on behalf of whoever is. Don't impersonate; the replies go under the authenticated `gh` user. If that's wrong for the situation, surface it to the user first.
- **CI checks diverge from local ones.** The `CI` workflow (jobs `Frontend` and `Backend`) runs on the pull request to `main`, and Vercel builds a preview; read their state with `gh pr checks`. `main`'s protection may still ask for the old Azure checks (`GitHub - Publish Backend`, `GitHub - Publish Frontend`) that nothing produces, until the owner switches it to `CI`'s jobs. Run `local-ci`, note what it does not cover, and let the user decide whether to wait on CI before you reply.
