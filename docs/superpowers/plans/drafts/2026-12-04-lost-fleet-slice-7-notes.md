# Slice 7 (the four new factions): the split, the board numbers, open questions and risks

Written 2026-12-04 against `epic/implement-lost-fleet` at `3b7655d5`. The full plan of the first part is `plan-7a.md`
beside this file.

## The split

One plan for slice 7 would be about 25 tasks. That is four factions, their colours, the placing order, the terraforming
board, four abilities and institutes, a Tinkeroids decision each round, the website boards and dialogs, and the robot.
As slice 4 was split into 4a to 4f, slice 7 is split into four parts, each its own plan and branch, merged into the
epic in order. Each part leaves the epic green and playable.

**No half-built faction can be picked.** The four members of `Race` carry a new component set, `LostFleetUnfinished`:
- `GameCatalog.Factions` leaves it out. That one list feeds every draw, the pickers (`SelectRace`'s offer and
  `IsInTheGame`), the auction and the solo person's random faction.
- Only `GameCatalog.DictatableFactions` takes it in. Only the dictated-setup validator reads it, and the server
  accepts a dictated setup in development only. So after 7a only the robot and the rule tests can put a new faction
  in a game.
- Each later part moves the factions it finishes to `ComponentSet.LostFleet`, and they become pickable.
- 7d deletes the set once it is empty.

| Part | Name / branch | Tasks | Makes pickable |
|---|---|---|---|
| 7a | the four new factions on the table, `feat/lost-fleet-new-factions-ground` | 9 | none |
| 7b | the Space Giants and the Darkanians, `feat/lost-fleet-giants-darkanians` | about 7 | Space Giants, Darkanians |
| 7c | the Moweyds and the terraforming board on screen, `feat/lost-fleet-moweyds` | about 7 | Moweyds |
| 7d | the Tinkeroids, `feat/lost-fleet-tinkeroids` | about 8 | Tinkeroids |

## Later parts

**7b: the Space Giants' special action and institute, the Darkanians' institute.**
- **The Space Giants' special action** (LF p.11, p.13; red octagon on `Races/Exploration/SpaceGiants.webp`). Once a
  round, a "Build a Mine" with 2 free terraforming steps; the third step, when needed, is paid in ore. It cannot be
  combined with another action.
  - It is shaped like slice 6's Gleens action: a new `ActionType` whose handler leaves the mine owed, with the 2 steps
    in `TempTerraformationSteps`.
  - It pays off slice 6's debt, in three places: `RaceUtils.GetRaceActionInfo(player, game)`, the views'
    `RaceActionSpace`, and `Ships.svelte`'s `explorationActionTitles`, keyed by the faction's number.
  - The page offers it only when a mine could follow.
  - The settled rulings carry over: the owed mine cannot go on asteroids or a Gaia planet (the author's calls of 4d).
- **The Space Giants' institute.** One tech tile of their choice at once, by the rules of "Upgrade Existing
  Structures", once. This reuses the tile choice that follows an upgrade to a lab or academy (a pending decision,
  or the same `SelectTechTile` step).
- **The Darkanians' institute.** The first time they colonize a planet in a space or deep-space sector they gain 2
  credits and 1 knowledge; interspace tiles do not count.
  - Space sectors are already tracked in `ColonizedSectors`; deep-space sectors are not, and need their own list.
  - An open question for the owner: whether sectors colonized before the institute count. The author's reading is
    "the first time ... once they have the institute", so a sector colonized earlier pays nothing.
- **The rest:**
  - The two factions move to `ComponentSet.LostFleet`, so they appear in the pickers and draws.
  - The robot gets a preference for the Space Giants' action, and re-records 7a's games if a view changed (none of
    7a's recordings has these two factions except the Darkanians' solo game).
  - Rows LF-FACTION-17, 18, 19.

**7c: the Moweyds' power rings and the terraforming board on screen.**
- **The power rings.** With the institute, once a round as an action, a power ring goes on a planet of theirs that
  has none, and its structure's power value rises by 2 (6 rings).
  - A new stored member: a list of hex ids with a ring on the player's state, or a flag on the hex.
  - A new `ActionType` and handler, and the institute's action space (`PlanetaryInstituteActionSpace`; the
    institute-action switch of `ActivePlayerResolver`).
  - Every place a structure's power value is read follows: federations, the power charged to neighbours, the Automa's
    distance tiebreaks if any.
  - The website draws `Markers/PowerRing.webp` under the structure.
- **The terraforming board on screen.** The board view gets the row (`LostFleetState.TerraformingRow`). The website
  shows `Boards/Overlays/TerraformingBoard.webp` with the row while factions are chosen, and reachable from the game
  page (the spec, "Where the remaining pieces show").
- **Tests owed by 7a.** Tests of `TerraformingBoard.Assign` through `RaceSelectedEffect` (factions chosen in turn
  order) and `AuctionEndedEffect` (an auction) with the Moweyds.
- **The rest:** the Moweyds move to `LostFleet`; rows LF-FACTION-20; the robot uses the ring action.

**7d: the Tinkeroids' tinkering tiles.**
- **The round's tile.** At the start of each round the Tinkeroids choose one of their tiles: three for rounds 1-3, three
  for rounds 4-6, each used once and removed at the end of its round.
  - It is a new pending decision before the round's first turn, in the income/Gaia order.
  - A new stored member holds the tiles left and the current tile.
- **The tiles' actions.** With the institute, once a round, the current tile's action is taken as an action. The six
  tiles (`Races/Tinkering`):
  - rounds 1-3: `1terra`, a mine with 1 free terraforming step (LF p.13's example); `4pw`, charge 4 power; `q`, 1 Q.I.C.;
  - rounds 4-6: `3terra`, 3 terraforming steps (presumably a mine with 3 free steps); `3k`, 3 knowledge; `2q`,
    2 Q.I.C.
  - Which tiles are actions without the institute is an open question: LF p.13 says only that the institute lets them
    "use the action on your current Tinkering tile as an ACTION". Read with the picture of the tiles, the tile is used
    only through the institute, and before the institute it does nothing. Ask the owner.
- **The website:** a dialog of the remaining tiles, and the status bar saying they are choosing.
- **The rest:** the Tinkeroids move to `LostFleet`, and the set `LostFleetUnfinished` is deleted. The robot plays each
  of the four new factions through a whole solo game using its ability (the spec's "each of the four new factions
  played to the end at least once"). Rows LF-FACTION-21, 22.

## The numbers read from each board picture

The pictures live under `Frontend/Web/static/assets/Resources/`. All were read with the Read tool, zoomed where needed.

**Convention**, checked on the base boards:
- The boards print values before the bonus of a starting level 1. `Boards_original/Geodens.webp` prints 4 ore, the
  table holds 4, and Terraformation 1 adds 2 at setup. `Ambas` prints 1 Q.I.C. and starts with 2 (`RACE-AMBAS-01`).
- The icons were identified on the base boards: the handshake is Economy (Hadsch Hallas), and the atom with a gear is
  Science (Nevlas).

### `Races/Boards_original/Darkanians.webp` (1114 x 635, pink)
- **Cut.** The picture is cut above the faction name: the resource track is missing, so **credits, ore and knowledge
  are unreadable**.
- **Q.I.C.:** 1 printed under the name. **Research:** level 1 in Navigation and in Economy, two levels (the ledger of
  the other implementation agrees).
- **Power:** area I 4, area II 2, area III 0. **Gaia planet:** 2 Q.I.C.
- **Terraforming column:** 1 step on the whole wheel.
- **Institute:** income 4 power and 1 power token. Its ability shows the first colonization of a sector or deep-space
  sector giving 1 knowledge and 2 credits.
- **Structures:** costs and incomes as the base boards.

### `Races/Boards_original/Tinkeroids.webp` (2000 x 1267, pink, whole)
- **Track:** knowledge 2 (blue mark), ore 4 (white mark), credits 15 (yellow mark; the yellow at 0 is the second
  credits token).
- **Q.I.C.:** 1. **Research:** level 1 in Science. **Power:** 4 / 2 / 0. **Gaia planet:** 2 Q.I.C.
- **Terraforming column:** "3" with three small planets, a "+" and three square spaces, then the wheel at 1 step.
- **Institute:** income 4 power and 1 power token. Its ability is an orange octagon (the tinkering tile's action).
- **Top right:** three octagon spaces with a padlock, where the tinkering tiles lie.

### `Races/Boards_original/Moweyds.webp` (1114 x 635, turquoise)
- **Cut:** like the Darkanians' (**credits, ore and knowledge unreadable**).
- **Q.I.C.:** 2 (a green cube marked 2). **Research:** level 1 in Gaia Project (its Gaiaformer).
- **Power:** 4 / 4 / 0. **Gaia planet:** 1 Q.I.C.
- **Terraforming column:** like the Tinkeroids' (3 types at 3 steps, the rest 1).
- **Institute:** income 4 power and 1 power token. Its ability is the orange octagon of an action with a ring.

### `Races/Boards_original/SpaceGiants.webp` (2000 x 1267, turquoise, whole)
- **Track:** knowledge 3, ore 6, credits 15.
- **Q.I.C.:** 1. **Research:** level 1 in Navigation. **Power:** 4 / 4 / 0. **Gaia planet:** 2 Q.I.C.
- **Terraforming column:** 2 steps on the whole wheel.
- **Institute:** income **6 power** and 1 power token. Its ability shows a tech tile.

### The same on all four boards (compared with `Boards_original/Terrans.webp`)
- **Mines:** a mine costs 2 credits and 1 ore. The mine track gives 1 ore printed (the base income), then per mine 1,
  1, blank, 1, 1, 1, 1, 1.
- **Trading stations:** cost 3 credits (6 beside another's) and 2 ore; income 3, 4, 4, 5 credits.
- **Research labs:** cost 5 credits and 3 ore; 1 knowledge printed (the base income), then 1, 1, 1 knowledge.
- **The academies:** cost 6 credits and 6 ore; the left one gives 2 knowledge, the right one the Q.I.C. action.
- **The planetary institute:** costs 6 credits and 4 ore.
- **The free actions:** the same column as the base boards.

### What the cut pictures are
Measured with a row-profile correlation:
- **The fit.** The Darkanians' and the Moweyds' pictures, scaled to 2000 across (1140 high), match their pair's board
  (the Tinkeroids', the Space Giants') from row 119-120 of 1267 down. The correlation is 0.91 and 0.87. So the cut
  pictures are the whole boards minus their top 9.5%: the track.
- **The website.** Plan 7a draws them over the pair's board, whose track shows above.
- **The printed starting marks.** The pair's board prints the pair's starting marks (Tinkeroids: blue at 2, white at 4;
  Space Giants: blue at 3, white at 6). They cannot tell the Darkanians' or the Moweyds' own values.

### Exploration boards (`Races/Exploration/*.webp`, 159 x 443)
- All four new boards ask 5 VP for a shuttle.
- The Space Giants' board has a red octagon with two terraforming icons: the special action.
- The Moweyds' board has two shuttle spaces (one marked "3-4") and a bottom box with the T F Mars emblem: their
  starting shuttle.
- The Darkanians' and the Tinkeroids' boards show nothing else.

### Tinkering tiles (`Races/Tinkering/*.webp`, 322 x 285)
- Rounds 1-3: `1terra` (a mine with 1 free terraforming step), `4pw` (charge 4 power), `q` (1 Q.I.C.).
- Rounds 4-6: `3terra` (3 terraforming steps), `3k` (3 knowledge), `2q` (2 Q.I.C.).

### Other pictures
- `Boards/Overlays/TerraformingBoard.webp` (240 x 373): the Moweyds' card is turquoise and the Tinkeroids' card pink,
  each with "3 steps", the opponents' face and "+", over the spaces 1 to 7. `TerraformingOrder.webp` is 553 x 165.
- `Races/Headers/TerraformingCover.webp` (392 x 167) shows three small planets and one, presumably a cover for the
  terraforming column. It is not used by 7a.
- `Markers/PowerRing.webp` (195 x 210); `Markers/Planets/*.webp` (11 types).
- The pieces: `Races/Buildings{,_map}/*_{pink,turquoise}.webp` and `Markers/Shuttles/{pink,turquoise}.webp` exist.
  Their sampled colours: the mine pink about `#A26280` and turquoise about `#66ADAE`; the shuttle pink about `#995A70`
  and turquoise about `#488187`.

### Cross-check (a second pair of eyes, never a source)
The other implementation's ledger (boardgamers/gaia-project, `docs/lost-fleet/RULES_CLARIFICATIONS.md`) gives:
- Tinkeroids: 2 knowledge, 4 ore, 15 credits, 1 Q.I.C., Science; power 4/2; institute 4 power and 1 token. **Agrees.**
- Space Giants: 3 knowledge, 6 ore, 15 credits, Navigation, power 4/4, institute 6 power. **Agrees.** Its "1 Q.I.C."
  is the printed one.
- Darkanians: 3 knowledge, 7 ore, 15 credits, 1 Q.I.C., Navigation and Economy; power 4/2. These are plan 7a's
  fallback for the cut values.
- Moweyds: 5 knowledge, 6 ore, 15 credits, 2 Q.I.C., Gaia Project; power 4/4; Gaia 1 Q.I.C. These are the fallback too.
- The ledger's colours are swapped: it has the Tinkeroids and the Darkanians turquoise. Our pictures (the boards'
  colour, the pieces), the spec and LF p.16 ("MoWeyds / Space Giants", "Darkanians / Tinkeroids") say the Darkanians
  and the Tinkeroids are pink. The pictures settle it.

## Open questions for the owner

1. **The Darkanians' and the Moweyds' starting credits, ore and knowledge.** Their pictures are cut above the track.
   Controller's ruling (2026-12-04): Task 2 goes ahead with the ledger's values (Darkanians 15/7/3, Moweyds
   15/6/5), flagged provisional in the checklist's source column, the test comments and the report; the owner will
   be asked.
2. **The Darkanians' two starting levels** (Navigation and Economy), as read from the picture. The ledger agrees.
3. **The bonuses of a starting level 1 for the new factions.** Navigation 1 gives 1 Q.I.C. at setup, Gaia Project 1 a
   Gaiaformer, Economy and Science 1 are income. This is the author's call 1 of 7a, by RB p.6.
4. **The Moweyds' starting shuttle.** It is one of their 2 (with 2 players, solo included) or 3 shuttles. It costs
   nothing, charges no power, and lands on the lowest free space of the T F Mars (space 2 when the Automa explored it).
   This is 7a's call 2.
5. **The terraforming board.** The row is drawn in every Lost Fleet game. The Automa counts as a base faction (the
   spec's call). With both new factions, each takes every base colour. "First cube remaining" skips the base colours.
   These are 7a's calls 3 and 4.
6. **The placing order.** The Xenos' third mine closes stage 1. In solo, the person with a new faction places after
   the Automa's two mines. This is 7a's call 5.
7. **The website colours.** Pink `#C8478F`, turquoise `#1FA3A8` (7a's call 9).
8. **The cut boards on the website.** They are drawn over the pair's board, whose track and printed starting marks
   show (7a's call 10).
9. **For 7b:** whether the Darkanians' institute pays for sectors colonized before it was built.
10. **For 7d:** whether a Tinkeroids tile does anything without the institute, and whether `3terra` is "a mine with 3
    free terraforming steps" (LF p.13 describes only the `1terra` tile).

## Risks

1. **The placing-order rewrite touches every game's setup.** `StartingPlacement` replaces `DetermineNextPlayer` and
   the three first-placer spots. A slip moves SETUP-26/27, the Xenos' third mine, the Ivits' institute, a solo game's
   first placer or an auction's, and with them every recording. Mitigations:
   - the list is the same snake for base factions;
   - the full suites run in Task 3;
   - Review Focus 1;
   - the plan forbids touching a recording.
2. **KeyNotFound for the new races** in dictionaries keyed by faction. The known ones are handled:
   `HardcodedValuesForRaces`, `IncomeUtils.powerTokensFromPlanetaryInstitutes`, `TerraformingCostsByRace` (reached
   only through the base overload), `RaceUtils.GetRacePlanetType` (deleted) and
   `TerraformationUtils.GetRaceNativePlanetType` (base only). Something unlisted could still surface in a whole game.
   The whole solo Darkanians game of Task 8 is the net.
3. **Within the branch, Task 1 lets the validator accept a new faction whose numbers come only in Task 2.** Nothing
   between the two creates such a game, and the branch merges only at the end.
4. **The website board positions.** The original boards have a different layout from the rework ones; positions are
   calibrated by screenshots. The two cut boards rely on the measured 9.47% offset. The base boards must stay
   pixel-identical: Task 7 keeps the `rework` layout untouched.
5. **Solo setup with the Automa first.** The person's new faction places after the Automa's two mines. The server's
   `PlayAutoma` after creation must hand the turn to the person: a solo game of 7a's Task 6 test and robot game R check
   it.
6. **The offers before a payment.** `PayableColonization` and the offers read `cost.Qic` generically. The 2-Q.I.C. Gaia
   planet and the 1- or 2-step costs flow through `ColonizationUtils`; a gap would show as an offered-but-refused mine
   in the robot's whole game.
7. **Robot time.** Five walks, one of them a whole game, on a shared machine. The no-foreground-wait rule is added
   after slice 6's 600-second stall.
8. **Ids or fixtures that moved.** If the checklist or the fixtures moved since `3b7655d5`, the ids or the fixtures'
   keys shift; the plan says how to adjust.

## Gate 2 review (2026-12-04)

The verdict was ACCEPT-WITH-RESERVATIONS: 9 Minor findings and 2 missing items. Each was checked against the code at
`3b7655d5`, and all were found right and folded into `plan-7a.md`:
- **Test filters.** Slice 6's filters are restored: `Status!=KnownBug` and `Category!=LocalSupabase`. The three
  Supabase classes carry that trait.
- **The Tinkeroids' tokens.** `IncomeOfNextRound` sets 12 tokens first, so the Tinkeroids' tokens are 13.
- **The exact places of `checkStartingStructures`.** In `06-round.mjs` it runs only when `prefix === 'replay'`, from
  `walk.mjs` line 94. In `solo.mjs` it goes beside the `inRounds && !boardChecked` block at line 695.
- **Game ids.** They are noted before the next walk, because `solo.mjs:183` empties `.walk/`.
- **The track positions** are restated as `resourceGeometry` base/multiplier and `resourcesH`.
- **The pickers' boards.** `RaceBoard.svelte`'s hardcoded `Boards_rework` is owed to 7b.
- **Two more stale `COVERAGE-EXCEPTIONS.md` rows:** `GetColor` and `BidForRaceActionHandler.HandleImpl` (line 65).
- **The `default` arm.** The wrong bullet about it is replaced.
- **`ThreeStepTypes`.** Its continuation is worded precisely.
- **The colour rule.** The proof of one faction per colour on the draw and picker side is owed to the parts that make
  factions pickable.
- **The Automa's faction in `NewFactionsTests`.** It goes through `options.automa.faction`, and the class builds its
  own `Create`.

None was rejected.

---

# Slice 7 notes: what part 7b adds

Written 2026-12-04 against `epic/implement-lost-fleet` at `dcd2ff24`, with the plan `plan-7b.md` beside this file. This
adds to `docs/superpowers/plans/drafts/2026-12-04-lost-fleet-slice-7-notes.md`; it replaces nothing there unless it says so.

## 7b in one line

`feat/lost-fleet-giants-darkanians`, 8 tasks (the notes said about 7). The Darkanians and the Space Giants become
pickable in Task 5, after their abilities (Tasks 1 to 4). Both of the Darkanians' parts (7a's ground, 7b's institute)
are then done, as the notes require.

| Task | What |
|---|---|
| 1 | The Space Giants' special action in the engine (`ActionType.SpaceGiantsBuildMine`), LF-FACTION-18 |
| 2 | The Space Giants' institute takes a tech tile; the `AndPass` throw becomes a refusal, LF-FACTION-19 |
| 3 | The Darkanians' institute, LF-FACTION-17 |
| 4 | The server and the page offer the action (`GetRaceActionInfo`, the guard, `ActionReader`, `Ships.svelte`) |
| 5 | The two factions move to `ComponentSet.LostFleet`; 7a's "never offered" tests rewritten; `RaceBoard.svelte` draws `Boards_original` in the same commit |
| 6 | A look at the picker (solo) and the auction dialog (2-player, through the API) on the real page |
| 7 | The robot: `WALK_PICK`, `race-action` for the Space Giants, games U, V, X, Y, W; recording `solo-space-giants-lost-fleet` from the dictated game U |
| 8 | The checks CI runs |

## Changes to the scopes of the later parts

1. **Deep-space sectors need no list of their own** (the notes, "7b", said they did). `LostFleetRules.IsANewSectorFor`
   (slice 5) already answers "first colonization in this space sector or deep-space tile, never interspace", computing
   the deep-space tiles from the map (`DeepSpaceSectorsOf`). 7b adds no stored member.
2. **The robot's proof of the two institutes moves to 7d.** The robot has no preference that builds an institute. 7b
   proves both institutes through rule tests and server tests. 7b's whole Space Giants game reports whether it happened
   to build one. 7d, which plays each new faction through a whole game "using its ability", should add a preference that
   builds the institute, or accept the rule and server tests as the proof.
3. **The one-per-colour rule on the picker side between a pair** cannot be shown in 7b: only one faction of each new
   colour is pickable. 7c (Moweyds beside the Space Giants, turquoise) and 7d (Tinkeroids beside the Darkanians, pink)
   must each prove it:
   - after one of the pair is picked, the other leaves the `SelectRace` offer;
   - `SelectRaceActionHandler` refuses it ("Another player has already picked the other faction of this faction board.");
   - a draw never holds both;
   - an auction never holds both.
4. **7c and 7d's picker look.** `RaceBoard.svelte` gets one `isNewFaction` branch in 7b, so the Moweyds and the
   Tinkeroids draw `Boards_original` in the pickers with no further change. The Moweyds' picture is cut, as the
   Darkanians' is: 7b's call 7 (the cut picture alone in the picker) applies to them too.
5. **`WALK_PICK=<raceId>`** (7b) is the robot's way to pick a faction through the dialog. 7c and 7d add their faction's
   name to its small table (17 "Moweyds", 16 "Tinkeroids").
6. **7a's tests that assert "never offered"** are rewritten in 7b to "the 16"; 7c makes them 17 and 7d 18. The tests:
   - `CatalogTests.OnlyTheFinishedNewFactionsAreInTheDraws`;
   - `RaceUtilsTests.ALostFleetDrawIsOnePerColourAndReachesTheFinishedNewFactions`;
   - `NewFactionsTests.TheFinishedNewFactionsAreOffered`.
   7d deletes the set and turns them into plain "every faction" tests.
7. **The Tinkeroids' institute action and 7d.** 7b's `GetRaceActionInfo` pattern (a race action on the Exploration
   board) is not the Tinkeroids' shape: theirs is an institute action (`GetPlanetaryInstituteActionInfo`, the
   institute-action switch of `ActivePlayerResolver`), as the Moweyds' ring action in 7c. Nothing of 7b carries over
   there except the server rule "offered only when its move can follow".

## New open questions for the owner (7b)

1. **Open question 9 of the notes, still open.** Do sectors the Darkanians colonized before their institute pay
   later? The plan's fallback is no: `IsANewSectorFor` counts every earlier colonization.
2. **"The first time" per sector or once.** The plan reads it per sector, as the board's sector hexes and the spec ("the
   first time they colonize in each space or deep-space sector") do. A once-in-the-game reading would need one stored
   flag.
3. **The Space Giants' owed mine on asteroids or a Gaia planet.** The plan refuses both, as 4d did for every
   terraforming action: the free steps would be lost. The rulebook says "in order to make a planet habitable", which
   supports it.
4. **The Lost Planet and the Darkanians' institute.** The plan counts it (LF p.15: "The Lost Planet counts as a
   colonized planet"). The Lost Planet is placed on empty space of a sector, so it can open a new sector for them.
5. **Auction picks are not checked by the engine for colour or repeats.** In an auction game where factions are
   picked in turn (`factionSelectionMode` 1, `auction` true), a pick goes into `AuctionState.AvailableRaces`. The
   player's `RaceId` stays unset until the auction ends. `SelectRaceActionHandler`'s checks ("Another player has
   already picked this race.", "... the other faction of this faction board.") read only the players' `RaceId`, so
   they do not refuse a second pick of the same faction or of the same colour. Only the server's offer filters them: in an
   auction it reads the taken races from `AuctionState.AvailableRaces` (`ActivePlayerResolver`, about line 580). A direct post
   can put two factions of a colour in an auction. This is true of the base factions today. 7c and 7d's proof that a
   pair's two factions never meet depends on it, so the owner should say whether the engine must refuse it there.
6. **The draw weights.** `RandomizeRaces` draws colour groups first, then one faction of the group. While each new
   pair has one unfinished member, the pink group holds only the Darkanians and the turquoise group only the Space
   Giants. So, from 7b to 7c and 7d, each is dealt twice as often as any one base faction (a group chosen gives it for
   sure, where a base group gives each of its two half the time). The same holds for the solo person's random
   faction only if it is drawn by group; `GameManager`'s solo draw picks from the faction list minus the Automa's
   colour, which weighs factions evenly. Acceptable while the pairs are unfinished? 7d restores even weights.

## New risks (7b)

1. **Random games now deal new factions,** and test helpers that assumed a home planet throw.
   - `Engine.Test`'s `SoloCreationTests` (two tests, 20 Lost Fleet solo games each, the person's faction dealt at
     random) and `ScriptedPerson.SetupAction` place the person's mine on `TerraformationUtils.GetRaceNativePlanetType`,
     which throws `KeyNotFoundException` for a new faction.
   - With 16 factions minus the Automa's colour, a new faction comes up in most runs. Task 5 switches them to
     `StartingPlacement.StartingPlanetType` and runs `Engine.Test` twice.
   - Other helpers may surface: the task names each.
   - A production dictionary keyed by faction that 7a missed would surface the same way, now in real games: the
     Automa's code reading the person's faction is the likeliest place.
2. **A random robot walk may now meet a new faction** (03-create's form with random factions, `solo.mjs` without a
   setup). The placement clicks any clickable hex, so it should cope, but an earlier walk's assumption (a home type, two
   starting mines) may break. A failure there is 7b's.
3. **The `AndPass` throw becomes a refusal** for every faction (Task 2). The website never sends it. A base request that
   used to fail with a 500 now answers handled false. `COVERAGE-EXCEPTIONS.md` row 57 (the dead inner branch) goes, and
   `Rules.Test/LATER.md` line 31 goes.
4. **The owed mine's soft-lock.** The guard reuses `SomePlanetMightBePaid` with 2 extra steps. The first known bug can
   still strike: conversions offered beside the owed mine can spend the ore a protoplanet's third step needs. That is
   the same bug as the Q.I.C. of the range. Such a stall is known bug 1, reported with the conversion named (Gate 2).
   Any other stall on this mine is 7b's.
5. **The recordings.** No recording holds the Space Giants, and the Darkanians' one builds no institute, so none should
   change. The new recording `solo-space-giants-lost-fleet` is of a game with the faction dictated (Gate 2), so its
   views hold no `SelectRace` offer, and 7c and 7d's wider offer leaves it unchanged. The picked games (V, X) are proofs
   only, never recorded.
6. **Robot time.** Five walks, one a whole game, plus Task 6's throwaway script. The script signs in two users and
   creates a 2-player auction game, in which p1 and p2 pick the two factions so the dialog holds both. It runs within
   one `timeout 15m` run.
7. **The picker's `aria-label` is `getRaceName`,** which gives "SpaceGiants" (the file name form), also shown to
   players in the auction dialog's text ("Play SpaceGiants for 0 VP"). Not changed in 7b (no task), but the owner may
   want `localization.ts`' "Space Giants" there. Flag it in the report.

## The Gate 2 review (2026-12-04)

REVISE: 0 Critical, 6 Major, 16 Minor, plus one missing test and two additions. All were checked against the code at
`dcd2ff24`, and all were applied to `plan-7b.md`. None was rejected. The checks behind the larger ones:
- TURN-17's test (`Rules.Test/Turns/EndTurnWithTheActionTests.cs:104-114`) matches "technology tile", and its comment
  says "a plain exception". The message is now "A technology tile comes ...", and the test gains a `Clean` assertion.
- `GameCatalog.DictatableFactions` is `Factions(expansion).Concat(Members<Race>.Unfinished)`. Its only production
  caller, `DictatedSetupValidator.ValidateFactions`, uses `Contains`.
- `BaseFactionsTests.TheGleensActionIsNotOfferedWhenNoMineCouldBePaid` zeroes Q.I.C., ore, credits and knowledge and
  puts every token in area I, because the server counts what conversions bring.
- `ResearchSteps.StepTo` plays only the Terrans; `RuleSteps.ResearchTo(g, race, track, from, to)` takes any race.
- `GameManager.CreateGame` sets `Auction = false` for a solo game (about line 263).
- `RaceSteps.Mine` is a `PlaceInitialStructureAction`; `MineOn` is the `ColonizePlanetAction`.
- `BuildingUtils.HasSpareBuildingsOfType(BuildingType.Mine, Player)` is what the colonize and ship handlers use.
- `PlayerBoard.svelte` line 209 already declares `isNewFaction`.
- `PointUtils.GetPointsForTerraformingSteps` scores `nSteps` with the free steps included, on the round tile
  `PointsPerTerraformingStep2` and the advanced tile `Passive2PointsPerTerraformingStep`.
- `SelectRaceActionHandler` reads only the players' `RaceId`, so auction picks escape its checks. That is the owner
  item 5 above.

One item is left for the implementer to check: whether `12b-0` is within range 4 of `I2-0` (Task 3). The board lists
`12b-0` as 2 to 3 spaces from `3-16`, which is beside `I2-0`, so it should be. The task asserts it and gives a fallback.
