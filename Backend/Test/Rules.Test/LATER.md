# Later

Findings that are not rules, for the smoothing round: one line each with what, where (handler or file) and why it is not a rule. A move the engine refuses with a plain exception or `InvalidPhaseException` instead of `InvalidActionException` goes here, and so does a UX matter.

- `GameManager.CreateGame` ignores `GameOptions.MapShape`: `BoardRandomizer` takes the shape from the player count, so the first-game board of RB p.4 (`IntroductoryGame2P`/`IntroductoryGame34P` in `MapData.json`) is used only by the rule tests and the `mapShape` the website sends has no effect. The first game is a suggestion for new players, not a rule.
- `GameManager.CreateGame` accepts `StartingVPs` below 10; only the website's `createGame` command (`Frontend/Web/src/lib/remote/games.remote.ts`) enforces the minimum. Validation of the options, not a rule of play.
- Options the game cannot be created with are refused by plain exceptions at creation: `CreateGame` throws `Exception` for 1 or 5+ players, `Factory.InitialSetupPhase` throws `ArgumentException` for sector rotation with random races. Not moves, so not refusals a player sees in play.
- `BoardRandomizer` makes standard tech tile piles of one tile per player instead of four (RB p.2). No rule can tell, as nobody owns two of the same tile (RB p.13), but a pile shown with its count reads 2 or 3 in smaller games.
- `PowerActionHandler` (through `ResourceUtils.CanPayPowerCost`) burns power by itself when area III is short of a power action's cost. The result is the one a player gets by burning first as a free action (RB p.16), so no rule is broken; a convenience the website could show.
- `PowerManagementUtils.GetChargePowerEffects` charges an offer of 1 power without asking (the Itars aside), so it cannot be declined (RB p.17 lets a player decline). Charging 1 power for 0 VP never hurts outside the Itars, so the outcome is the one a player would choose.
- `PowerTokensCost.Create` takes the power a satellite discards from area I, then II, then III; RB p.9 lets the player discard from any combination of areas. The order taken is the one a player nearly always wants; a choice the website does not offer.
- `PassActionHandler` in round 6 leaves the passing player's booster recorded as held (RB p.16 says it is returned). Nobody takes boosters in round 6, so no rule can tell.
