using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Races.RaceSteps;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.Races
{
	/// <summary>
	/// The Ambas (RB p.6, p.20). Their faction board, as printed: 4 ore, 15 credits, 3 knowledge and 1 Q.I.C., 2 power tokens
	/// in area I and 4 in area II, level 1 of Navigation. The swap leaving federations as they are is the Federation chapter's
	/// test (FederationGrowthTests). 2-player games on the 2-player introductory map, the Ambas first: their starting mines
	/// stand on the Swamp planets 1-6 and 2-11, the Terrans' on 1-7 (2 spaces from 1-6) and 3-16.
	/// </summary>
	public class AmbasTests
	{
		[Fact]
		[Trait("Rule", "RACE-AMBAS-01")]
		public void TheAmbasStartWithTheirFactionBoardsResources()
		{
			// RB p.6: ore, knowledge and credits on the printed starting spaces of the resource track (4, 3 and 15 on the Ambas'
			// board), the Q.I.C. below the name (1), the power tokens printed in each area (2 in area I, 4 in area II), and level
			// 1 of the research area the board shows, Navigation, with its one-time bonus: 1 Q.I.C. (RB p.22). 2 Q.I.C. in all
			var g = ChosenFirst(Race.Ambas);

			ExpectResources(g, Race.Ambas, ore: 4, credits: 15, knowledge: 3, qic: 2);
			ExpectStartingPower(g, Race.Ambas, 2, 4, 0);
			ExpectResearchLevels(g, Race.Ambas, ResearchTrackType.Navigation);
		}

		[Fact]
		[Trait("Rule", "RACE-AMBAS-02")]
		public void TheAmbasHomePlanetTypeIsSwamp()
		{
			// RB p.20: the Ambas' planet type is Swamp; RB p.19: starting mines go on planets of the home type. 1-6 is Swamp,
			// 1-7 Terra
			ExpectHomePlanet(Race.Ambas, Race.Terrans, "1-6", "1-7");
		}

		[Fact]
		[Trait("Rule", "RACE-AMBAS-03")]
		public void TheAmbasSwapTheirPlanetaryInstituteWithAMineOncePerRound()
		{
			// RB p.20: once per round, as an action, the Ambas swap their planetary institute with one of their mines. With the
			// institute on 2-11 they swap with the mine on 1-6; after the Terrans pass, a second swap in the same round (back
			// to 2-11) is refused; in round 2 it is played
			var g = Start().PlaceBuilding(Race.Ambas, "2-11", BuildingType.PlanetaryInstitute);

			g.Play(Race.Ambas, Swap("1-6"));
			g.Expect("structure on 1-6", BuildingType.PlanetaryInstitute, g.Hex("1-6").Buildings.Single().Type);
			g.Expect("structure on 2-11", BuildingType.Mine, g.Hex("2-11").Buildings.Single().Type);
			g.Play(Race.Ambas, new PassTurnAction());
			g.Play(Race.Terrans, Pass(FreeBooster(g)));
			g.Refuses(Race.Ambas, Swap("2-11"), "already performed the swap in this round");
			g.Play(Race.Ambas, Pass(FreeBooster(g)));
			g.SkipToRound(2);
			PassUntilTurnOf(g, Race.Ambas);

			g.Play(Race.Ambas, Swap("2-11"));

			g.Expect("structure on 2-11 in round 2", BuildingType.PlanetaryInstitute, g.Hex("2-11").Buildings.Single().Type);
			g.Expect("structure on 1-6 in round 2", BuildingType.Mine, g.Hex("1-6").Buildings.Single().Type);
		}

		[Fact]
		[Trait("Rule", "RACE-AMBAS-05")]
		public void TheSwapGivesNoVictoryPointsAndNoPowerOffers()
		{
			// RB p.20: the swap is neither a build nor an upgrade: no VP, no power for the opponents. Round 1's scoring tile gives
			// 5 VP for each planetary institute or academy built (RB p.24); the planetary institute lands on 1-6, 2 spaces from
			// the Terrans' mine on 1-7, whose power value of 1 would charge their token in area I (RB p.17)
			var g = Start()
				.EditGame(game => game.BoardState.ScoringBoard.ScoringTiles.Single(t => t.RoundNumber == 1).Id = RoundScoringTileType.PointsPerBigBuilding5)
				.PlaceBuilding(Race.Ambas, "2-11", BuildingType.PlanetaryInstitute)
				.Edit(Race.Terrans, state => SetPower(state, 1, 0, 0));
			var vp = g.Player(Race.Ambas).State.Points;

			g.Play(Race.Ambas, Swap("1-6"));

			g.Expect("Ambas VP for the swap", 0, g.Player(Race.Ambas).State.Points - vp);
			g.Expect("Terrans decision after the swap", null, g.Player(Race.Terrans).Actions.PendingDecision?.Type);
			ExpectPower(g, Race.Terrans, 1, 0, 0);
		}

		[Fact]
		[Trait("Rule", "RACE-AMBAS-03")]
		public void TheSwapNeedsOneOfTheAmbasMines()
		{
			// RB p.20: the planetary institute swaps with one of the Ambas' mines. Their trading station on 1-6 and the Terrans'
			// mine on 1-7 are refused
			var g = Start()
				.PlaceBuilding(Race.Ambas, "2-11", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Ambas, "1-6", BuildingType.TradingStation);

			g.Refuses(Race.Ambas, Swap("1-6"), "should contain a mine");
			g.Refuses(Race.Ambas, Swap("1-7"), "should contain a mine");
		}

		[Fact]
		[Trait("Rule", "RACE-AMBAS-03")]
		[Trait("Rule", "RACE-LANTIDS-03")]
		public void TheSwapLeavesALantidsMineOnThePlanetInPlace()
		{
			// RB p.20: the Ambas swap their institute with one of their mines; a Lantids mine built on that planet (RB p.20) is
			// the Lantids' and stays. The Ambas' institute on 2-11, their mine on 1-6 shared with a Lantids mine (arranged)
			var g = RuleGame.Start(Race.Ambas, Race.Lantids).SkipSetupWithDefaults()
				.PlaceBuilding(Race.Ambas, "2-11", BuildingType.PlanetaryInstitute)
				.EditGame(game =>
				{
					var lantids = game.Players.Single(p => p.RaceId == Race.Lantids);
					game.BoardState.Map.Hexes.Single(h => h.Id == "1-6").Buildings.Add(Building.Factory.Create(BuildingType.Mine, lantids, "1-6", PlanetType.Swamp));
					lantids.State.Buildings.Mines += 1;
				});

			g.Play(Race.Ambas, Swap("1-6"));

			var onSixth = g.Hex("1-6").Buildings;
			g.Expect("Ambas structure on 1-6", BuildingType.PlanetaryInstitute, onSixth.Single(b => b.PlayerId == g.Player(Race.Ambas).Id).Type);
			g.Expect("Lantids structure on 1-6", BuildingType.Mine, onSixth.Single(b => b.PlayerId == g.Player(Race.Lantids).Id).Type);
			g.Expect("structure on 2-11", BuildingType.Mine, g.Hex("2-11").Buildings.Single().Type);
		}

		private static RuleGame Start() => RuleGame.Start(Race.Ambas, Race.Terrans).SkipSetupWithDefaults();

		private static AmbasSwapPlanetaryInstituteAndMineAction Swap(string mineHexId) => new() { HexId = mineHexId };
	}
}
