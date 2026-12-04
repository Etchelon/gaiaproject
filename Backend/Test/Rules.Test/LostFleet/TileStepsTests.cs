using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Logic.LostFleet;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.LostFleet
{
	/// <summary>The game and the board the tests of the new tiles play on, and the tiles every Lost Fleet rule test is created with.</summary>
	public class TileStepsTests
	{
		[Fact]
		[Trait("Kind", "Other")]
		public void TheBoardHoldsThePlanetsTheTileTestsUse()
		{
			// The spaces the tile tests name, read from the board of Boards.LostFleet(2): a change of the board fails here
			var g = TileSteps.Start();

			void Space(string hexId, PlanetType? planet, TileKind kind)
			{
				var hex = g.Hex(hexId);
				g.Expect($"planet on {hexId}", planet, hex.PlanetType);
				g.Expect($"tile of {hexId}", kind, hex.TileKind);
			}

			void Planet(string hexId, TileKind kind)
			{
				var hex = g.Hex(hexId);
				g.Expect($"a planet on {hexId}", true, hex.PlanetType.HasValue);
				g.Expect($"tile of {hexId}", kind, hex.TileKind);
			}

			Space("1-10", PlanetType.Transdim, TileKind.SpaceSector);
			Space("2-17", PlanetType.Transdim, TileKind.SpaceSector);
			Space("4-0", PlanetType.Titanium, TileKind.SpaceSector);
			Space("4-4", PlanetType.Oxide, TileKind.SpaceSector);
			Space("3-10", PlanetType.Titanium, TileKind.SpaceSector);
			Space("3-14", null, TileKind.SpaceSector);
			Space("I2-0", PlanetType.Asteroids, TileKind.Interspace);
			Space("I6-0", PlanetType.Asteroids, TileKind.Interspace);
			Space("I4-0", PlanetType.Protoplanet, TileKind.Interspace);
			Space("5outlined-0", PlanetType.Ice, TileKind.SpaceSector);
			Space("11a-0", PlanetType.Protoplanet, TileKind.DeepSpace);
			Space("11a-1", PlanetType.Asteroids, TileKind.DeepSpace);
			Space("12b-1", PlanetType.Asteroids, TileKind.DeepSpace);
			Space("12b-0", null, TileKind.DeepSpace);
			Space("13a-1", PlanetType.Asteroids, TileKind.DeepSpace);
			Space("14b-2", PlanetType.Asteroids, TileKind.DeepSpace);
			Planet("7outlined-12", TileKind.SpaceSector);
			Planet("2-0", TileKind.SpaceSector);
			Planet("6outlined-14", TileKind.SpaceSector);
			g.Expect("spaces with asteroids on the map", 8, g.Game.BoardState.Map.Hexes.Count(h => h.PlanetType == PlanetType.Asteroids));

			int Distance(string from, string to) => AutomaSelection.Distance(g.Hex(from), g.Hex(to));
			g.Expect("distance 1-10 to 1-7", 1, Distance("1-10", "1-7"));
			g.Expect("distance 2-17 to 1-7", 3, Distance("2-17", "1-7"));
			g.Expect("distance 2-17 to 3-16", 4, Distance("2-17", "3-16"));
			g.Expect("distance I2-0 to 3-16", 1, Distance("I2-0", "3-16"));
			g.Expect("distance 4-0 to 3-16", 1, Distance("4-0", "3-16"));
			g.Expect("distance 3-14 to 3-16", 1, Distance("3-14", "3-16"));
			g.Expect("distance 12b-1 to 3-16", 3, Distance("12b-1", "3-16"));
			g.Expect("distance 12b-0 to 3-16", 2, Distance("12b-0", "3-16"));
			g.Expect("distance I4-0 to 5outlined-0", 1, Distance("I4-0", "5outlined-0"));
			g.Expect("distance 11a-0 to 11a-1", 1, Distance("11a-0", "11a-1"));
			g.Expect("distance 7outlined-12 to 3-16", 7, Distance("7outlined-12", "3-16"));
			g.Expect("distance 2-0 to 3-16", 8, Distance("2-0", "3-16"));
			g.Expect("distance 6outlined-14 to 3-16", 9, Distance("6outlined-14", "3-16"));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ALostFleetGameOfTheRuleTestsHasItsTilesNamed()
		{
			var reversed = Enumerable.Reverse(Boards.LostFleetBoosters).ToArray();

			ExpectTiles(RuleGame.StartLostFleet(Race.Terrans, Race.Xenos), Boards.LostFleetBoosters);
			ExpectTiles(RuleGame.StartLostFleetSolo(Race.Terrans, Race.Itars), Boards.LostFleetBoosters);
			ExpectTiles(RuleGame.StartLostFleet(s => s.RoundBoosters = reversed, Race.Terrans, Race.Xenos), reversed);
			ExpectTiles(RuleGame.StartLostFleetSolo(s => s.RoundBoosters = reversed, Race.Terrans, Race.Itars), reversed);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheTileGameGivesEachRaceItsBooster()
		{
			var g = TileSteps.StartWithBoosters(
				RoundBoosterType.TerraformActionGainCredits, RoundBoosterType.GainOreGainKnowledge,
				RoundBoosterType.GainCreditsGainQic, RoundBoosterType.GainPowerTokensGainOre, RoundBoosterType.BoostRangeGainPower);

			g.Expect("round", 1, g.Game.Rounds.CurrentRound);
			g.Expect("active race", Race.Terrans, g.ActiveRace);
			g.Expect("booster of the Terrans", RoundBoosterType.TerraformActionGainCredits, Holding(g, Race.Terrans));
			g.Expect("booster of the Xenos", RoundBoosterType.GainOreGainKnowledge, Holding(g, Race.Xenos));
			Assert.Equal(
				new[] { RoundBoosterType.GainCreditsGainQic, RoundBoosterType.GainPowerTokensGainOre, RoundBoosterType.BoostRangeGainPower },
				g.Game.BoardState.RoundBoosters.AvailableRoundBooster.Where(b => !b.IsTaken).Select(b => b.Id));
			Assert.Equal(new[] { "1-7", "3-16" }, MinesOf(g, Race.Terrans));
			Assert.Equal(new[] { "1-8", "2-10", "3-18" }, MinesOf(g, Race.Xenos));

			var start = TileSteps.Start();
			start.Expect("booster of the Terrans in Start", RoundBoosterType.GainPowerTokensGainOre, Holding(start, Race.Terrans));
			start.Expect("booster of the Xenos in Start", RoundBoosterType.GainOreGainKnowledge, Holding(start, Race.Xenos));
			var terrans = start.Player(Race.Terrans);
			var shuttles = LostFleetRules.ShuttlesLeft(start.Game, terrans);
			TileSteps.WithShuttle(start, Race.Terrans, Spaceship.TFMars);
			start.Expect("shuttles left of the Terrans after WithShuttle", shuttles - 1, LostFleetRules.ShuttlesLeft(start.Game, start.Player(Race.Terrans)));
			start.Expect("VP of the Terrans passing with no booster of VP", 0, TileSteps.PassingVp(start));
		}

		private static void ExpectTiles(RuleGame g, RoundBoosterType[] boosters)
		{
			var scoring = g.Game.BoardState.ScoringBoard;
			Assert.Equal(Boards.LostFleetRoundTiles, scoring.ScoringTiles.OrderBy(t => t.RoundNumber).Select(t => t.Id));
			Assert.Equal(Boards.LostFleetFinalTiles, new[] { scoring.FinalScoring1.Id, scoring.FinalScoring2.Id });
			Assert.Equal(boosters, g.Game.BoardState.RoundBoosters.AvailableRoundBooster.Select(b => b.Id));
		}

		private static RoundBoosterType Holding(RuleGame g, Race race)
		{
			var playerId = g.Player(race).Id;
			return g.Game.BoardState.RoundBoosters.AvailableRoundBooster.Single(b => b.PlayerId == playerId).Id;
		}

		private static string[] MinesOf(RuleGame g, Race race)
		{
			var playerId = g.Player(race).Id;
			return g.Game.BoardState.Map.Hexes
				.Where(h => h.Buildings.Any(b => b.PlayerId == playerId && b.Type == BuildingType.Mine))
				.Select(h => h.Id)
				.OrderBy(id => id, System.StringComparer.Ordinal)
				.ToArray();
		}
	}
}
