using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using Rules.Test.Technology;
using Xunit;
using static Rules.Test.Races.RaceSteps;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The Space Giants' special action of The Lost Fleet. LF p.11, "7) Special Actions": "The Space Giants and the Gleens each
	/// have a special action on their Exploration board that they can use once per round. You cannot combine this special
	/// action with another action. ... Space Giants: The Space Giants' special action allows you to perform a 'Build a Mine'
	/// action with exactly 2 free terraforming steps, in order to make a planet habitable. You can, if you need to, pay extra
	/// ore to add the third terraforming step." LF p.13: "When terraforming a standard planet, you require 2 terraforming
	/// steps." LF art Races/Exploration/SpaceGiants.webp: the red octagon of a special action with two terraforming steps.
	///
	/// The games: Boards.LostFleet(2) in round 1, the Space Giants first with their starting mine on the protoplanet I4-0, the
	/// Terrans second on 1-7 and 3-16. Terraformation is at level 0, so a step costs 3 ore (RB p.11); a mine costs 1 ore and 2
	/// credits (RB p.11). The Ice planet 5outlined-0 is next to I4-0. Round 1's tile scores trading stations: a mine scores
	/// nothing from it (Boards.LostFleetRoundTiles).
	/// </summary>
	public class SpaceGiantsSpecialActionTests
	{
		private const string IceNextToTheStart = "5outlined-0";

		[Fact]
		[Trait("Rule", "LF-FACTION-18")]
		public void AStandardPlanetTakesNoOre()
		{
			// 10 ore and 10 credits, more than either mine needs. LF p.11, p.13: the 2 steps a standard planet needs are both
			// free, so only the mine's 1 ore and 2 credits are paid
			var g = Start().Edit(Race.SpaceGiants, Rich);
			var points = g.Player(Race.SpaceGiants).State.Points;
			g.Play(Race.SpaceGiants, Special);
			g.Expect("Space Giants' free steps", 2, g.Player(Race.SpaceGiants).State.TempTerraformationSteps);
			g.Play(Race.SpaceGiants, MineOn(IceNextToTheStart));

			g.Expect($"the structure on {IceNextToTheStart}", BuildingType.Mine, g.Hex(IceNextToTheStart).Buildings.Single().Type);
			g.Expect("Space Giants' ore left", 9, g.Player(Race.SpaceGiants).State.Resources.Ores);
			g.Expect("Space Giants' credits left", 8, g.Player(Race.SpaceGiants).State.Resources.Credits);
			g.Expect("Space Giants' free steps after the mine", null, g.Player(Race.SpaceGiants).State.TempTerraformationSteps);
			g.Expect("Space Giants' points", points, g.Player(Race.SpaceGiants).State.Points);

			// Without the special action the same mine pays its 2 steps: 6 ore, then the mine's 1 ore and 2 credits
			var usual = Start().Edit(Race.SpaceGiants, Rich);
			usual.Play(Race.SpaceGiants, MineOn(IceNextToTheStart));
			usual.Expect("Space Giants' ore left without the special action", 3, usual.Player(Race.SpaceGiants).State.Resources.Ores);
			usual.Expect("Space Giants' credits left without the special action", 8, usual.Player(Race.SpaceGiants).State.Resources.Credits);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-18")]
		public void AProtoplanetPaysTheThirdStepInOre()
		{
			// 4 ore and 10 credits. LF p.10: a protoplanet takes 3 steps and scores 6 VP. LF p.11: 2 are free, the third is
			// paid, 3 ore, then the mine's 1 ore and 2 credits
			var g = Start();
			var protoplanet = NewFactionPlayTests.ColonizableFrom(g, Race.SpaceGiants, PlanetType.Protoplanet);
			g.Edit(Race.SpaceGiants, state => (state.Resources.Ores, state.Resources.Credits) = (4, 10));
			var points = g.Player(Race.SpaceGiants).State.Points;

			g.Play(Race.SpaceGiants, Special);
			g.Play(Race.SpaceGiants, MineOn(protoplanet));

			g.Expect($"the structure on {protoplanet}", BuildingType.Mine, g.Hex(protoplanet).Buildings.Single().Type);
			g.Expect("Space Giants' ore left", 0, g.Player(Race.SpaceGiants).State.Resources.Ores);
			g.Expect("Space Giants' credits left", 8, g.Player(Race.SpaceGiants).State.Resources.Credits);
			g.Expect("Space Giants' points", points + 6, g.Player(Race.SpaceGiants).State.Points);

			// With 3 ore the third step leaves none for the mine: the mine is refused and stays owed
			var poor = Start();
			var target = NewFactionPlayTests.ColonizableFrom(poor, Race.SpaceGiants, PlanetType.Protoplanet);
			poor.Edit(Race.SpaceGiants, state => (state.Resources.Ores, state.Resources.Credits) = (3, 10));
			poor.Play(Race.SpaceGiants, Special);
			var refusal = poor.Refuses(Race.SpaceGiants, MineOn(target), "required 1 ores");
			poor.Expect("refused without an exception", true, refusal.Clean);
			poor.Expect("Space Giants' moves after the refusal", nameof(ActionType.ColonizePlanet), Moves(poor, Race.SpaceGiants));
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-18")]
		public void NotOnAsteroidsNorAGaiaPlanet()
		{
			// The author's call 2: asteroids and a Gaia planet take no terraforming, so the free steps cannot go there. A
			// Gaiaformer is available, so the asteroids are refused for the steps, not for the Gaiaformer (LF p.10)
			var asteroids = Start().Edit(Race.SpaceGiants, Rich);
			var asteroidsHex = NewFactionPlayTests.ColonizableFrom(asteroids, Race.SpaceGiants, PlanetType.Asteroids);
			asteroids.Edit(Race.SpaceGiants, state =>
			{
				var gaiaformer = state.Gaiaformers.First();
				(gaiaformer.Unlocked, gaiaformer.Available) = (true, true);
			});
			asteroids.Play(Race.SpaceGiants, Special);
			var onAsteroids = asteroids.Refuses(Race.SpaceGiants, MineOn(asteroidsHex), "Asteroids take no terraforming");
			asteroids.Expect("refused without an exception", true, onAsteroids.Clean);

			// 2 Q.I.C., what a Gaia planet costs the Space Giants (LF p.13)
			var gaia = Start().Edit(Race.SpaceGiants, state =>
			{
				Rich(state);
				state.Resources.Qic = 2;
			});
			var gaiaHex = NewFactionPlayTests.ColonizableFrom(gaia, Race.SpaceGiants, PlanetType.Gaia);
			gaia.Play(Race.SpaceGiants, Special);
			var onGaia = gaia.Refuses(Race.SpaceGiants, MineOn(gaiaHex), "A Gaia planet takes no terraforming");
			gaia.Expect("refused without an exception", true, onGaia.Clean);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-18")]
		public void OnceARound()
		{
			var g = Start().Edit(Race.SpaceGiants, Rich);
			g.Play(Race.SpaceGiants, Special);
			g.Play(Race.SpaceGiants, MineOn(IceNextToTheStart));
			g.Play(Race.SpaceGiants, new PassTurnAction());
			PassUntilTurnOf(g, Race.SpaceGiants);

			var refusal = g.Refuses(Race.SpaceGiants, Special, "already used");
			g.Expect("refused without an exception", true, refusal.Clean);

			// The special action comes back with the next round
			g.SkipToRound(2);
			PassUntilTurnOf(g, Race.SpaceGiants);
			g.Play(Race.SpaceGiants, Special);
			g.Expect("Space Giants' free steps in round 2", 2, g.Player(Race.SpaceGiants).State.TempTerraformationSteps);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-18")]
		public void NothingElseUntilItsMineIsBuilt()
		{
			var g = Start().Edit(Race.SpaceGiants, state =>
			{
				Rich(state);
				state.Resources.Knowledge = 4;
			});
			g.Play(Race.SpaceGiants, Special);

			var research = g.Refuses(Race.SpaceGiants, new ResearchTechnologyAction { TrackId = ResearchTrackType.Economy }, "build the mine");
			g.Expect("research refused without an exception", true, research.Clean);
			var pass = g.Refuses(Race.SpaceGiants, Pass(FreeBooster(g)), "build the mine");
			g.Expect("passing refused without an exception", true, pass.Clean);
			g.Expect("Space Giants' moves after the refusals", nameof(ActionType.ColonizePlanet), Moves(g, Race.SpaceGiants));

			g.Play(Race.SpaceGiants, MineOn(IceNextToTheStart));
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-18")]
		public void NotAddedToAnotherAction()
		{
			// LF p.11: "You cannot combine this special action with another action." RB p.23 (booster 4): the booster's action is
			// 1 terraforming step, its mine owed
			var booster = WithTheTerraformingBooster();
			booster.Play(Race.SpaceGiants, new UseRoundBoosterAction());
			var afterTheBooster = booster.Refuses(Race.SpaceGiants, Special, "Your action is not over");
			booster.Expect("refused without an exception", true, afterTheBooster.Clean);
			booster.Expect("Space Giants' steps of the booster", 1, booster.Player(Race.SpaceGiants).State.TempTerraformationSteps);

			var special = WithTheTerraformingBooster();
			special.Play(Race.SpaceGiants, Special);
			var afterTheSpecial = special.Refuses(Race.SpaceGiants, new UseRoundBoosterAction(), "Your action is not over");
			special.Expect("refused without an exception", true, afterTheSpecial.Clean);
			special.Expect("Space Giants' free steps", 2, special.Player(Race.SpaceGiants).State.TempTerraformationSteps);

			// After the turn's action, a mine built the usual way
			var mined = Start().Edit(Race.SpaceGiants, Rich);
			mined.Play(Race.SpaceGiants, MineOn(IceNextToTheStart));
			var afterTheAction = mined.Refuses(Race.SpaceGiants, Special, "already taken");
			mined.Expect("refused without an exception", true, afterTheAction.Clean);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-18")]
		public void TheFreeStepsScoreAsSteps()
		{
			// The author's call 1: the free steps are terraforming steps. LF art ADVter: 2 VP for each step. On the Ice planet,
			// 2 steps, both free: 4 VP
			var standard = TechSteps.GiveAdvancedTile(Start(), Race.SpaceGiants, AdvancedTechnologyTileType.Passive2PointsPerTerraformingStep)
				.Edit(Race.SpaceGiants, Rich);
			var before = standard.Player(Race.SpaceGiants).State.Points;
			standard.Play(Race.SpaceGiants, Special);
			standard.Play(Race.SpaceGiants, MineOn(IceNextToTheStart));
			standard.Expect("VP for the 2 free steps", 4, standard.Player(Race.SpaceGiants).State.Points - before);

			// On a protoplanet, 3 steps, 2 of them free: 6 VP of the tile and 6 of the protoplanet (LF p.10)
			var protoplanet = TechSteps.GiveAdvancedTile(Start(), Race.SpaceGiants, AdvancedTechnologyTileType.Passive2PointsPerTerraformingStep)
				.Edit(Race.SpaceGiants, Rich);
			var target = NewFactionPlayTests.ColonizableFrom(protoplanet, Race.SpaceGiants, PlanetType.Protoplanet);
			var beforeProtoplanet = protoplanet.Player(Race.SpaceGiants).State.Points;
			protoplanet.Play(Race.SpaceGiants, Special);
			protoplanet.Play(Race.SpaceGiants, MineOn(target));
			protoplanet.Expect("VP for the protoplanet's 3 steps and the protoplanet", 12,
				protoplanet.Player(Race.SpaceGiants).State.Points - beforeProtoplanet);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void RefusedWithoutAMineLeftAndToAnotherFaction()
		{
			// The author's call 3: the mine it owes could never be built. A player has 8 mines (RB p.4)
			var g = Start().Edit(Race.SpaceGiants, state => state.Buildings.Mines = 8);
			var noMine = g.Refuses(Race.SpaceGiants, Special, "no mines left");
			g.Expect("refused without an exception", true, noMine.Clean);

			var terrans = RuleGame.StartLostFleet(Race.Terrans, Race.Xenos).SkipSetupWithDefaults();
			var ofTheTerrans = terrans.Refuses(Race.Terrans, Special, "reserved");
			terrans.Expect("refused without an exception", true, ofTheTerrans.Clean);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void RefusedOutOfTurn()
		{
			// LF p.11: the special action is the turn's action. Out of their turn the Space Giants are still the active player for
			// a decision, such as an offer of power, and GameManager leaves a move made then to its handler: the handler refuses
			// it, and the special action of the player whose turn it is stays unused
			var g = OfferPowerOutOfTurn(Start(), Race.SpaceGiants);

			var refusal = g.Refuses(Race.SpaceGiants, Special, "It is not your turn");
			g.Expect("refused without an exception", true, refusal.Clean);
			g.Expect("Terrans' special action used", false, g.Player(Race.Terrans).Actions.HasUsedRaceAction);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ARollbackReplaysTheSpecialAction()
		{
			// A rollback replays the stored moves from the game's start without validation, and nothing Edit arranged is in
			// that start: the Space Giants pay the mine's 1 ore and 2 credits with what they start with
			var g = Start();
			var ore = g.Player(Race.SpaceGiants).State.Resources.Ores;
			g.Play(Race.SpaceGiants, Special);
			g.Play(Race.SpaceGiants, MineOn(IceNextToTheStart));
			var mine = g.Game.Actions.Last().Id;
			g.Play(Race.SpaceGiants, new PassTurnAction());
			g.Play(Race.Terrans, Pass(FreeBooster(g)));

			var rolledBack = g.GameAtAction(mine);
			var giants = rolledBack.Players.Single(p => p.RaceId == Race.SpaceGiants);
			var hex = rolledBack.BoardState.Map.Hexes.Single(h => h.Id == IceNextToTheStart);
			g.Expect($"the structure on {IceNextToTheStart}", $"{BuildingType.Mine} of {giants.Id}",
				string.Join(", ", hex.Buildings.Select(b => $"{b.Type} of {b.PlayerId}")));
			g.Expect("Space Giants' free steps", null, giants.State.TempTerraformationSteps);
			g.Expect("Space Giants' special action used", true, giants.Actions.HasUsedRaceAction);
			g.Expect("Space Giants' ore", ore - 1, giants.State.Resources.Ores);
		}

		private static SpaceGiantsBuildMineAction Special => new();

		private static RuleGame Start()
		{
			return RuleGame.StartLostFleet(Race.SpaceGiants, Race.Terrans).SkipSetupWithDefaults();
		}

		/// <summary>The default starting mines, the Space Giants holding the booster of the terraforming action.</summary>
		private static RuleGame WithTheTerraformingBooster()
		{
			return RuleGame.StartLostFleet(Race.SpaceGiants, Race.Terrans).SkipSetup(
				new Dictionary<Race, string[]>
				{
					[Race.SpaceGiants] = new[] { "I4-0" },
					[Race.Terrans] = new[] { "1-7", "3-16" },
				},
				new Dictionary<Race, RoundBoosterType>
				{
					[Race.SpaceGiants] = RoundBoosterType.TerraformActionGainCredits,
					[Race.Terrans] = RoundBoosterType.GainOreGainKnowledge,
				});
		}

		/// <summary>10 ore and 10 credits, more than any mine of these tests needs.</summary>
		private static void Rich(PlayerState state)
		{
			(state.Resources.Ores, state.Resources.Credits) = (10, 10);
		}

		private static string Moves(RuleGame g, Race race) => string.Join(", ", g.Player(race).Actions.PossibleActions);
	}
}
