using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Commands;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model.Board;
using Rules.Test.Scenario;
using Rules.Test.Scoring;
using Rules.Test.Technology;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The game of the tile tests: Terrans (first) and Xenos on the board of Boards.LostFleet(2) in round 1, the Terrans' mines
	/// on 1-7 and 3-16, the Xenos' on 1-8, 2-10 and 3-18. The spaces the tests use (every sector unrotated):
	/// <list type="bullet">
	/// <item>1-10, a Transdim planet in sector 1, next to 1-7; 2-17, a Transdim planet in sector 2, 3 spaces from 1-7 and 4 from 3-16;</item>
	/// <item>4-0, a Titanium planet (2 steps for the Terrans, RB p.12) in sector 4, next to 3-16; 4-4, an Oxide planet in sector 4;
	/// 3-10, a Titanium planet in sector 3; 3-14, empty space in sector 3, next to 3-16;</item>
	/// <item>I2-0 and I6-0, asteroids on interspace tiles, I2-0 next to 3-16; I4-0, a protoplanet on an interspace tile, next to
	/// the Ice planet 5outlined-0;</item>
	/// <item>11a-0 and 11a-1, a protoplanet and asteroids on deep space tile 11, next to each other; 12b-1, asteroids, and 12b-0,
	/// empty space, on deep space tile 12, 3 and 2 spaces from 3-16; 13a-1 and 14b-2, asteroids on deep space tiles 13 and 14;</item>
	/// <item>4-0, 7outlined-12, 2-0 and 6outlined-14, planets 1, 7, 8 and 9 spaces from 3-16.</item>
	/// </list>
	/// The board holds 8 asteroids: the six above, 16b-1 and 16b-2. TileStepsTests checks every one of these.
	/// </summary>
	internal static class TileSteps
	{
		/// <summary>
		/// RuleGame.StartLostFleet with dictate (nothing when none is given), the setup played with its defaults: the Xenos hold
		/// GainOreGainKnowledge, the Terrans GainPowerTokensGainOre (no action, no VP for passing).
		/// </summary>
		public static RuleGame Start(Action<DictatedSetup>? dictate = null)
		{
			// Never a bare null: StartLostFleet invokes dictate
			return RuleGame.StartLostFleet(dictate ?? (_ => { }), Race.Terrans, Race.Xenos).SkipSetupWithDefaults();
		}

		/// <summary>The same game with these five boosters on the board, each race taking its own in the setup and the three others free.</summary>
		public static RuleGame StartWithBoosters(RoundBoosterType terrans, RoundBoosterType xenos, params RoundBoosterType[] free)
		{
			if (free.Length != 3)
			{
				throw new ArgumentException("A 2-player game has 5 round boosters", nameof(free));
			}
			return RuleGame.StartLostFleet(s => s.RoundBoosters = new[] { terrans, xenos }.Concat(free).ToArray(), Race.Terrans, Race.Xenos)
				.SkipSetup(
					new Dictionary<Race, string[]>
					{
						[Race.Terrans] = new[] { "1-7", "3-16" },
						[Race.Xenos] = new[] { "1-8", "2-10", "3-18" },
					},
					new Dictionary<Race, RoundBoosterType> { [Race.Terrans] = terrans, [Race.Xenos] = xenos });
		}

		/// <summary>The VP the Terrans gain by passing with the first free booster, the Xenos having passed first when it is their turn.</summary>
		public static int PassingVp(RuleGame g)
		{
			PassUntilTurnOf(g, Race.Terrans);
			var points = g.Player(Race.Terrans).State.Points;
			g.Play(Race.Terrans, Pass(FreeBooster(g)));
			return g.Player(Race.Terrans).State.Points - points;
		}

		/// <summary>
		/// A game of Start() played to round 6 (ScoringSteps.SkipToLastRound) with the final tiles tile and Satellites (nobody
		/// has a satellite: the neutral player's 8 win that tile and the two players share 12 + 6, 9 VP each), then arranged,
		/// checked with ExpectNoResearchScoring, its resources emptied and ended (PlayGameEnd): the game and the VP each race
		/// gained at the end.
		/// </summary>
		public static (RuleGame G, Dictionary<Race, int> Vp) EndWith(FinalScoringTileType tile, Action<RuleGame> arrange)
		{
			var g = ScoringSteps.SkipToLastRound(ScoringSteps.WithFinalTiles(Start(), tile, FinalScoringTileType.Satellites));
			arrange(g);
			ScoringSteps.ExpectNoResearchScoring(g, Race.Terrans, Race.Xenos);
			var vp = ScoringSteps.PlayGameEnd(ScoringSteps.EmptyResources(g));
			return (g, vp);
		}

		/// <summary>
		/// The Terrans take an advanced tile for real and the VP of that choice are returned: the tile put above an area
		/// (TechSteps.PutOnBoard), their token at level 4 there (Edit), then slice 4f's shared step
		/// TechSteps.ReadyForATileAfterAnUpgrade(g, Race.Terrans, "1-7", points, upgradeTo) (the standard tile TechSteps.Covered
		/// and a federation token green side up given, a trading station put on 1-7 and upgraded to a research lab for real, or,
		/// when upgradeTo names an academy, a research lab put there and upgraded to it, the power offers accepted, the tile
		/// choice pending, the VP set to points), then TechSteps.Advanced(tile) chosen. The research step the tile owes is left
		/// pending.
		/// </summary>
		public static int TakeAdvancedTile(RuleGame g, AdvancedTechnologyTileType tile, BuildingType upgradeTo = BuildingType.ResearchLab)
		{
			const int points = 10;
			var track = TechSteps.PutOnBoard(g, tile);
			g.Edit(Race.Terrans, state => state.ResearchAdvancements.Single(a => a.Track == track).Steps = 4);
			TechSteps.ReadyForATileAfterAnUpgrade(g, Race.Terrans, "1-7", points, upgradeTo);
			g.Play(Race.Terrans, TechSteps.Advanced(tile));
			return g.Player(Race.Terrans).State.Points - points;
		}

		/// <summary>Puts a shuttle of the race on the ship's lowest free space. No rule runs.</summary>
		public static RuleGame WithShuttle(RuleGame g, Race race, Spaceship ship)
		{
			var playerId = g.Player(race).Id;
			return g.EditGame(game =>
			{
				var state = game.BoardState.LostFleet.Ships.Single(s => s.Id == ship);
				state.Shuttles.Add(new ShuttleOnShip { PlayerId = playerId, Space = LostFleetRules.LowestFreeSpace(state) });
			});
		}
	}
}
