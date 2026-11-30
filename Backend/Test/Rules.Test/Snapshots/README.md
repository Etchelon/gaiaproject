# Snapshots

A snapshot is a game saved as JSON, in the format of `GameDocumentSerializer`. `RuleGame.FromSnapshot("<name>")` loads
`Snapshots/<name>.json` and the test plays on from there.

## When to use one

Only when a position is too long to set up with the scenario helper (`RuleGame.Start`, `Skip*`, `Edit`,
`PlaceBuilding`), or when a bug showed up in a real game and the test must start from that very position. A test that
a few helper lines can set up does not get a snapshot: the lines say what the position is, a JSON file does not.

## Take one

Needs the local Supabase stack up (`pnpm supabase:start`) and a game in progress in it.

```
pnpm rules:snapshot <gameId> <name> [actionNumber]
```

- Without an action number: the game as it is now.
- With one: the game rolled back to that action, by the path of the website's rollback (a pass that came right after
  it is applied too). Nothing is saved to the database.
- It refuses a name that exists: delete the file first, or choose another name. The name may hold letters, digits,
  `-`, `_` and `.`.
- It refuses an ended game: ended games keep neither actions nor initial state, so snapshot a game in progress.

## Environment

`SUPABASE_URL` and `SUPABASE_SECRET_KEY` name the project to read. Unset, the command asks the local stack
(`supabase status -o json`: `API_URL` and `SECRET_KEY`). Never put a hosted project's key in a file, and never
commit one: a snapshot holds the game only, no key.

## Rules

- Never edit a snapshot by hand: take a new one. A hand edit can produce a position no game could reach, and the test
  would prove nothing.
- A snapshot belongs to the stored game format of its day. When the format changes, take the snapshot again; the
  tests that use it say which game position they need.
- Name it for the position (`walk-2p-bescods-gleens`), and say in the test's comment where it came from.
