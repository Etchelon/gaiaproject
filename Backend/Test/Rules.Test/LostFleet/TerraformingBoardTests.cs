using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Commands;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Races.RaceSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The Moweyds/Tinkeroids terraforming board (LF p.8): a row of the seven standard colours laid at random before the
	/// factions are chosen, from which the Moweyds and the Tinkeroids take the three planet types they need 3 terraforming
	/// steps for. The colours name the planet types as the colour wheel does (RB p.2): blue Terra, brown Swamp, yellow Desert,
	/// red Oxide, gray Titanium, orange Volcanic, white Ice.
	/// </summary>
	public class TerraformingBoardTests
	{
		private const int Games = 20;

		/// <summary>The row the tests dictate: the seven standard types in the order of PlanetType.</summary>
		private static readonly PlanetType[] R =
		{
			PlanetType.Terra, PlanetType.Swamp, PlanetType.Desert, PlanetType.Oxide, PlanetType.Titanium, PlanetType.Volcanic, PlanetType.Ice,
		};

		[Fact]
		[Trait("Rule", "LF-FACTION-16")]
		public void TheRulebooksExample()
		{
			// LF p.8's example, as a pure function: a game of 3 cannot be created before slice 9. The colour order drawn is one
			// that gives the example's outcome: blue, gray, yellow, red, white, brown, orange
			var row = new[] { PlanetType.Terra, PlanetType.Titanium, PlanetType.Desert, PlanetType.Oxide, PlanetType.Ice, PlanetType.Swamp, PlanetType.Volcanic };
			var players = new[]
			{
				new SeatedFaction("P1", Race.Tinkeroids, 1),
				new SeatedFaction("P2", Race.Bescods, 2),
				new SeatedFaction("P3", Race.Moweyds, 3),
			};

			var types = TerraformingBoard.ThreeStepTypes(row, players);

			// "Gray (the Bescods) ... both take a gray satellite. The Tinkeroids player then takes the blue and yellow
			// satellites ... The Moweyds player takes the red and white satellites."
			ExpectTypes("Tinkeroids", new[] { PlanetType.Titanium, PlanetType.Terra, PlanetType.Desert }, types["P1"]);
			ExpectTypes("Moweyds", new[] { PlanetType.Titanium, PlanetType.Oxide, PlanetType.Ice }, types["P3"]);
			Assert.False(types.ContainsKey("P2"), "the Bescods take no types");
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-16")]
		public void ABaseOpponentsColourFirst()
		{
			// LF p.8: the Terrans' blue first, then the first two colours left on the row
			var g = RuleGame.StartLostFleet(s => s.TerraformingRow = R, Race.Terrans, Race.Moweyds);

			ExpectTypes("Moweyds", new[] { PlanetType.Terra, PlanetType.Swamp, PlanetType.Desert }, g.Player(Race.Moweyds).State.ThreeStepPlanetTypes);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-16")]
		public void ABaseOpponentsColourInTheMiddleOfTheRow()
		{
			// LF p.8: the Moweyds first take the cube of the Taklons' brown (Swamp), which lies on space 2 of the row R. Then "the
			// first Satellite cube remaining": space 1's blue (Terra), then space 3's yellow (Desert), since space 2's cube is
			// already taken
			var g = RuleGame.StartLostFleet(s => s.TerraformingRow = R, Race.Taklons, Race.Moweyds);

			ExpectTypes("Moweyds", new[] { PlanetType.Swamp, PlanetType.Terra, PlanetType.Desert }, g.Player(Race.Moweyds).State.ThreeStepPlanetTypes);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-16")]
		public void TheTypesComeWithTheLastFactionChosen()
		{
			// LF p.8: "After choosing factions", the Moweyds take the base opponent's colour, then the first two colours left on
			// the row. Before the other faction is known they have none
			var moweydsFirst = ChosenWithTheRow(auction: false);
			moweydsFirst.PlayAs(RuleGame.SeatId(1), new SelectRaceAction { Race = Race.Moweyds });
			Assert.Null(moweydsFirst.Player(Race.Moweyds).State.ThreeStepPlanetTypes);

			// The Firaks' gray: Titanium first
			moweydsFirst.PlayAs(RuleGame.SeatId(2), new SelectRaceAction { Race = Race.Firaks });
			ExpectTypes("Moweyds after the Firaks", new[] { PlanetType.Titanium, PlanetType.Terra, PlanetType.Swamp }, moweydsFirst.Player(Race.Moweyds).State.ThreeStepPlanetTypes);

			// The Nevlas' white: Ice first
			var moweydsSecond = ChosenWithTheRow(auction: false);
			moweydsSecond.PlayAs(RuleGame.SeatId(1), new SelectRaceAction { Race = Race.Nevlas });
			moweydsSecond.PlayAs(RuleGame.SeatId(2), new SelectRaceAction { Race = Race.Moweyds });
			ExpectTypes("Moweyds after the Nevlas", new[] { PlanetType.Ice, PlanetType.Terra, PlanetType.Swamp }, moweydsSecond.Player(Race.Moweyds).State.ThreeStepPlanetTypes);
			Assert.Null(moweydsSecond.Player(Race.Nevlas).State.ThreeStepPlanetTypes);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-16")]
		public void TheTypesComeWhenTheAuctionEnds()
		{
			// LF p.8 with the auction (game option): the picks only put the factions up for auction, so nobody holds a faction
			// or a state until every bid is in
			var g = ChosenWithTheRow(auction: true);
			g.PlayAs(RuleGame.SeatId(1), new SelectRaceAction { Race = Race.Moweyds });
			g.PlayAs(RuleGame.SeatId(2), new SelectRaceAction { Race = Race.Nevlas });
			Assert.All(g.Game.Players, p => Assert.Null(p.State));

			g.PlayAs(RuleGame.SeatId(1), new BidForRaceAction { Race = Race.Nevlas, Points = 0 });
			g.PlayAs(RuleGame.SeatId(2), new BidForRaceAction { Race = Race.Moweyds, Points = 0 });

			// The Nevlas' white: Ice first
			g.Expect("faction won by P2", Race.Moweyds, g.PlayerById(RuleGame.SeatId(2)).RaceId);
			ExpectTypes("Moweyds won in the auction", new[] { PlanetType.Ice, PlanetType.Terra, PlanetType.Swamp }, g.Player(Race.Moweyds).State.ThreeStepPlanetTypes);
			g.Expect("faction won by P1", Race.Nevlas, g.PlayerById(RuleGame.SeatId(1)).RaceId);
			Assert.Null(g.Player(Race.Nevlas).State.ThreeStepPlanetTypes);
		}

		/// <summary>
		/// A Lost Fleet game of 2 made by GameManager.CreateGame, its factions chosen in turn order (P1 first) or picked for the
		/// auction, with the row R dictated: TerraformingBoard.Assign is reached through the effects of the picks and the bids.
		/// </summary>
		private static RuleGame ChosenWithTheRow(bool auction) =>
			RuleGame.Create(new CreateGameCommand
			{
				PlayerIds = new[] { RuleGame.SeatId(2) },
				Options = new GameOptions
				{
					GameName = "Chosen",
					Expansion = Expansion.LostFleet,
					FactionSelectionMode = RaceSelectionMode.TurnOrder,
					TurnOrderSelectionMode = TurnOrderSelectionMode.Assigned,
					Auction = auction,
				},
				Setup = new DictatedSetup { TerraformingRow = R },
			}, RuleGame.SeatId(1));

		[Fact]
		[Trait("Rule", "LF-FACTION-16")]
		public void TheAutomaCountsAsABaseFaction()
		{
			// The spec's call: the Automa's faction is a base faction on the terraforming board; the Geodens' orange first
			var g = RuleGame.StartLostFleetSolo(s => s.TerraformingRow = R, Race.Moweyds, Race.Geodens);

			ExpectTypes("Moweyds", new[] { PlanetType.Volcanic, PlanetType.Terra, PlanetType.Swamp }, g.Player(Race.Moweyds).State.ThreeStepPlanetTypes);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-16")]
		public void BothNewFactionsFillInTurnOrder()
		{
			// LF p.8: in turn order, each takes the first cubes remaining on the row
			var tinkeroidsFirst = RuleGame.StartLostFleet(s => s.TerraformingRow = R, Race.Tinkeroids, Race.Moweyds);
			ExpectTypes("Tinkeroids first", new[] { PlanetType.Terra, PlanetType.Swamp, PlanetType.Desert }, tinkeroidsFirst.Player(Race.Tinkeroids).State.ThreeStepPlanetTypes);
			ExpectTypes("Moweyds second", new[] { PlanetType.Oxide, PlanetType.Titanium, PlanetType.Volcanic }, tinkeroidsFirst.Player(Race.Moweyds).State.ThreeStepPlanetTypes);

			var moweydsFirst = RuleGame.StartLostFleet(s => s.TerraformingRow = R, Race.Moweyds, Race.Tinkeroids);
			ExpectTypes("Moweyds first", new[] { PlanetType.Terra, PlanetType.Swamp, PlanetType.Desert }, moweydsFirst.Player(Race.Moweyds).State.ThreeStepPlanetTypes);
			ExpectTypes("Tinkeroids second", new[] { PlanetType.Oxide, PlanetType.Titanium, PlanetType.Volcanic }, moweydsFirst.Player(Race.Tinkeroids).State.ThreeStepPlanetTypes);

			// LF p.8: with both in the game, each base faction's cube is duplicated, so both take blue (the Terrans) and gray
			// (the Firaks); then the Moweyds, first in turn order, the brown, and the Tinkeroids the yellow
			var fourSeats = TerraformingBoard.ThreeStepTypes(R, new[]
			{
				new SeatedFaction("P1", Race.Moweyds, 1),
				new SeatedFaction("P2", Race.Terrans, 2),
				new SeatedFaction("P3", Race.Tinkeroids, 3),
				new SeatedFaction("P4", Race.Firaks, 4),
			});
			ExpectTypes("Moweyds of four seats", new[] { PlanetType.Terra, PlanetType.Titanium, PlanetType.Swamp }, fourSeats["P1"]);
			ExpectTypes("Tinkeroids of four seats", new[] { PlanetType.Terra, PlanetType.Titanium, PlanetType.Desert }, fourSeats["P3"]);
			Assert.Equal(new[] { "P1", "P3" }, fourSeats.Keys.OrderBy(k => k));
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-15")]
		public void TheRowIsLaidAtRandomInEveryLostFleetGame()
		{
			// LF p.8: "Randomly fill the seven spaces 1-7 with 1 base-game Satellite cube of each color", before anyone
			// chooses factions: in every Lost Fleet game. The chance that 20 draws are all equal is 1 in 5040^19
			var rows = Enumerable.Range(0, Games)
				.Select(_ => RuleGame.StartLostFleet(Race.Terrans, Race.Xenos).Game.BoardState.LostFleet.TerraformingRow)
				.ToList();
			foreach (var row in rows)
			{
				Assert.Equal(R.OrderBy(t => t), row.OrderBy(t => t));
			}
			Assert.True(rows.Select(r => string.Join(",", r)).Distinct().Count() > 1, "the rows are drawn at random");

			var dictated = new[] { PlanetType.Ice, PlanetType.Volcanic, PlanetType.Titanium, PlanetType.Oxide, PlanetType.Desert, PlanetType.Swamp, PlanetType.Terra };
			var g = RuleGame.StartLostFleet(s => s.TerraformingRow = dictated, Race.Terrans, Race.Xenos);
			Assert.Equal(dictated, g.Game.BoardState.LostFleet.TerraformingRow);

			Assert.Null(BaseGame().Game.BoardState.LostFleet);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void OnlyTheMoweydsAndTheTinkeroidsHaveThreeStepTypes()
		{
			foreach (var g in new[] { RuleGame.StartLostFleet(Race.Darkanians, Race.Terrans), RuleGame.StartLostFleet(Race.SpaceGiants, Race.Xenos), BaseGame() })
			{
				foreach (var player in g.Game.Players)
				{
					Assert.Null(player.State.ThreeStepPlanetTypes);
				}
			}
		}

		[Theory]
		[Trait("Rule", "LF-FACTION-14")]
		[InlineData(Race.Moweyds)]
		[InlineData(Race.Tinkeroids)]
		public void TheMoweydsAndTheTinkeroidsTerraformInThreeOrOneSteps(Race race)
		{
			// LF p.7, p.13: 3 steps for the three types of their board (here Terra, Swamp and Desert), 1 step for the other
			// four. A step costs 3 ore at Terraforming level 0 (RB p.11), the mine 1 ore and 2 credits. On a Swamp planet: 9
			// ore for 3 steps, so 9 ore in all is refused: the steps leave none for the mine
			ExpectTypes(race.ToString(), new[] { PlanetType.Terra, PlanetType.Swamp, PlanetType.Desert }, AgainstTheTerrans(race).Player(race).State.ThreeStepPlanetTypes);
			ExpectAMineCosts(race, PlanetType.Swamp, ore: 10);
			ExpectRefusedWith(race, PlanetType.Swamp, ore: 9, cause: "required 1 ores");
			// On an Ice planet: 3 ore for 1 step
			ExpectAMineCosts(race, PlanetType.Ice, ore: 4);
		}

		/// <summary>The new faction plays first against the Terrans with the row R, in round 1 after the setup's defaults.</summary>
		private static RuleGame AgainstTheTerrans(Race race) =>
			RuleGame.StartLostFleet(s => s.TerraformingRow = R, race, Race.Terrans).SkipSetupWithDefaults();

		/// <summary>The faction builds a mine on a planet of the type, with 20 ore and 20 credits, and spends the ore given and 2 credits.</summary>
		private static void ExpectAMineCosts(Race race, PlanetType type, int ore)
		{
			var g = AgainstTheTerrans(race);
			var target = NewFactionPlayTests.ColonizableFrom(g, race, type);
			g.Edit(race, state => (state.Resources.Ores, state.Resources.Credits, state.Resources.Qic) = (20, 20, 0));
			var knowledge = g.Player(race).State.Resources.Knowledge;

			g.Play(race, MineOn(target));

			g.Expect($"structure on the {type} planet", BuildingType.Mine, g.Hex(target).Buildings.Single().Type);
			ExpectResources(g, race, ore: 20 - ore, credits: 18, knowledge: knowledge, qic: 0);
		}

		/// <summary>
		/// The faction, with the ore given and 20 credits, is refused a mine on a planet of the type, cleanly, for the cause
		/// given (the ore it lacks).
		/// </summary>
		private static void ExpectRefusedWith(Race race, PlanetType type, int ore, string cause)
		{
			var g = AgainstTheTerrans(race);
			var target = NewFactionPlayTests.ColonizableFrom(g, race, type);
			g.Edit(race, state => (state.Resources.Ores, state.Resources.Credits, state.Resources.Qic) = (ore, 20, 0));

			var refusal = g.Refuses(race, MineOn(target), cause);

			g.Expect($"{race} refused a mine on the {type} planet without an exception", true, refusal.Clean);
		}

		/// <summary>A base game made by GameManager.CreateGame, its factions drawn.</summary>
		private static RuleGame BaseGame() =>
			RuleGame.Create(2, new GameOptions { GameName = "Base", FactionSelectionMode = RaceSelectionMode.Random, TurnOrderSelectionMode = TurnOrderSelectionMode.Random });

		/// <summary>The three types, in any order: the board's spaces of a faction are not ordered.</summary>
		private static void ExpectTypes(string who, IEnumerable<PlanetType> expected, IEnumerable<PlanetType>? actual)
		{
			Assert.True(actual != null, $"{who} have no three-step types");
			Assert.Equal($"{who}: {string.Join(", ", expected.OrderBy(t => t))}", $"{who}: {string.Join(", ", actual!.OrderBy(t => t))}");
		}
	}
}
