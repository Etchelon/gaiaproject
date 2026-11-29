using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Races.RaceSteps;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.Races
{
	/// <summary>
	/// The Geodens (RB p.6, p.21). Their faction board, as printed: 4 ore, 15 credits, 3 knowledge and 1 Q.I.C., 2 power tokens
	/// in area I and 4 in area II, level 1 of Terraforming. 2-player games on the 2-player introductory map: the Geodens'
	/// starting mines stand on the Volcanic planets 1-17 and 5outlined-16, the Terrans' on 1-7 and 3-16; the Geodens'
	/// planetary institute goes on 1-17.
	/// </summary>
	public class GeodensTests
	{
		[Fact]
		[Trait("Rule", "RACE-GEODENS-01")]
		public void TheGeodensStartWithTheirFactionBoardsResources()
		{
			// RB p.6: ore, knowledge and credits on the printed starting spaces of the resource track (4, 3 and 15 on the
			// Geodens' board), the Q.I.C. below the name (1), the power tokens printed in each area (2 in area I, 4 in area II),
			// level 1 of the research area the board shows (Terraforming), with that level's one-time bonus: RB p.22, level 1 of
			// Terraforming gives 2 ore, so 6 ore in all
			var g = ChosenFirst(Race.Geodens);

			ExpectResources(g, Race.Geodens, ore: 6, credits: 15, knowledge: 3, qic: 1);
			ExpectStartingPower(g, Race.Geodens, 2, 4, 0);
			ExpectResearchLevels(g, Race.Geodens, ResearchTrackType.Terraformation);
		}

		[Fact]
		[Trait("Rule", "RACE-GEODENS-02")]
		public void TheGeodensHomePlanetTypeIsVolcanic()
		{
			// RB p.21: the Geodens' planet type is Volcanic; RB p.19: starting mines go on planets of the home type. 1-17 is
			// Volcanic, 1-18 Oxide
			ExpectHomePlanet(Race.Geodens, Race.Terrans, "1-17", "1-18");
		}

		[Fact]
		[Trait("Rule", "RACE-GEODENS-03")]
		public void WithThePlanetaryInstituteTheFirstMineOnEachPlanetTypeGivesThreeKnowledge()
		{
			// RB p.21: with their planetary institute, the first time the Geodens build a mine on a planet type they gain 3
			// knowledge. Their first Oxide planet, 1-18 (next to 1-17), gives 3; their second, 4-4 (next to their mine on the
			// Titanium planet 4-0), gives none
			var g = Start()
				.PlaceBuilding(Race.Geodens, "1-17", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Geodens, "4-0", BuildingType.Mine)
				.Edit(Race.Geodens, Plenty);
			var knowledge = g.Player(Race.Geodens).State.Resources.Knowledge;

			g.Play(Race.Geodens, MineOn("1-18"));
			g.Expect("Geodens knowledge for the first Oxide planet", 3, g.Player(Race.Geodens).State.Resources.Knowledge - knowledge);
			EndTurn(g, Race.Geodens);
			knowledge = g.Player(Race.Geodens).State.Resources.Knowledge;
			g.Play(Race.Geodens, MineOn("4-4"));

			g.Expect("Geodens knowledge for the second Oxide planet", 0, g.Player(Race.Geodens).State.Resources.Knowledge - knowledge);
		}

		[Fact]
		[Trait("Rule", "RACE-GEODENS-04")]
		public void APlanetTypeColonizedBeforeThePlanetaryInstituteGivesNoKnowledge()
		{
			// RB p.21: planet types the Geodens colonized before their planetary institute give no knowledge. Volcanic, their
			// home type, was colonized at setup: a mine on the Volcanic planet 2-1 (next to their mine on 2-0) gives none
			var g = Start()
				.PlaceBuilding(Race.Geodens, "1-17", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Geodens, "2-0", BuildingType.Mine)
				.Edit(Race.Geodens, Plenty);
			var knowledge = g.Player(Race.Geodens).State.Resources.Knowledge;

			g.Play(Race.Geodens, MineOn("2-1"));

			g.Expect("Geodens knowledge for the Volcanic planet", 0, g.Player(Race.Geodens).State.Resources.Knowledge - knowledge);
		}

		[Theory]
		[Trait("Rule", "RACE-GEODENS-03")]
		[InlineData(true, 3)]
		[InlineData(false, 0)]
		public void TheLostPlanetIsANewPlanetTypeForThePlanetaryInstitute(bool planetaryInstitute, int knowledge)
		{
			// RB p.22: placing the Lost Planet counts as the mine action and the Lost Planet is a planet type of its own; RB p.21:
			// the Geodens' planetary institute gives 3 knowledge for the first mine on each type, nothing without it. The Geodens
			// research Navigation to level 5 (RB p.15: 4 knowledge a level, a federation token for level 5, both given) and place
			// the Lost Planet on the empty space 1-12, next to 1-17
			var g = Start();
			if (planetaryInstitute)
			{
				g.PlaceBuilding(Race.Geodens, "1-17", BuildingType.PlanetaryInstitute);
			}
			ResearchTo(g, Race.Geodens, ResearchTrackType.Navigation, 0, 4);
			g.Edit(Race.Geodens, state =>
			{
				state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits));
				state.Resources.Knowledge = 4;
			});
			g.Play(Race.Geodens, new ResearchTechnologyAction { TrackId = ResearchTrackType.Navigation });
			var before = g.Player(Race.Geodens).State.Resources.Knowledge;

			g.Play(Race.Geodens, new PlaceLostPlanetAction { HexId = "1-12" });

			g.Expect("Geodens knowledge for the Lost Planet", knowledge, g.Player(Race.Geodens).State.Resources.Knowledge - before);
		}

		private static RuleGame Start() => RuleGame.Start(Race.Geodens, Race.Terrans).SkipSetupWithDefaults();

		/// <summary>Enough credits and ore for a mine on any planet type. A shortcut: no rule runs.</summary>
		private static void Plenty(PlayerState state)
		{
			state.Resources.Credits = 15;
			state.Resources.Ores = 15;
		}
	}
}
