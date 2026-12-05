# Lost Fleet: hand-over

Written 2026-12-03 at the end of slice 4d, for whoever picks the epic up next (another machine, another Claude
account). The notes the previous sessions kept outside the repository are copied here; nothing else is needed from
that machine except the rulebook (see "Sources").

## Where the work stands

- Branch `epic/implement-lost-fleet` holds everything, one commit per part: the pictures, the design, slices 1, 2, 3,
  4a (shuttles and exploring), 4b (the ships' action spaces), 4c (the Automa's ship tiles, the Q.I.C. actions covered,
  the colonization overlay) and 4d (the ships' tech tiles and federation tokens). The per-task history lived on a stack
  of local branches (`chore/lost-fleet-assets` … `feat/lost-fleet-ship-pieces`) that was not pushed.
- Design: `docs/superpowers/specs/2026-12-02-lost-fleet-expansion-design.md` ("Slice 4 is built in parts" lists what
  is left of slice 4). Plans of the built parts: `docs/superpowers/plans/2026-12-0{2,3}-lost-fleet-slice-*.md`.
- Checks at the end of 4d (`local-ci`, base = 4c's tip): builds green; Server.Test 301/301; Rules.Test 1132/1132;
  website `pnpm check` and build clean; Engine.Test 467/468, the one failure being
  `SupabaseUserDataProviderTests.GetAllUsers_ContainsCreatedProfiles`, which fails because the shared local database
  of that machine held 1089 profiles and `GetAllUsers` reads at most 1000 (see "Faults of main").

## First job: the tech tile's benefit comes before its research step

The owner's ruling (2026-12-03, after 4d was built): **when a tech tile is taken, its benefit comes first, then the
research step.** For the T F Mars' tile `ImmediateMineWith2Steps`: build the mine (the other players may charge
power from it), then the research step. **When that mine cannot be built at all** (no planet in range the player can
pay for, even with the 2 free steps), the tile can still be taken: the mine is skipped and the research step follows.

Slice 4d built the reverse (its plan's author's call 1): tile, research step, then a mine that may be given up by
ending the turn. Rework it:

- Engine: `ChooseTechnologyTileActionHandler` (the `ImmediateMineWith2Steps` arm), `GrantedMines` (`BecomeDue` /
  `IsDue`, called from `GameManager.HandleAction`), `OwedMineEffect`, `ColonizePlanetActionHandler` (the due mine),
  `PassTurnToPlayerEffect` (it now clears an owed mine on any end of turn; with the new order a turn cannot end
  between the mine and the step, so revisit it), the Lost Planet guard in `PlaceLostPlanetActionHandler`, and the
  rollback note of call 1. The research step must follow the mine (or its skip) whatever `AndPass` says.
- To settle with the owner while doing it: is the mine compulsory when it can be built (the ruling reads so: the
  skip is for "cannot be built"), and does the same order hold for the federation tokens that give a mine
  (`ShipMineAnyRange`, `ShipMineWith3Steps`) and for `ShipTechnologyTile` (token, then the tile's benefit, then
  its step)?
- Tests: `GrantedMineTests` (Rules.Test), `ShipPiecesTests` (Server.Test), the recording
  `solo-ship-tile-lost-fleet` (record it again with the command in the `local-dev` skill, "Recordings and the walk"),
  and the robot's handling of "Give up the mine" in `scripts/walk/solo.mjs`.
- Update the spec's "The author's calls" line for 4d and the plan's call 1 note.

## What is left after that

Slice 4e (extra advanced tile, economy tile, scoring board extension), 4f (the Twilight's artifacts), then slices 5
(new boosters and scoring tiles), 6 (base faction changes), 7 (the four new factions), 8 (the rest of the Automa),
9 (3-4 player maps). Draft plans for 4e, 4f, 5 and 6, each with its plan review, are in
`docs/superpowers/plans/drafts/`. **They were written ahead of the code they build on: re-check each against the
code and the rulings before using it** (the owner wants plans written only when their slice is next).

## How a slice was built

1. Plan with superpowers:writing-plans, one branch per slice from the previous one, the start commit written in the
   plan (copy the "Global Constraints" block of the newest plan).
2. Plan review by a fresh opus subagent (`.claude/skills/dev-flow/references/review-prompts.md`, Gate 2); it found
   real defects every time.
3. Subagent-driven development: per task an implementer with a brief, then a task reviewer; fixes go back to the same
   implementer, then a scoped re-review.
4. Final whole-branch review on opus (the owner: no Fable), one fix wave, scoped re-review; `local-ci` once, last.

Practical facts: `pnpm rules:coverage` exits 1 by design; compare its uncovered members against the start commit.
`StoredMembers.baseline.txt` is never edited (new stored members are nullable or default-valued, ignored when
empty). A change to what is *offered* breaks recordings that reach that state: record them again with the robot in
the same slice. Beside another checkout's apps on 5080/3000, run this one's on 5090/3010 (`local-dev` skill);
never reset the shared local database. In solo Lost Fleet tests the Automa explores and covers ships on its turns:
make such tests deterministic (Hadsch Hallas Automa, or an arranged deck), they were flaky in 4b and 4c.

## Owner's rulings (settled, do not re-ask)

- Taking a tech tile: benefit first, then the research step; an unbuildable given mine is skipped (above).
- The Twilight's power action only upgrades a trading station to a research lab; the Rebellion's only a mine to a
  trading station.
- The Taklons may pay the T F Mars' 2 power with the brainstone when they have fewer than 2 ordinary tokens in
  area III; the brainstone's third power is lost.
- The Lantids' mine beside another player's on asteroids or a protoplanet is an ordinary shared mine (normal cost,
  no Gaiaformer retired, no terraforming, no 6 VP, no new planet type).
- A mine that follows free terraforming steps (the power action, the T F Mars' credit action, the given mines) cannot
  be on asteroids nor on a Gaia planet.
- In a solo game the person has 2 exploration shuttles.
- Exploring a ship is refused when the player has fewer VP than it costs; VP never go below 0.
- Design rulings: random side of the extra advanced tile with 3-4 players; base "sector" tiles count big sectors
  only; a dictated setup is accepted in Development only; revised tiles keep the old picture in base games.
- Standing constraints: games stay playable with or without the expansion, and the data model keeps that clear
  (for later balance statistics). Done means the whole expansion playable by people and against the Automa.

## Still open for the owner

Author's calls where the rulebook is silent, listed in full in each plan ("Author's calls"): 4b's six, 4c's, and
4d's ten (4d's call 1 is overruled above). Earlier ones still unanswered:
- ~~A Lost Fleet game is refused for 3 or 4 seats until slice 9.~~ Done in 9a: 3 and 4 seats are created on their boards.
- The Nevlas and Itars discard the exploration token from area I first, then II, then III.
- A ship's action space whose effect cannot be carried out at all is refused before anything is paid.
- The Nevlas' and Taklons' special power payment applies to the power part of a ship action's cost.
- 4d call 5: a ship's stack holds 4 tiles (the other implementation reads one per ship).

## Faults of main (not Lost Fleet work)

- `node scripts/web-play.mjs`: "the double-clicked move was sent once" fails with 2 sends.
- `pnpm walk`: "live check 2 (tab switch)" fails, the game is fetched 5 times where 2 are expected.
- A "Chose <faction>" log entry of a player without a faction asks for `/assets/Resources/Races/` (404).
- `PlaceInitialStructure` posted without a hex answers 500 where a refusal is expected.
- The map asks for `/assets/Resources//GaiaMarker.webp` (404, double slash; `Hex.svelte`'s
  `assetUrl('/GaiaMarker.webp')`).
- `GetAllUsers` (and the player search) reads at most 1000 profiles.
- `UpkeepEventsTests.TheLeftoverPowerBurnedAtTheEndIsRecorded` failed once in a full run (random solo game), passed
  40 of 40 alone.

## Carry-overs no plan owns yet

- The engine's log text still says "TFMars" where a recording holds it.
- Route the seven `gf.Unlocked && gf.Available` sites through `GaiaformingUtils.HasAvailableGaiaformer`.
- `Ship.svelte` has no colour for pink and turquoise factions (slice 7).
- ~~`LostFleetMapBuilder` trusts the data counts: guard it before the 3-4 player data (slice 9; rulebook: no ship
  within 3 spaces of another, two centre sectors).~~ Done in 9a: `DrawInterspace` throws when `ShipHoleSets` finds
  no ship set, `EnsureTheSetFillsTheHoles` checks the set's tiles against the holes, and `CentreSectorCount` places the
  centres.
- `scripts/walk/solo.mjs` copies about 375 lines of the walk's move loop: extract to `common.mjs`.
- `GameCatalog` builds every expansion in a static initializer: a new `Expansion` member without a switch arm
  breaks every game.
- The robot has never taken a ship's federation token on the page (its whole games never formed a federation with a
  shuttle on a ship): owed to slice 9's full games. In a whole game one refused "Upgrade" bans upgrades for the rest of
  it, which also stops the `ship-pieces` upgrade.
- 4d minors left: a ship's piece refused gives no robot log line; `ownMines` repeats `newPlanetMines`' filter; the
  "×4" count is the box's, not what a game can use.

## Sources

- Rulebook: `GP_Exp_Rule_EN_V1_Web.pdf` (Capstone/Feuerland, English V1 web), not in the repository. Its text is
  read as `.rulebook/lost-fleet.txt` (git-ignored): `pdftotext -layout <pdf> .rulebook/lost-fleet.txt`. Pages are
  cited "LF p.N".
- Pictures: already in `Frontend/Web/static/assets`. Origins: the uiqoo.kr randomizer, the Feuerland pages, and
  Board Game Arena's picture sheets (all four ships, the new faction boards, Automa ship tiles, colonization overlay).
- Cross-check only (no licence, never copy code): `boardgamers/gaia-project`,
  `docs/lost-fleet/RULES_CLARIFICATIONS.md` and `COMPONENTS.md`.
- Later-slice readings: 2 players do not use the Rebellion, solo does not use the Twilight (LF p.11); examining an
  artifact discards 6 power tokens from any areas for 1 artifact, one artifact gives a mine on asteroids with no
  Gaiaformer; the new boosters and scoring tiles are on LF p.14 (the Gaiaformer booster does not count retired ones,
  "planet types" counts up to 11); Automa difficulty VP: Automalein 0, Automa 15, Automächtig 20, Ultoma 25,
  Alptrauma 10.
