# GitHub review API cheat sheet

All commands assume `gh` is authenticated and you're on a branch that's pushed to a remote with a PR.

## Discover the PR

```sh
gh pr view --json number,headRefName,baseRefName,url,headRepositoryOwner,headRepository
```

Extract `number`, `headRepositoryOwner.login` (owner), `headRepository.name` (repo). You'll reuse these as `{owner}`, `{repo}`, `{num}` below.

## Fetch comments

**Inline review comments** (attached to a file/line in a review):
```sh
gh api repos/{owner}/{repo}/pulls/{num}/comments --paginate
```
Useful fields per comment: `id`, `pull_request_review_id`, `path`, `line` (or `original_line`), `body`, `user.login`, `in_reply_to_id`, `created_at`.

Filter out anything with `in_reply_to_id` set — those are replies within an existing thread, not new top-level comments to triage.

**Review summaries** (the top-level Approve / Request-changes body):
```sh
gh api repos/{owner}/{repo}/pulls/{num}/reviews --paginate
```
Fields: `id`, `user.login`, `state` (APPROVED / CHANGES_REQUESTED / COMMENTED), `body`, `submitted_at`.

**PR-level conversation** (general comments, not tied to code lines):
```sh
gh api repos/{owner}/{repo}/issues/{num}/comments --paginate
```

## Thread IDs (needed to resolve threads)

REST doesn't expose GraphQL thread IDs, so fetch them via GraphQL. Pull enough context to match each thread back to its first comment's REST `id`:

```sh
gh api graphql -f query='
  query($owner: String!, $repo: String!, $num: Int!) {
    repository(owner: $owner, name: $repo) {
      pullRequest(number: $num) {
        reviewThreads(first: 100) {
          pageInfo { hasNextPage endCursor }
          nodes {
            id
            isResolved
            isOutdated
            comments(first: 1) {
              nodes { databaseId path line body }
            }
          }
        }
      }
    }
  }' -f owner=OWNER -f repo=REPO -F num=NUM
```

Match `comments.nodes[0].databaseId` (GraphQL) to the REST `id` field to link each thread to its comments.

If there are >100 threads, paginate with `after: $cursor` using the `endCursor`.

## Reply to comments

**Inline review comment** — reply stays in the same thread:
```sh
gh api repos/{owner}/{repo}/pulls/{num}/comments/{comment_id}/replies \
  -f body="Fixed in \`abc1234\`."
```
Use the `id` of the top-level comment in the thread (not a reply inside it).

**PR-level comment** — just post a new issue comment. There's no per-comment reply endpoint; the convention is to @-mention or quote the commenter if disambiguation is needed:
```sh
gh api repos/{owner}/{repo}/issues/{num}/comments \
  -f body="..."
```

**Review summary** — no per-summary reply endpoint exists. If you want to respond to the summary, post a PR-level comment.

## Resolve a thread

```sh
gh api graphql -f query='
  mutation($id: ID!) {
    resolveReviewThread(input: {threadId: $id}) {
      thread { id isResolved }
    }
  }' -f id=THREAD_NODE_ID
```

`THREAD_NODE_ID` is the GraphQL `id` from the thread query above (a base64-ish string, not a number).

Re-opening a thread (rarely needed) uses `unresolveReviewThread` with the same shape.

## Common pitfalls

- Passing `-F num=NUM` (capital F) is required for integers in GraphQL variables; `-f` sends strings. Using `-f` for `num` will fail with a type mismatch.
- Replying to a *reply* comment (one with `in_reply_to_id` set) via the replies endpoint returns 422. Always reply to the top-level comment in the thread.
- `gh api --paginate` follows GitHub pagination. If you're running `jq` afterward, remember the output is a concatenated stream of arrays, not a single array — use `--slurp` if you need to combine them.
- The authenticated user for `gh api` is whoever ran `gh auth login`. Replies and resolutions will appear as that user. If the user expects the PR author to respond and you're authenticated as someone else, flag it.
