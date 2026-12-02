# Known bugs

## Broken

A rule test that shows the engine breaking a rule keeps its rulebook values and carries `[Trait("Status", "KnownBug")]`. One row per rule, in the order of the checklist.

None: every rule test the engine failed has been fixed.

## Not implemented

A rule the engine does not implement at all has no test; its checklist row is `not-implemented`.

| Id | What the rulebook says |
|----|------------------------|
| SETUP-03 | The first game's 2-player board has the fixed layout of RB p.4 (the app has no first-game mode: `CreateGame` ignores `GameOptions.MapShape` and always builds the variable board) |
| SETUP-04 | The first game's 3- and 4-player board has the fixed layout of RB p.4 (the app has no first-game mode: `CreateGame` ignores `GameOptions.MapShape` and always builds the variable board) |
| SETUP-30 | In the first game the starting mines go on the planets RB p.7 shows for the player count (the app has no first-game mode: `CreateGame` always builds the variable board and players place their mines freely, the RB p.19 rule) |