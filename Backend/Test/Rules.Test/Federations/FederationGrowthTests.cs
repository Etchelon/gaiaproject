using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Research;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Federations.FederationSteps;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.Federations
{
	/// <summary>Federations after they are formed: planets colonized next to them, structures whose power value changes (RB p.14, p.20).</summary>
	public class FederationGrowthTests
	{
		[Fact]
		[Trait("Rule", "ACT-FED-21")]
		public void APlanetColonizedNextToAFederationJoinsItWithNoReward()
		{
			// RB p.14: a planet colonized directly adjacent to one of the player's federations enlarges it, with no advantage.
			// After the federation of 3-16, 3-18 and 3-12, the Terrans build a mine on the Titanium planet 3-10, next to 3-12: it
			// joins the federation, and no federation token comes with it
			var g = WithBaseStructures(Start()).Edit(Race.Terrans, state =>
			{
				state.Resources.Ores = 15;
				state.Resources.Credits = 15;
			});
			g.Play(Race.Terrans, Base());
			EndTurn(g);
			var supply = g.Game.BoardState.Federations.Tokens.Sum(p => p.Remaining);

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "3-10" });

			var state = g.Player(Race.Terrans).State;
			g.Expect("Terrans federation", "3-10,3-12,3-14,3-16,3-18", Members(state.Federations.Single()));
			g.Expect("Terrans federation tokens", 1, state.FederationTokens.Count);
			g.Expect("federation tokens in the supply", supply, g.Game.BoardState.Federations.Tokens.Sum(p => p.Remaining));
		}

		[Fact]
		[Trait("Rule", "ACT-FED-21")]
		public void TheLostPlanetPlacedNextToAFederationJoinsIt()
		{
			// RB p.22: the player who places the Lost Planet has colonized it, as with a mine; RB p.14: a planet colonized next to
			// a federation enlarges it. After the federation of 3-16, 3-18 and 3-12, the Terrans research Navigation to level 5
			// and place the Lost Planet on 3-13, next to 3-16
			var g = WithBaseStructures(Start());
			g.Play(Race.Terrans, Base());
			EndTurn(g);
			ResearchSteps.StepTo(g, ResearchTrackType.Navigation, 5);
			var tokens = g.Player(Race.Terrans).State.FederationTokens.Count;

			g.Play(Race.Terrans, new PlaceLostPlanetAction { HexId = "3-13" });

			var state = g.Player(Race.Terrans).State;
			g.Expect("Terrans federation", "3-12,3-13,3-14,3-16,3-18", Members(state.Federations.Single()));
			g.Expect("Terrans federation tokens", tokens, state.FederationTokens.Count);
		}

		[Fact]
		[Trait("Rule", "ACT-FED-22")]
		public void TheLostPlanetTouchingTwoOwnFederationsLeavesThemApart()
		{
			// RB p.14: connecting two federations by colonizing a planet between them has no effect; RB p.22: placing the Lost
			// Planet colonizes it. The federation of 3-16, 3-18 and 3-12, then academies on 4-0 and 4-4 with a mine on 4-11
			// (3 + 3 + 1, satellite on 4-9). The Lost Planet on 3-13 touches 3-16 and 4-0: two federations remain, each as it was
			var g = WithBaseStructures(Start())
				.PlaceBuilding(Race.Terrans, "4-0", BuildingType.AcademyLeft)
				.PlaceBuilding(Race.Terrans, "4-4", BuildingType.AcademyRight)
				.PlaceBuilding(Race.Terrans, "4-11", BuildingType.Mine);
			g.Play(Race.Terrans, Base());
			EndTurn(g);
			g.Play(Race.Terrans, Form(new[] { "4-0", "4-4", "4-11" }, new[] { "4-9" }, FederationTokenType.Ores));
			EndTurn(g);
			ResearchSteps.StepTo(g, ResearchTrackType.Navigation, 5);

			g.Play(Race.Terrans, new PlaceLostPlanetAction { HexId = "3-13" });

			var state = g.Player(Race.Terrans).State;
			g.Expect("Terrans federations", 2, state.Federations.Count);
			var first = state.Federations.Single(f => f.HexIds.Contains("3-16"));
			var second = state.Federations.Single(f => f.HexIds.Contains("4-0"));
			g.Expect("first federation without the second's planets", false, first.HexIds.Intersect(new[] { "4-0", "4-4", "4-11", "4-9" }).Any());
			g.Expect("second federation without the first's planets", false, second.HexIds.Intersect(new[] { "3-16", "3-18", "3-12", "3-14" }).Any());
		}

		[Fact]
		[Trait("Rule", "ACT-FED-25")]
		public void AnotherOwnPlanetNextToTheNewPlanetJoinsTheFederationToo()
		{
			// RB p.14: a planet colonized next to a federation enlarges it. RB p.14 is silent on an own planet in no federation that
			// the new planet connects to the federation; owner ruling 2026-12-02: it joins the federation too. The Hadsch Hallas
			// federate their institute on 1-18 and trading stations on 2-10 and 2-7 (3 + 2 + 2, satellite on 2-5). Their mine on
			// the Gaia planet 3-0 is in no federation. A mine on the Volcanic planet 1-17, which touches 1-18 and 3-0, joins the
			// federation, and 3-0 with it: 7 + 1 + 1
			var g = RuleGame.Start(Race.HadschHallas, Race.Terrans).SkipSetupWithDefaults()
				.PlaceBuilding(Race.HadschHallas, "1-18", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.HadschHallas, "2-10", BuildingType.TradingStation)
				.PlaceBuilding(Race.HadschHallas, "2-7", BuildingType.TradingStation)
				.EditGame(game => game.BoardState.Map.Hexes.Single(h => h.Id == "3-0").WasGaiaformed = true)
				.PlaceBuilding(Race.HadschHallas, "3-0", BuildingType.Mine)
				.Edit(Race.HadschHallas, state =>
				{
					state.Resources.Ores = 15;
					state.Resources.Credits = 15;
				});
			g.Play(Race.HadschHallas, Form(new[] { "1-18", "2-10", "2-7" }, new[] { "2-5" }));
			g.Play(Race.HadschHallas, new PassTurnAction());
			PassUntilTurnOf(g, Race.HadschHallas);

			g.Play(Race.HadschHallas, new ColonizePlanetAction { TargetHexId = "1-17" });

			var federation = g.Player(Race.HadschHallas).State.Federations.Single();
			g.Expect("Hadsch Hallas federation", "1-17,1-18,2-10,2-5,2-7,3-0", Members(federation));
			g.Expect("Hadsch Hallas federation power value", 9, federation.TotalPowerValue);
		}

		[Fact]
		[Trait("Rule", "ACT-FED-22")]
		public void ColonizingAPlanetTouchingTwoOwnFederationsLeavesThemApart()
		{
			// RB p.14: connecting two federations by colonizing a planet between them has no effect. The Terrans federate 3-16,
			// 3-18 and 4-0 (3 + 2 + 2, satellite on 3-13), then academies on 4-12 and 4-15 with a research lab on 4-11 (3 + 3 + 2,
			// satellite on 4-9). The Oxide planet 4-4 touches 4-0 and the satellite on 4-9: a mine there leaves two federations,
			// each as it was, and gives no token
			var g = Start()
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Terrans, "3-18", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "4-0", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "4-12", BuildingType.AcademyLeft)
				.PlaceBuilding(Race.Terrans, "4-15", BuildingType.AcademyRight)
				.PlaceBuilding(Race.Terrans, "4-11", BuildingType.ResearchLab)
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Ores = 15;
					state.Resources.Credits = 15;
				});
			g.Play(Race.Terrans, Form(new[] { "3-16", "3-18", "4-0" }, new[] { "3-13" }));
			EndTurn(g);
			g.Play(Race.Terrans, Form(new[] { "4-12", "4-15", "4-11" }, new[] { "4-9" }, FederationTokenType.Ores));
			g.Play(Race.Terrans, new PassTurnAction());

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "4-4" });

			var state = g.Player(Race.Terrans).State;
			g.Expect("Terrans federations", 2, state.Federations.Count);
			g.Expect("Terrans federation tokens", 2, state.FederationTokens.Count);
			var first = state.Federations.Single(f => f.HexIds.Contains("3-16"));
			var second = state.Federations.Single(f => f.HexIds.Contains("4-12"));
			g.Expect("first federation without the second's planets", false, first.HexIds.Intersect(new[] { "4-12", "4-15", "4-11", "4-9" }).Any());
			g.Expect("second federation without the first's planets", false, second.HexIds.Intersect(new[] { "3-16", "3-18", "4-0", "3-13" }).Any());
		}

		[Fact]
		[Trait("Rule", "ACT-FED-24")]
		[Trait("Rule", "RACE-AMBAS-04")]
		public void AFederationKeepsItsMakeupWhenItsPowerValueDropsBelowSeven()
		{
			// RB p.20: the Ambas' swap of planetary institute and mine leaves federations as they are, even below 7 (RB p.24 says
			// the same of the tile that sets big buildings to 4). The Ambas federate their planetary institute on 3-16 (3) and
			// trading stations on 3-18 and 3-12 (2 + 2) by a satellite on 3-14, then swap the institute with their mine on 1-6:
			// the federation, now 1 + 2 + 2 = 5, keeps its planets, its satellite and its token
			var g = RuleGame.Start(Race.Ambas, Race.Geodens).SkipSetupWithDefaults()
				.PlaceBuilding(Race.Ambas, "3-16", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Ambas, "3-18", BuildingType.TradingStation)
				.PlaceBuilding(Race.Ambas, "3-12", BuildingType.TradingStation);
			g.Play(Race.Ambas, Base());
			g.Play(Race.Ambas, new PassTurnAction());
			PassUntilTurnOf(g, Race.Ambas);

			g.Play(Race.Ambas, new AmbasSwapPlanetaryInstituteAndMineAction { HexId = "1-6" });

			var state = g.Player(Race.Ambas).State;
			g.Expect("structure on 3-16", BuildingType.Mine, g.Hex("3-16").Buildings.Single().Type);
			g.Expect("Ambas federation", "3-12,3-14,3-16,3-18", Members(state.Federations.Single()));
			g.Expect("Ambas federation tokens", 1, state.FederationTokens.Count);
		}
	}
}
