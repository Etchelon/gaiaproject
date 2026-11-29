# Known bugs

## Broken

A rule test that shows the engine breaking a rule keeps its rulebook values and carries `[Trait("Status", "KnownBug")]`. One row per rule, in the order of the checklist.

| Id | What the rulebook says | What the engine does | Test |
|----|------------------------|----------------------|------|

## Not implemented

A rule the engine does not implement at all has no test; its checklist row is `not-implemented`.

| Id | What the rulebook says |
|----|------------------------|
