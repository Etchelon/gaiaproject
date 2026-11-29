# Later

Findings that are not rules, for the smoothing round: one line each with what, where (handler or file) and why it is not a rule. A move the engine refuses with a plain exception or `InvalidPhaseException` instead of `InvalidActionException` goes here, and so does a UX matter.

- `GameManager.CreateGame` ignores `GameOptions.MapShape`: `BoardRandomizer` takes the shape from the player count, so the first-game board of RB p.4 (`IntroductoryGame2P`/`IntroductoryGame34P` in `MapData.json`) is used only by the rule tests and the `mapShape` the website sends has no effect. The first game is a suggestion for new players, not a rule.
- `GameManager.CreateGame` accepts `StartingVPs` below 10; only the website's `createGame` command (`Frontend/Web/src/lib/remote/games.remote.ts`) enforces the minimum. Validation of the options, not a rule of play.
- Options the game cannot be created with are refused by plain exceptions at creation: `CreateGame` throws `Exception` for 1 or 5+ players, `Factory.InitialSetupPhase` throws `ArgumentException` for sector rotation with random races. Not moves, so not refusals a player sees in play.
- `BoardRandomizer` makes standard tech tile piles of one tile per player instead of four (RB p.2). No rule can tell, as nobody owns two of the same tile (RB p.13), but a pile shown with its count reads 2 or 3 in smaller games.
