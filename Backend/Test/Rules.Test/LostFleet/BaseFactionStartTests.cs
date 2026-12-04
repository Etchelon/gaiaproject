using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Decisions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Races.RaceSteps;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The starting values of the base factions in a Lost Fleet game. LF p.8: "There are some adjustments that affect game
	/// setup: The Ivits only receive 2 power in Area I and 2 power in Area II, and the Bescods start with 3 knowledge. For the
	/// Lantids, there is an adjustment that relates to their income during the game: They gain 1 power in Area I."
	///
	/// The board the faction tests play on (Boards.LostFleet(2), every sector unrotated). Starting mines by
	/// SkipSetupWithDefaults: the Gleens on 1-8 and 2-10, the Xenos on 1-8, 2-10 and 3-18, the Terrans and the Lantids on 1-7
	/// and 3-16; the first seat holds GainPowerTokensGainOre, the second GainOreGainKnowledge. The ships: the Twilight on
	/// I1-0, the T F Mars on I3-0, the Eclipse on I5-0.
	/// <code>
	/// Space         Holds                         Distances
	/// 6outlined-15  a Desert planet               3 from 1-8, 10 from 2-10, 5 from 1-7
	/// 2-17          a Transdim planet             2 from 2-10, 5 from 1-8
	/// 3-12          an Ice planet                 5 from 2-10, 8 from 1-8
	/// I5-0          the Eclipse                   1 from 1-8
	/// I1-0          the Twilight                  3 from 2-10, 4 from 1-8
	/// I3-0          the T F Mars                  4 from 1-8, 8 from 2-10
	/// 3-18          a Desert planet               1 from 3-16
	/// 4-15          a Terra planet                5 from 3-16, 7 from 1-7, 4 from 3-18
	/// 4-0           a Titanium planet             1 from 3-16 and from 3-18
	/// </code>
	/// On the base game's board (RuleGame.Start, the 2-player introductory map) the Terra planet 4-15 is 3 spaces from 3-16.
	/// </summary>
	public class BaseFactionStartTests
	{
		[Fact]
		[Trait("Rule", "LF-BASE-01")]
		public void TheIvitsStartWithTwoTokensInEachOfTheFirstTwoAreas()
		{
			// LF p.8; LF art Races/Exploration/Ivits.webp: two power areas, each with a 2. The rest is RACE-IVITS-01
			var g = RuleGame.StartLostFleet(Race.Ivits, Race.Bescods);

			ExpectStartingPower(g, Race.Ivits, 2, 2, 0);
			ExpectResources(g, Race.Ivits, ore: 4, credits: 15, knowledge: 3, qic: 1);
		}

		[Fact]
		[Trait("Rule", "LF-BASE-02")]
		public void TheBescodsStartWithThreeKnowledge()
		{
			// LF p.8; LF art Races/Exploration/Bescods.webp: the knowledge track with its 3 lit. The rest is RACE-BESCODS-01
			var g = RuleGame.StartLostFleet(Race.Ivits, Race.Bescods);

			ExpectResources(g, Race.Bescods, ore: 4, credits: 15, knowledge: 3, qic: 1);
			ExpectStartingPower(g, Race.Bescods, 2, 4, 0);
		}

		[Fact]
		[Trait("Rule", "LF-BASE-03")]
		public void TheLantidsGainAPowerTokenInAreaOneEachRound()
		{
			// LF p.8: "They gain 1 power in Area I". Their board starts them with 4 tokens in area I (RACE-LANTIDS-01), and
			// neither their buildings nor their booster charge power: round 1's income adds the token
			var g = LantidsAgainstXenos(RuleGame.StartLostFleet(Race.Lantids, Race.Xenos));
			ExpectPower(g, Race.Lantids, 5, 0, 0);

			// The incomes of their buildings are worked out anew: the token is still an income of the next round
			g.PlaceBuilding(Race.Lantids, "4-0", BuildingType.Mine);
			g.Play(Race.Lantids, Pass(RoundBoosterType.TerraformActionGainCredits));
			g.SkipToRound(2);
			ExpectPower(g, Race.Lantids, 6, 0, 0);
		}

		[Fact]
		[Trait("Rule", "LF-BASE-03")]
		[Trait("Rule", "INCOME-11")]
		public void TheLantidsOrderTheirTokenAndTheirPowerAsTheyChoose()
		{
			// RB p.10: the player chooses the order of charging power and gaining tokens. With their planetary institute the
			// Lantids charge 4 power and gain no token from it (RACE-LANTIDS-11), and LF p.8's token is their one token income
			// (the author's call 7). Areas 0/2/6.
			// Charging first: area I is empty, 2 tokens go from II to III and the other 2 are lost (0/0/8), then the token
			// comes to area I (1/0/8)
			var charge = LantidsToSortedIncomes();
			charge.Play(Race.Lantids, new SortIncomesAction { SortedIncomes = new List<int> { 0, 1 } });
			ExpectPower(charge, Race.Lantids, 1, 0, 8);

			// The token first: it comes to area I (1/2/6), then the charge moves it to II and 3 tokens from II to III (0/0/9)
			var token = LantidsToSortedIncomes();
			token.Play(Race.Lantids, new SortIncomesAction { SortedIncomes = new List<int> { 1, 0 } });
			ExpectPower(token, Race.Lantids, 0, 0, 9);
		}

		/// <summary>
		/// Round 2's income of Lost Fleet Lantids with their planetary institute on 1-7 and power in areas 0/2/6, stopped at
		/// their choice of the order.
		/// </summary>
		private static RuleGame LantidsToSortedIncomes()
		{
			var g = LantidsAgainstXenos(RuleGame.StartLostFleet(Race.Lantids, Race.Xenos))
				.PlaceBuilding(Race.Lantids, "1-7", BuildingType.PlanetaryInstitute)
				.Edit(Race.Lantids, state => SetPower(state, 0, 2, 6));
			g.Play(Race.Lantids, Pass(RoundBoosterType.TerraformActionGainCredits));
			g.Play(Race.Xenos, Pass(RoundBoosterType.GainOreGainKnowledge));
			while (g.ActiveRace != Race.Lantids)
			{
				var other = g.ActiveRace;
				var sort = (SortIncomesDecision)g.Player(other).Actions.PendingDecision!;
				g.Play(other, new SortIncomesAction { SortedIncomes = Enumerable.Range(0, sort.PowerIncomes.Count + sort.PowerTokenIncomes.Count).ToList() });
			}
			var decision = g.Player(Race.Lantids).Actions.PendingDecision;
			g.Expect("Lantids decision at round 2's income", PendingDecisionType.SortIncomes, decision?.Type);
			var incomes = (SortIncomesDecision)decision!;
			g.Expect("power charges to order", "4", string.Join(",", incomes.PowerIncomes.Select(i => i.Power)));
			g.Expect("token gains to order", "1", string.Join(",", incomes.PowerTokenIncomes.Select(i => i.PowerTokens)));
			return g;
		}

		[Theory]
		[Trait("Rule", "LF-BASE-04")]
		[InlineData(Race.Terrans)]
		[InlineData(Race.Lantids)]
		[InlineData(Race.Taklons)]
		[InlineData(Race.Ambas)]
		[InlineData(Race.Gleens)]
		[InlineData(Race.Xenos)]
		[InlineData(Race.Ivits)]
		[InlineData(Race.HadschHallas)]
		[InlineData(Race.Bescods)]
		[InlineData(Race.Firaks)]
		[InlineData(Race.Geodens)]
		[InlineData(Race.BalTaks)]
		[InlineData(Race.Nevlas)]
		[InlineData(Race.Itars)]
		public void NothingElseOfAFactionsStartChanges(Race race)
		{
			// LF p.8 names three adjustments and the eleven other Exploration boards show none (LF art Races/Exploration):
			// once the adjustment is taken back, a faction starts as in the base game. The stored format is compared, so
			// that every member of the state counts and no computed one does
			var withTheExpansion = Factory.InitialPlayerState(race, 1, expansion: Expansion.LostFleet);
			switch (race)
			{
				case Race.Ivits:
					withTheExpansion.Resources.Power.Bowl2 = 4;
					break;
				case Race.Bescods:
					withTheExpansion.Resources.Knowledge = 1;
					break;
				case Race.Lantids:
					var token = Assert.IsType<PowerTokenIncome>(withTheExpansion.Incomes.Last());
					Assert.Equal(IncomeSource.Base, token.SourceType);
					Assert.Equal(1, token.PowerTokens);
					withTheExpansion.Incomes.Remove(token);
					break;
			}

			Assert.Equal(GameDocumentSerializer.ToJson(Factory.InitialPlayerState(race, 1)), GameDocumentSerializer.ToJson(withTheExpansion));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ABaseGameStartsAsTheFactionBoardsPrint()
		{
			var g = RuleGame.Start(Race.Ivits, Race.Bescods);
			ExpectStartingPower(g, Race.Ivits, 2, 4, 0);
			g.Expect("Bescods knowledge", 1, g.Player(Race.Bescods).State.Resources.Knowledge);

			var lantids = LantidsAgainstXenos(RuleGame.Start(Race.Lantids, Race.Xenos));
			ExpectPower(lantids, Race.Lantids, 4, 0, 0);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void AFactionChosenOrWonInAnAuctionStartsTheSameWay()
		{
			// Chosen in turn order
			var chosen = RuleGame.StartWithoutRaces(2, Options(Expansion.LostFleet, auction: false));
			chosen.PlayAs(RuleGame.SeatId(1), new SelectRaceAction { Race = Race.Ivits });
			ExpectPower(chosen, Race.Ivits, 2, 2, 0);

			var won = WonInAnAuction(Expansion.LostFleet);
			ExpectPower(won, Race.Ivits, 2, 2, 0);
			won.Expect("Bescods knowledge", 3, won.Player(Race.Bescods).State.Resources.Knowledge);

			// The same two games without the expansion
			var chosenInABaseGame = RuleGame.StartWithoutRaces(2, Options(Expansion.None, auction: false));
			chosenInABaseGame.PlayAs(RuleGame.SeatId(1), new SelectRaceAction { Race = Race.Ivits });
			ExpectPower(chosenInABaseGame, Race.Ivits, 2, 4, 0);

			var wonInABaseGame = WonInAnAuction(Expansion.None);
			ExpectPower(wonInABaseGame, Race.Ivits, 2, 4, 0);
			wonInABaseGame.Expect("Bescods knowledge", 1, wonInABaseGame.Player(Race.Bescods).State.Resources.Knowledge);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheBoardHoldsWhatTheFactionTestsUse()
		{
			// The spaces and distances of the table of the class summary, read from the board: a change of the board fails here
			var g = RuleGame.StartLostFleet(Race.Gleens, Race.Terrans).SkipSetupWithDefaults();
			var gleens = g.Player(Race.Gleens);
			foreach (var hexId in new[] { "1-8", "2-10" })
			{
				g.Expect($"owner of the mine on {hexId}", gleens.Id, g.Hex(hexId).Buildings.Single(b => b.Type == BuildingType.Mine).PlayerId);
			}
			g.Expect("Gleens' range", 1, gleens.State.NavigationRange);
			g.Expect("Gleens' Q.I.C.", 0, gleens.State.Resources.Qic);

			void Planet(string hexId, PlanetType planet) => g.Expect($"planet on {hexId}", planet, g.Hex(hexId).PlanetType);
			void Ship(string hexId, Spaceship ship) => g.Expect($"spaceship on {hexId}", ship, g.Hex(hexId).Spaceship);
			void Distance(string from, string to, int expected) =>
				g.Expect($"distance {from} to {to}", expected, MapService.Distance(g.Hex(from), g.Hex(to)));

			Planet("6outlined-15", PlanetType.Desert);
			Distance("6outlined-15", "1-8", 3);
			Distance("6outlined-15", "2-10", 10);
			Distance("6outlined-15", "1-7", 5);
			Planet("2-17", PlanetType.Transdim);
			Distance("2-17", "2-10", 2);
			Distance("2-17", "1-8", 5);
			Planet("3-12", PlanetType.Ice);
			Distance("3-12", "2-10", 5);
			Distance("3-12", "1-8", 8);
			Ship("I5-0", Spaceship.Eclipse);
			Distance("I5-0", "1-8", 1);
			Ship("I1-0", Spaceship.Twilight);
			Distance("I1-0", "2-10", 3);
			Distance("I1-0", "1-8", 4);
			Ship("I3-0", Spaceship.TFMars);
			Distance("I3-0", "1-8", 4);
			Distance("I3-0", "2-10", 8);
			Planet("3-18", PlanetType.Desert);
			Distance("3-18", "3-16", 1);
			Planet("4-15", PlanetType.Terra);
			Distance("4-15", "3-16", 5);
			Distance("4-15", "1-7", 7);
			Distance("4-15", "3-18", 4);
			Planet("4-0", PlanetType.Titanium);
			Distance("4-0", "3-16", 1);
			Distance("4-0", "3-18", 1);

			var baseGame = RuleGame.Start(Race.Lantids, Race.Xenos).SkipSetupWithDefaults();
			baseGame.Expect("planet on 4-15 of the base board", PlanetType.Terra, baseGame.Hex("4-15").PlanetType);
			baseGame.Expect("distance 4-15 to 3-16 on the base board", 3, MapService.Distance(baseGame.Hex("4-15"), baseGame.Hex("3-16")));
		}

		/// <summary>The setup played: the Lantids on 1-7 and 3-16 with GainOreGainKnowledge, the Xenos on 1-8, 2-10 and 3-18 with GainCreditsGainQic.</summary>
		private static RuleGame LantidsAgainstXenos(RuleGame g)
		{
			return g.SkipSetup(
				new Dictionary<Race, string[]>
				{
					[Race.Lantids] = new[] { "1-7", "3-16" },
					[Race.Xenos] = new[] { "1-8", "2-10", "3-18" },
				},
				new Dictionary<Race, RoundBoosterType>
				{
					[Race.Lantids] = RoundBoosterType.GainOreGainKnowledge,
					[Race.Xenos] = RoundBoosterType.GainCreditsGainQic,
				});
		}

		private static GameOptions Options(Expansion expansion, bool auction)
		{
			return new GameOptions
			{
				GameName = "Factions",
				Expansion = expansion,
				FactionSelectionMode = RaceSelectionMode.TurnOrder,
				Auction = auction,
			};
		}

		/// <summary>P1 puts up the Ivits and P2 the Bescods; P1 bids 0 for the Ivits and P2 0 for the Bescods.</summary>
		private static RuleGame WonInAnAuction(Expansion expansion)
		{
			var g = RuleGame.StartWithoutRaces(2, Options(expansion, auction: true));
			g.PlayAs(RuleGame.SeatId(1), new SelectRaceAction { Race = Race.Ivits });
			g.PlayAs(RuleGame.SeatId(2), new SelectRaceAction { Race = Race.Bescods });
			g.PlayAs(RuleGame.SeatId(1), new BidForRaceAction { Race = Race.Ivits, Points = 0 });
			g.PlayAs(RuleGame.SeatId(2), new BidForRaceAction { Race = Race.Bescods, Points = 0 });
			return g;
		}
	}
}
