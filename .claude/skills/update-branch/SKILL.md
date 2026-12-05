---
name: update-branch
description: Use when a branch of this repository has to catch up with main (or another base) — someone says merge main in, rebase onto main, update or sync the branch, the branch is behind, the pull request has conflicts or is out of date, or dev-flow's Stage 4 reaches its update step. Picks the base and the method, resolves the conflicts, checks signatures, runs local-ci and pushes.
---

# Update a branch from its base

Bring the current branch up to date with the branch it grew from, resolve the
conflicts, prove nothing was lost, run `local-ci`, then push. Ask the user only
when a choice is genuinely theirs: everything else here has a default.

## 1. Check the starting point

Read the live state, never a note or an earlier message.

```bash
git status --short --branch
git fetch origin
gh pr view --json number,state,isDraft,baseRefName,headRefName,url   # no PR is fine
```

- **Uncommitted changes**, anything in `git status --short`, untracked (`??`)
  files included, apart from `.omc/` (tool state, never committed; `local-ci`
  applies the same rule): stop and ask whether to commit
  them or leave the update for later. Never `git stash`: the stash stack is
  shared with every worktree and other sessions, so a pop can grab someone
  else's work.
- **A rebase or merge already in progress** (`git status` says so): ask whether
  to finish or abort it. It may be another session's.
- **On `main`:** stop. It is updated by pull requests only, and every push to
  it deploys.
- **The pull request is merged or closed:** say so and ask before going on.
- **The remote branch has commits this one lacks**
  (`git rev-list --count HEAD..origin/<branch>` is not 0): stop and ask.
  Another machine or session pushed them.

Record where things stand, for the checks of step 5 and the push of step 6:

```bash
git rev-parse HEAD                       # old head
git rev-parse origin/<branch>            # old remote head, when the branch was pushed
git merge-base <base> HEAD               # old merge base, once step 2 picked the base
```

## 2. Pick the base

In this order, and say which one was used and why:

1. The base the user named.
2. The pull request's `baseRefName`, as `origin/<baseRefName>`.
3. `origin/main`: every branch is cut from it unless the human named
   another base (`dev-flow`, Stage 0). When `git log --oneline origin/main..HEAD`
   shows commits that are not this branch's own, it was cut from another
   base: ask which one.

Always the remote ref (`origin/main`), never the local `main`, which is only
as fresh as the last time someone pulled it.

When `git merge-base --is-ancestor <base> HEAD` succeeds, the branch is already
up to date: say so and stop. There is nothing to push.

## 3. Pick the method

- **A branch that was pushed, or one that already has merge commits**
  (`git log --merges --oneline <base>..HEAD`): **merge.** A merge never needs
  a force push, and it leaves every existing commit and signature as it is.
  The merge commit's message ends with the `Co-Authored-By:` line the
  session's attribution gives:
  `git merge <base> -m "Merge <base> into <branch>" -m "Co-Authored-By: ..."`.
  After a conflict, `git commit --no-edit --cleanup=strip` keeps that message
  and drops the `# Conflicts:` lines git adds below the co-author line.
- **Any other branch:** ask: there is no habit to follow yet.
- **Commits by someone other than the user**
  (`git log --format='%ae' <base>..HEAD | sort -u` shows an email other than
  `git config user.email`): never rebase without asking.

A method the user names wins. A rebase rewrites every commit of the branch
and then needs a force push: say so once and go ahead only on a yes.

## 4. Resolve the conflicts

The goal is a result that keeps **both** intents: what the base changed and
what the branch meant to do. Before editing a conflicted file, learn both:

```bash
git log --oneline <merge-base>..<base> -- <file>    # what the base did to it, then git show those
git log --oneline <merge-base>..HEAD -- <file>      # what the branch did to it
```

**The rebase trap:** during a merge, "ours" is the branch and "theirs" is the
base. During a rebase it is the other way round. Check which before any
`--ours`/`--theirs`.

Never resolve by blanket strategy (`-X ours`, `-X theirs`,
`git checkout --theirs .`): it silently drops one side's changes in every hunk,
conflicted or not.

Files with a rule of their own:

| File | Do |
|---|---|
| `pnpm-lock.yaml` | Never merge by hand. Resolve the `package.json` files first, take the base's lockfile, then `pnpm install` at the root (not `--frozen-lockfile`; the age rule in `pnpm-workspace.yaml` stays): pnpm adds the branch's dependencies back. Check the lockfile diff touches only those packages. |
| `Frontend/Web/src/lib/supabase/db.ts` | Generated from the Supabase project: take either side, then regenerate as the `api-contract` skill says and `git add` the result. |
| `Frontend/Web/src/lib/dto/*.ts` against `Backend/Libraries/ViewModels` and `Backend/Libraries/Engine/Enums` | Hand-written mirrors of each other. When either side of a pair conflicted or changed on the base, reread the pair as `api-contract` says: git merging both files cleanly does not mean they still agree. |
| `*.csproj` | Keep both sides' package references; for one package at two versions, the higher. Then `dotnet build ./Backend/Server/`. |
| `.github/workflows/*` | None exists today (the Azure ones were deleted). If one appears, it may deploy: keep the base's changes, add the branch's, and show the result to the user. |
| `Backend/Dockerfile` | No workflow uses it. Keep both sides' changes. |
| Prose (`*.md`, skills) | Keep both sides' content, rewritten so it reads as one text, without saying the same thing twice. |

**Ask** only when the two intents cannot both survive: the base removed or
rewrote what the branch builds on, two different values for the same setting,
a behavior change on one side that contradicts the other. Put both versions
and your proposal inside the question itself (AskUserQuestion, a `preview` per
option): text written before the question can be collapsed out of view.
Otherwise resolve, `git add`, and continue: `git commit --no-edit
--cleanup=strip`, or `GIT_EDITOR=true git rebase --continue` (without it git
may open an editor nobody can close). Note each conflict and how it was
resolved, for the report.

When the result looks wrong halfway through, `git merge --abort` or
`git rebase --abort` returns to the old head.

## 5. Prove nothing was lost

**Merge:** the branch's own changes are the same list of files as before:
`git diff --stat <old merge-base> <old head>` against
`git diff --stat <base> HEAD`. Any difference is explained by a conflict
resolution.

**Rebase:** `git range-diff <old merge-base>..<old head> <base>..HEAD`. `=`
is unchanged; `!` is changed, and should be so only where a conflict was
resolved; `<` is a commit that disappeared, fine only when its change already
landed in the base, otherwise lost work: stop, restore with
`git reset --hard <old head>` (nothing was pushed yet) and report. Rerun with
`--creation-factor=100` before calling a small commit lost.

**Signatures.** `main`'s protection asks for signed commits, so an unsigned
commit written here can block the pull request that finally reaches `main`:

```bash
git log --format='%h %G? %s' <base>..HEAD
```

`G` (and `U`) is signed. `N` is not always unsigned: with SSH signing and no
`gpg.ssh.allowedSignersFile`, git cannot verify and prints `N` for signed
commits too. When `git cat-file commit <sha> | grep -q '^gpgsig'` finds the
header, the commit is signed: say verification is not set up and leave it.
A truly unsigned commit this update wrote: `git commit --amend --no-edit -S`
on the merge commit. Unsigned commits that were there before the update:
report them and leave them, since rewriting them reworks history nobody
asked to change. When `-S` fails for a missing key, stop and report. Never
`git filter-branch`, `git commit-tree` or any tool that rebuilds commits:
they ignore `commit.gpgsign`.

## 6. Run local-ci, then push

Run the `local-ci` skill (`.claude/skills/local-ci/`) with the base of step 2
as its base. Push only when every step is `pass` or `fail (known)`. When a
step fails because of the update, fix it in a commit of its own, then rerun
from that step.

Push to the branch's own remote ref, never anywhere else, and only when the
user asked for the update to be pushed or `dev-flow`'s Stage 4 is running:

```bash
# after a merge, or a branch never pushed
git push origin <branch>
# after a rebase, when the branch had been pushed
git push --force-with-lease=refs/heads/<branch>:<old remote head> origin <branch>
```

The lease names the remote head recorded in step 1 on purpose: a plain
`--force-with-lease` compares against `origin/<branch>`, and `local-ci`'s own
`git fetch origin` moves that ref. When the push is refused, someone pushed
meanwhile: show what arrived and ask, never `--force`.

## 7. Report

1. Base and method, and why each was chosen.
2. Each conflict: the file, what both sides did, how it was resolved; and the
   questions asked, with the user's answers.
3. The `local-ci` table, and the signature check result.
4. The pull request's state, read again with `gh pr view` after the push,
   when there is one.
5. **Checked for real** and **not checked**, as two lists. Not checked is
   anything only simulated or not run: the app started against the real
   Supabase project, a flow that needs a login by emailed link, a contract
   pair reread only on one side. For each, one short command or step the
   user can run.
