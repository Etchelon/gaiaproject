using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Decisions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using Rules.Test.Technology;
using Xunit;
using static Rules.Test.Races.RaceSteps;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The action of the Tinkeroids' planetary institute. LF p.13, "Appendix I: New Factions": "Planetary Institute: Once per
	/// round, you may use the action on your current Tinkering tile as an ACTION." The example tile "lets them perform 1 'Build a
	/// Mine' action with 1 free terraforming step". LF art Races/Tinkering: each tile is an orange octagon, a special action
	/// (RB p.16: "Each special action can be used only once per round"): 1terra, 4pw and q for rounds 1-3, 3terra, 3k and 2q for
	/// rounds 4-6.
	///
	/// The author's calls: 3terra is a "Build a Mine" with 3 free steps, those not needed lost (call 7, RB p.23); the owed mine
	/// follows the Space Giants' special action (call 8); only the Tinkeroids use the action (call 10).
	///
	/// The games: Boards.LostFleet(2), the Tinkeroids first with their institute on I2-0, the Terrans second on 1-7 and 3-16,
	/// with the terraforming row R of TerraformingBoardTests: against the Terrans the Tinkeroids' 3-step types are Terra, Swamp
	/// and Desert, the other four take 1 step (LF p.7-8). Terraformation is at level 0, so a step costs 3 ore (RB p.11); a mine
	/// costs 1 ore and 2 credits (RB p.11). The round tiles of rounds 1 and 4 score trading stations and Gaia planets
	/// (Boards.LostFleetRoundTiles): a mine scores nothing from them.
	/// </summary>
	public class TinkeroidsTileActionTests
	{
		/// <summary>The row the tests dictate: the seven standard types in the order of PlanetType.</summary>
		private static readonly PlanetType[] R =
		{
			PlanetType.Terra, PlanetType.Swamp, PlanetType.Desert, PlanetType.Oxide, PlanetType.Titanium, PlanetType.Volcanic, PlanetType.Ice,
		};

		/// <summary>The Tinkeroids' 1-step types with R against the Terrans (LF p.7-8).</summary>
		private static readonly PlanetType[] OneStepTypes = { PlanetType.Oxide, PlanetType.Titanium, PlanetType.Volcanic, PlanetType.Ice };

		/// <summary>LF art Races/Tinkering: 3terra, 3k and 2q, with the dots "4 5 6" lit.</summary>
		private static readonly TinkeringTileType[] RoundsFourToSix =
		{
			TinkeringTileType.MineWithThreeFreeSteps, TinkeringTileType.ThreeKnowledge, TinkeringTileType.TwoQic,
		};

		/// <summary>
		/// The target of the rollback's round 2 mine: a free Titanium planet, a 1-step type, in range of the Tinkeroids'
		/// institute on I2-0 with no Q.I.C. It was found in the live game right after the tile's action, among the hexes
		/// MapService.GetHexesColonizableBy gives the Tinkeroids, keeping the free planets of a 1-step type, neither asteroids
		/// nor Gaia, with no more Q.I.C. required than they hold: the only one requiring none. The test checks it is still
		/// among them, so that a change of the map fails plainly.
		/// </summary>
		private const string OneStepPlanetInReach = "4-0";

		[Theory]
		[Trait("Rule", "LF-FACTION-22")]
		[InlineData(TinkeringTileType.MineWithOneFreeStep, PlanetType.Oxide, 1, 0)]
		[InlineData(TinkeringTileType.MineWithOneFreeStep, PlanetType.Swamp, 7, 0)]
		[InlineData(TinkeringTileType.MineWithOneFreeStep, PlanetType.Protoplanet, 7, 6)]
		[InlineData(TinkeringTileType.MineWithThreeFreeSteps, PlanetType.Oxide, 1, 0)]
		[InlineData(TinkeringTileType.MineWithThreeFreeSteps, PlanetType.Swamp, 1, 0)]
		[InlineData(TinkeringTileType.MineWithThreeFreeSteps, PlanetType.Protoplanet, 1, 6)]
		public void AMineTileBuildsAMineWithItsFreeSteps(TinkeringTileType tile, PlanetType planet, int ore, int vp)
		{
			// The steps beyond the free ones are paid at 3 ore each, then the mine's 1 ore and 2 credits (RB p.11); steps not
			// needed are lost (RB p.23). A protoplanet takes 3 steps and its mine scores 6 VP (LF p.10)
			var g = WithTile(tile);
			var target = NewFactionPlayTests.ColonizableFrom(g, Race.Tinkeroids, planet);
			g.Edit(Race.Tinkeroids, Rich);
			var points = g.Player(Race.Tinkeroids).State.Points;

			g.Play(Race.Tinkeroids, UseTile());
			g.Play(Race.Tinkeroids, MineOn(target));

			var tinkeroids = g.Player(Race.Tinkeroids).State;
			g.Expect($"structure on the {planet} planet", BuildingType.Mine, g.Hex(target).Buildings.Single().Type);
			g.Expect("Tinkeroids' ore paid", ore, 20 - tinkeroids.Resources.Ores);
			g.Expect("Tinkeroids' credits paid", 2, 20 - tinkeroids.Resources.Credits);
			g.Expect("Tinkeroids' VP gained", vp, tinkeroids.Points - points);
			g.Expect("Tinkeroids' free steps after the mine", null, tinkeroids.TempTerraformationSteps);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void WithoutATileTheSamePlanetCostsItsSteps()
		{
			// The comparison of the table: the 1-step planet without the tile pays its step, 3 ore, and the mine's 1 ore
			var g = WithTile(TinkeringTileType.OneQic);
			var target = NewFactionPlayTests.ColonizableFrom(g, Race.Tinkeroids, PlanetType.Oxide);
			g.Edit(Race.Tinkeroids, Rich);

			g.Play(Race.Tinkeroids, MineOn(target));

			g.Expect("Tinkeroids' ore paid", 4, 20 - g.Player(Race.Tinkeroids).State.Resources.Ores);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-22")]
		public void NotOnAsteroidsNorAGaiaPlanet()
		{
			// Call 8: asteroids and a Gaia planet take no terraforming, so the free step cannot go there. A Gaiaformer is
			// available, so the asteroids are refused for the step, not for the Gaiaformer (LF p.10)
			var asteroids = WithTile(TinkeringTileType.MineWithOneFreeStep);
			var asteroidsHex = NewFactionPlayTests.ColonizableFrom(asteroids, Race.Tinkeroids, PlanetType.Asteroids);
			asteroids.Edit(Race.Tinkeroids, state =>
			{
				Rich(state);
				var gaiaformer = state.Gaiaformers.First();
				(gaiaformer.Unlocked, gaiaformer.Available) = (true, true);
			});
			asteroids.Play(Race.Tinkeroids, UseTile());
			Clean(asteroids, asteroids.Refuses(Race.Tinkeroids, MineOn(asteroidsHex), "Asteroids take no terraforming"));

			var gaia = WithTile(TinkeringTileType.MineWithOneFreeStep);
			var gaiaHex = NewFactionPlayTests.ColonizableFrom(gaia, Race.Tinkeroids, PlanetType.Gaia);
			gaia.Edit(Race.Tinkeroids, Rich);
			gaia.Play(Race.Tinkeroids, UseTile());
			Clean(gaia, gaia.Refuses(Race.Tinkeroids, MineOn(gaiaHex), "A Gaia planet takes no terraforming"));
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-22")]
		public void NothingElseUntilItsMineIsBuilt()
		{
			// Call 8: the tile's action is a "Build a Mine" action (LF p.13): until the mine stands, nothing but free actions
			var g = WithTile(TinkeringTileType.MineWithOneFreeStep);
			var target = NewFactionPlayTests.ColonizableFrom(g, Race.Tinkeroids, PlanetType.Oxide);
			g.Edit(Race.Tinkeroids, state =>
			{
				Rich(state);
				state.Resources.Knowledge = 4;
			});
			g.Play(Race.Tinkeroids, UseTile());

			Clean(g, g.Refuses(Race.Tinkeroids, new ResearchTechnologyAction { TrackId = ResearchTrackType.Economy }, "Your action is not over"));

			g.Play(Race.Tinkeroids, MineOn(target));
			g.Expect($"structure on {target}", BuildingType.Mine, g.Hex(target).Buildings.Single().Type);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-22")]
		public void TheFreeStepsScoreAsSteps()
		{
			// Call 8, as for the Space Giants: the free steps are terraforming steps. LF art ADVter: 2 VP for each step taken.
			// 1terra on a 1-step planet: 1 step, 2 VP. 3terra on a 3-step planet: 3 steps, 6 VP; on a 1-step planet only the
			// step needed is taken, the other two are lost (RB p.23): 2 VP
			ExpectStepPoints(TinkeringTileType.MineWithOneFreeStep, PlanetType.Oxide, 2);
			ExpectStepPoints(TinkeringTileType.MineWithThreeFreeSteps, PlanetType.Swamp, 6);
			ExpectStepPoints(TinkeringTileType.MineWithThreeFreeSteps, PlanetType.Oxide, 2);
		}

		[Theory]
		[Trait("Rule", "LF-FACTION-22")]
		[InlineData(4, 2, 0, 0, 6, 0)]
		[InlineData(1, 5, 0, 0, 3, 3)]
		public void ChargeFourPower(int bowl1, int bowl2, int bowl3, int expected1, int expected2, int expected3)
		{
			// RB p.9: each power charged moves a token from area I to area II; when area I is empty, from area II to area III
			var g = WithTile(TinkeringTileType.ChargeFourPower);
			g.Edit(Race.Tinkeroids, state =>
			{
				var power = state.Resources.Power;
				(power.Bowl1, power.Bowl2, power.Bowl3) = (bowl1, bowl2, bowl3);
			});

			g.Play(Race.Tinkeroids, UseTile());

			var after = g.Player(Race.Tinkeroids).State.Resources.Power;
			g.Expect("Tinkeroids' power areas I / II / III", $"{expected1} / {expected2} / {expected3}", $"{after.Bowl1} / {after.Bowl2} / {after.Bowl3}");
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-22")]
		public void TheResourceTilesGiveTheirResources()
		{
			// LF art Races/Tinkering: q gives 1 Q.I.C. (rounds 1-3), 2q 2 Q.I.C. and 3k 3 knowledge (rounds 4-6)
			var oneQic = WithTile(TinkeringTileType.OneQic);
			var qic = oneQic.Player(Race.Tinkeroids).State.Resources.Qic;
			oneQic.Play(Race.Tinkeroids, UseTile());
			oneQic.Expect("Q.I.C. gained by q", 1, oneQic.Player(Race.Tinkeroids).State.Resources.Qic - qic);

			var twoQic = WithTile(TinkeringTileType.TwoQic);
			qic = twoQic.Player(Race.Tinkeroids).State.Resources.Qic;
			twoQic.Play(Race.Tinkeroids, UseTile());
			twoQic.Expect("Q.I.C. gained by 2q", 2, twoQic.Player(Race.Tinkeroids).State.Resources.Qic - qic);

			var knowledge = WithTile(TinkeringTileType.ThreeKnowledge).Edit(Race.Tinkeroids, state => state.Resources.Knowledge = 5);
			knowledge.Play(Race.Tinkeroids, UseTile());
			knowledge.Expect("knowledge after 3k from 5", 8, knowledge.Player(Race.Tinkeroids).State.Resources.Knowledge);

			// RB p.10: "you cannot have more than 15 ore, 15 knowledge, and 30 credits"
			var capped = WithTile(TinkeringTileType.ThreeKnowledge).Edit(Race.Tinkeroids, state => state.Resources.Knowledge = 14);
			capped.Play(Race.Tinkeroids, UseTile());
			capped.Expect("knowledge after 3k from 14", 15, capped.Player(Race.Tinkeroids).State.Resources.Knowledge);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-22")]
		public void OnceARound()
		{
			// LF p.13: "Once per round"
			var g = WithTile(TinkeringTileType.ChargeFourPower);
			g.Play(Race.Tinkeroids, UseTile());
			g.Play(Race.Tinkeroids, new PassTurnAction());
			PassUntilTurnOf(g, Race.Tinkeroids);

			Clean(g, g.Refuses(Race.Tinkeroids, UseTile(), "already used your tinkering tile"));

			// The next round, with its own tile
			g.SkipToDecision(PendingDecisionType.ChooseTinkeringTile, 2);
			g.Play(Race.Tinkeroids, Choose(TinkeringTileType.OneQic));
			PassUntilTurnOf(g, Race.Tinkeroids);
			var qic = g.Player(Race.Tinkeroids).State.Resources.Qic;
			g.Play(Race.Tinkeroids, UseTile());
			g.Expect("Q.I.C. gained in round 2", 1, g.Player(Race.Tinkeroids).State.Resources.Qic - qic);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-22")]
		public void ItIsTheTurnsAction()
		{
			// RB p.16: "A special action cannot be combined with another special, power, or Q.I.C. action"; it is the turn's
			// action, with free actions before or after it
			var g = WithTile(TinkeringTileType.OneQic).Edit(Race.Tinkeroids, state => state.Resources.Knowledge = 4);
			g.Play(Race.Tinkeroids, UseTile());
			Clean(g, g.Refuses(Race.Tinkeroids, new ResearchTechnologyAction { TrackId = ResearchTrackType.Economy }, "already taken this turn's action"));

			var mined = WithTile(TinkeringTileType.OneQic);
			var target = NewFactionPlayTests.ColonizableFrom(mined, Race.Tinkeroids, PlanetType.Oxide);
			mined.Edit(Race.Tinkeroids, Rich);
			mined.Play(Race.Tinkeroids, MineOn(target));
			Clean(mined, mined.Refuses(Race.Tinkeroids, UseTile(), "already taken this turn's action"));
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-22")]
		public void RefusedWhenItCannotBeUsed()
		{
			// Call 10: GameManager checks no race for an institute action, so the action refuses another faction itself
			var terrans = WithTile(TinkeringTileType.ChargeFourPower);
			terrans.Play(Race.Tinkeroids, Pass(FreeBooster(terrans)));
			Clean(terrans, terrans.Refuses(Race.Terrans, UseTile(), "Only the Tinkeroids"));

			var noTile = WithTile(TinkeringTileType.ChargeFourPower).Edit(Race.Tinkeroids, state => state.CurrentTinkeringTile = null);
			Clean(noTile, noTile.Refuses(Race.Tinkeroids, UseTile(), "no tinkering tile in play"));

			// LF p.13: the action is the planetary institute's
			var noInstitute = WithTile(TinkeringTileType.ChargeFourPower).Edit(Race.Tinkeroids, state => state.Buildings.PlanetaryInstitute = false);
			Clean(noInstitute, noInstitute.Refuses(Race.Tinkeroids, UseTile(), "planetary institute"));

			// A player has 8 mines (RB p.4): the mine the tile owes could never be built
			var noMine = WithTile(TinkeringTileType.MineWithOneFreeStep).Edit(Race.Tinkeroids, state => state.Buildings.Mines = 8);
			Clean(noMine, noMine.Refuses(Race.Tinkeroids, UseTile(), "no mines left"));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void RefusedOutOfTurn()
		{
			// The action is the turn's action (LF p.13, "as an ACTION"). Out of their turn the Tinkeroids are still the active
			// player for a decision, such as an offer of power, and GameManager leaves a move made then to its handler: the
			// handler refuses it, and the institute of the player whose turn it is stays unused
			var g = OfferPowerOutOfTurn(WithTile(TinkeringTileType.OneQic), Race.Tinkeroids);

			Clean(g, g.Refuses(Race.Tinkeroids, UseTile(), "It is not your turn"));
			g.Expect("Terrans' institute used", false, g.Player(Race.Terrans).Actions.HasUsedPlanetaryInstitute);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-22")]
		public void AnUnusedTileIsLost()
		{
			// LF p.13: "At the end of the round, remove that tile from play (each tile is only used once)", used or not
			var g = WithTile(TinkeringTileType.ChargeFourPower);
			g.Play(Race.Tinkeroids, Pass(FreeBooster(g)));
			g.Play(Race.Terrans, Pass(FreeBooster(g)));

			g.SkipToDecision(PendingDecisionType.ChooseTinkeringTile, 2);

			var tinkeroids = g.Player(Race.Tinkeroids).State;
			g.Expect("Tinkeroids' current tile at round 2's choice", null, tinkeroids.CurrentTinkeringTile);
			g.Expect("4pw among the Tinkeroids' tiles", false, tinkeroids.TinkeringTiles!.Contains(TinkeringTileType.ChargeFourPower));
			var decision = Assert.IsType<ChooseTinkeringTileDecision>(g.Player(Race.Tinkeroids).Actions.PendingDecision);
			g.Expect("4pw offered in round 2", false, decision.Tiles.Contains(TinkeringTileType.ChargeFourPower));

			// Only the tile of round 2 gives an action: q's Q.I.C., and no power charged
			g.Play(Race.Tinkeroids, Choose(TinkeringTileType.OneQic));
			PassUntilTurnOf(g, Race.Tinkeroids);
			var before = g.Player(Race.Tinkeroids).State.Resources;
			var (qic, bowl1) = (before.Qic, before.Power.Bowl1);
			g.Play(Race.Tinkeroids, UseTile());
			var after = g.Player(Race.Tinkeroids).State.Resources;
			g.Expect("Q.I.C. gained by round 2's tile", 1, after.Qic - qic);
			g.Expect("Tinkeroids' power area I after round 2's tile", bowl1, after.Power.Bowl1);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheOfferNamesTheTile()
		{
			// Call 6: the offer reads "PI - Tinkering: <tile name>"; there is nothing to offer before the round's choice
			var g = RuleGame.StartLostFleet(s => s.TerraformingRow = R, Race.Tinkeroids, Race.Terrans)
				.SkipSetupWithDefaultsUntil(PendingDecisionType.ChooseTinkeringTile);
			g.Expect("the institute's action before the choice", null, RaceUtils.GetPlanetaryInstituteActionInfo(g.Player(Race.Tinkeroids))?.Name);

			g.Play(Race.Tinkeroids, Choose(TinkeringTileType.ChargeFourPower));

			var info = RaceUtils.GetPlanetaryInstituteActionInfo(g.Player(Race.Tinkeroids));
			g.Expect("the institute's action", ActionType.TinkeroidsUseTinkeringTile, info?.Id);
			g.Expect("the institute's action's name", "Tinkering: Charge 4 power", info?.Name);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ARollbackReplaysTheTileAction()
		{
			// A rollback replays the stored moves from the game's start without validation, and nothing a shortcut arranged is
			// in that start: every move here is played, none arranged
			var g = RuleGame.StartLostFleet(s => s.TerraformingRow = R, Race.Tinkeroids, Race.Terrans)
				.SkipSetupWithDefaultsUntil(PendingDecisionType.ChooseTinkeringTile);
			g.Play(Race.Tinkeroids, Choose(TinkeringTileType.OneQic));
			var choice = g.Game.Actions.Last().Id;
			var qicAtTheChoice = g.Player(Race.Tinkeroids).State.Resources.Qic;
			g.Play(Race.Tinkeroids, UseTile());
			var useTile = g.Game.Actions.Last().Id;
			var qicAfterTheTile = g.Player(Race.Tinkeroids).State.Resources.Qic;
			g.Play(Race.Tinkeroids, new PassTurnAction());
			g.Play(Race.Terrans, Pass(FreeBooster(g)));

			var atTheChoice = TinkeroidsIn(g.GameAtAction(choice));
			var atTheTile = TinkeroidsIn(g.GameAtAction(useTile));
			g.Expect("Q.I.C. gained by q, replayed", 1, atTheTile.State.Resources.Qic - atTheChoice.State.Resources.Qic);
			g.Expect("Q.I.C. at the choice, replayed and live", qicAtTheChoice, atTheChoice.State.Resources.Qic);
			g.Expect("Q.I.C. after the tile, replayed and live", qicAfterTheTile, atTheTile.State.Resources.Qic);
			g.Expect("institute used after the tile, replayed", true, atTheTile.Actions.HasUsedPlanetaryInstitute);

			// Round 2: the mine tile, its mine on a planet the live game offers
			g.SkipToDecision(PendingDecisionType.ChooseTinkeringTile, 2);
			g.Play(Race.Tinkeroids, Choose(TinkeringTileType.MineWithOneFreeStep));
			PassUntilTurnOf(g, Race.Tinkeroids);
			g.Play(Race.Tinkeroids, UseTile());

			var tinkeroids = g.Player(Race.Tinkeroids);
			var candidates = new MapService(g.Game.BoardState.Map).GetHexesColonizableBy(tinkeroids)
				.Where(c => c.hex.PlanetType is { } type && OneStepTypes.Contains(type) && c.hex.Buildings.Count == 0
					&& c.hex.PlanetType != PlanetType.Asteroids && c.hex.ActualPlanetType != PlanetType.Gaia
					&& c.requiredQics <= tinkeroids.State.Resources.Qic)
				.Select(c => c.hex.Id)
				.ToList();
			g.Expect("a free 1-step planet in reach", true, candidates.Any());
			g.Expect($"{OneStepPlanetInReach} in reach (candidates: {string.Join(", ", candidates)})", true, candidates.Contains(OneStepPlanetInReach));

			g.Play(Race.Tinkeroids, MineOn(OneStepPlanetInReach));
			var mine = g.Game.Actions.Last().Id;
			var live = g.Player(Race.Tinkeroids);
			var liveHex = g.Hex(OneStepPlanetInReach);

			var replayed = g.GameAtAction(mine);
			var atTheMine = TinkeroidsIn(replayed);
			var hex = replayed.BoardState.Map.Hexes.Single(h => h.Id == OneStepPlanetInReach);
			g.Expect("Tinkeroids' resources, replayed and live", Describe(live.State), Describe(atTheMine.State));
			g.Expect("Tinkeroids' mines, replayed and live", live.State.Buildings.Mines, atTheMine.State.Buildings.Mines);
			g.Expect($"the structure on {OneStepPlanetInReach}, replayed and live", Structures(liveHex), Structures(hex));
			g.Expect($"the structure on {OneStepPlanetInReach}", $"{BuildingType.Mine} of {atTheMine.Id}", Structures(hex));
			g.Expect("Tinkeroids' free steps, replayed", null, atTheMine.State.TempTerraformationSteps);
			g.Expect("institute used in round 2, replayed", true, atTheMine.Actions.HasUsedPlanetaryInstitute);
		}

		private static RuleGame WithTile(TinkeringTileType tile)
		{
			// The tile chosen at the start of round 1, or of round 4 for a tile of rounds 4-6 (LF art Races/Tinkering)
			var g = RuleGame.StartLostFleet(s => s.TerraformingRow = R, Race.Tinkeroids, Race.Terrans)
				.SkipSetupWithDefaultsUntil(PendingDecisionType.ChooseTinkeringTile);
			if (RoundsFourToSix.Contains(tile))
			{
				g.SkipToDecision(PendingDecisionType.ChooseTinkeringTile, 4);
			}
			g.Play(Race.Tinkeroids, Choose(tile));
			return g;
		}

		private static void ExpectStepPoints(TinkeringTileType tile, PlanetType planet, int vp)
		{
			var g = TechSteps.GiveAdvancedTile(WithTile(tile), Race.Tinkeroids, AdvancedTechnologyTileType.Passive2PointsPerTerraformingStep);
			var target = NewFactionPlayTests.ColonizableFrom(g, Race.Tinkeroids, planet);
			g.Edit(Race.Tinkeroids, Rich);
			var points = g.Player(Race.Tinkeroids).State.Points;

			g.Play(Race.Tinkeroids, UseTile());
			g.Play(Race.Tinkeroids, MineOn(target));

			g.Expect($"VP of {tile} on the {planet} planet", vp, g.Player(Race.Tinkeroids).State.Points - points);
		}

		private static TinkeroidsUseTinkeringTileAction UseTile() => new();

		private static ChooseTinkeringTileAction Choose(TinkeringTileType tile) => new() { Tile = tile };

		/// <summary>20 ore, 20 credits and 4 Q.I.C., more than any mine of these tests needs.</summary>
		private static void Rich(PlayerState state)
		{
			(state.Resources.Ores, state.Resources.Credits, state.Resources.Qic) = (20, 20, 4);
		}

		private static PlayerInGame TinkeroidsIn(GaiaProjectGame game) => game.Players.Single(p => p.RaceId == Race.Tinkeroids);

		private static string Describe(PlayerState state)
		{
			var r = state.Resources;
			return $"ore {r.Ores}, credits {r.Credits}, knowledge {r.Knowledge}, Q.I.C. {r.Qic}, power {r.Power.Bowl1}/{r.Power.Bowl2}/{r.Power.Bowl3}";
		}

		private static string Structures(Hex hex) => string.Join(", ", hex.Buildings.Select(b => $"{b.Type} of {b.PlayerId}"));

		private static void Clean(RuleGame g, Refusal refusal) => g.Expect("refused without an exception", true, refusal.Clean);
	}
}
