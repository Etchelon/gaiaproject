using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Decisions;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Races.RaceSteps;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.Races
{
	/// <summary>
	/// The Itars (RB p.6, p.10, p.21; FAQ "During the Gaia phase, in what order"). Their faction board, as printed: 5 ore, 15
	/// credits, 3 knowledge and 1 Q.I.C., 4 power tokens in area I and 4 in area II, no research level. 2-player games on the
	/// 2-player introductory map: the Itars' starting mines stand on the Ice planets 5outlined-0 and 2-7, the Geodens' on 1-17
	/// and 5outlined-16; the Itars' planetary institute goes on 5outlined-0.
	/// </summary>
	public class ItarsTests
	{
		[Fact]
		[Trait("Rule", "RACE-ITARS-01")]
		public void TheItarsStartWithTheirFactionBoardsResources()
		{
			// RB p.6: ore, knowledge and credits on the printed starting spaces of the resource track (5, 3 and 15 on the
			// Itars' board), the Q.I.C. below the name (1), the power tokens printed in each area (4 in area I, 4 in area II);
			// the board shows no research level
			var g = ChosenFirst(Race.Itars);

			ExpectResources(g, Race.Itars, ore: 5, credits: 15, knowledge: 3, qic: 1);
			ExpectStartingPower(g, Race.Itars, 4, 4, 0);
			ExpectResearchLevels(g, Race.Itars, null);
		}

		[Fact]
		[Trait("Rule", "RACE-ITARS-02")]
		public void TheItarsHomePlanetTypeIsIce()
		{
			// RB p.21: the Itars' planet type is Ice; RB p.19: starting mines go on planets of the home type. 5outlined-0 is
			// Ice, 1-17 Volcanic
			ExpectHomePlanet(Race.Itars, Race.Geodens, "5outlined-0", "1-17");
		}

		[Fact]
		[Trait("Rule", "RACE-ITARS-03")]
		public void TheTokenTheItarsDiscardWhenBurningGoesToTheirGaiaArea()
		{
			// RB p.21: when the Itars discard a token from area II to move another to area III (RB p.16), the discarded token
			// goes to their Gaia area instead of the supply
			var g = Start().Edit(Race.Itars, state => SetPower(state, 0, 2, 0));

			g.Play(Race.Itars, new ConversionsAction { Conversions = new List<Conversion> { Conversion.BurnPower } });

			ExpectPower(g, Race.Itars, 0, 0, 1);
			g.Expect("Itars tokens in the Gaia area", 1, g.Player(Race.Itars).State.Resources.Power.GaiaArea);
		}

		[Fact]
		[Trait("Rule", "RACE-ITARS-04")]
		public void WithThePlanetaryInstituteTheItarsDiscardFourGaiaAreaTokensForATechTile()
		{
			// RB p.21: with their planetary institute, in the Gaia phase the Itars may discard 4 tokens from their Gaia area to
			// gain a tech tile; RB p.13: a standard tile below a research area advances the token in that area. They take the tile
			// below Economy: the 4 tokens leave the game and they reach level 1 of Economy
			var g = ToTheItarsDecision(gaiaArea: 4);
			var tokens = Tokens(g, Race.Itars);

			g.Play(Race.Itars, new ItarsBurnPowerForTechnologyTileAction { Accepted = true });
			var tile = ChooseTileBelow(g, Race.Itars, ResearchTrackType.Economy);

			var state = g.Player(Race.Itars).State;
			g.Expect("Itars tile", true, state.StandardTechnologyTiles.Any(t => t.Id == tile));
			g.Expect("Itars level in Economy", 1, ResearchLevel(g, Race.Itars, ResearchTrackType.Economy));
			g.Expect("Itars tokens discarded", 4, tokens - Tokens(g, Race.Itars));
			g.Expect("Itars tokens in the Gaia area", 0, state.Resources.Power.GaiaArea);
		}

		[Fact]
		[Trait("Rule", "RACE-ITARS-05")]
		public void WithThePlanetaryInstituteTheItarsTakeAsManyTilesAsTheyCanAfford()
		{
			// RB p.21: the Itars may discard 4 tokens for a tile as many times as they can afford. With 8 tokens in their Gaia
			// area they take the tiles below Economy and Science
			var g = ToTheItarsDecision(gaiaArea: 8);

			g.Play(Race.Itars, new ItarsBurnPowerForTechnologyTileAction { Accepted = true });
			ChooseTileBelow(g, Race.Itars, ResearchTrackType.Economy);
			g.Expect("Itars decision after the first tile", PendingDecisionType.ItarsBurnPowerForTechnologyTile,
				g.Player(Race.Itars).Actions.PendingDecision?.Type);
			g.Play(Race.Itars, new ItarsBurnPowerForTechnologyTileAction { Accepted = true });
			ChooseTileBelow(g, Race.Itars, ResearchTrackType.Science);

			g.Expect("Itars tiles", 2, g.Player(Race.Itars).State.StandardTechnologyTiles.Count);
			g.Expect("Itars tokens in the Gaia area", 0, g.Player(Race.Itars).State.Resources.Power.GaiaArea);
		}

		[Fact]
		[Trait("Rule", "RACE-ITARS-06")]
		public void TheItarsDecideBeforeTheirGaiaAreaEmpties()
		{
			// FAQ "During the Gaia phase, in what order": the Itars use their planetary institute before the power tokens leave
			// the Gaia areas. Their 4 tokens are still in the Gaia area when they are asked
			var g = ToTheItarsDecision(gaiaArea: 4);

			g.Expect("Itars tokens in the Gaia area while they decide", 4, g.Player(Race.Itars).State.Resources.Power.GaiaArea);
		}

		[Theory]
		[Trait("Rule", "RACE-ITARS-07")]
		[InlineData(6, false)]
		[InlineData(8, false)]
		[InlineData(5, true)]
		public void TheTokensTheItarsKeepInTheGaiaAreaMoveToAreaI(int gaiaArea, bool takeTile)
		{
			// RB p.10: in the Gaia phase the tokens of a Gaia area move to area I; RB p.21: the Itars' planetary institute only
			// lets them discard 4 of them for a tile first. The tokens they do not discard, all 6 when they decline, the fifth
			// when they take a tile, are in area I when the round's actions begin. Declining
			// with 8 tokens, enough for two tiles, moves all 8: the Itars are not asked again
			var g = ToTheItarsDecision(gaiaArea);
			var bowl1 = g.Player(Race.Itars).State.Resources.Power.Bowl1;

			g.Play(Race.Itars, new ItarsBurnPowerForTechnologyTileAction { Accepted = takeTile });
			if (takeTile)
			{
				ChooseTileBelow(g, Race.Itars, ResearchTrackType.Economy);
			}

			var kept = takeTile ? gaiaArea - 4 : gaiaArea;
			g.Expect("Itars tokens in the Gaia area", 0, g.Player(Race.Itars).State.Resources.Power.GaiaArea);
			g.Expect("Itars tokens moved to area I", kept, g.Player(Race.Itars).State.Resources.Power.Bowl1 - bowl1);
		}

		[Fact]
		[Trait("Rule", "RACE-ITARS-08")]
		public void TheItarsKnowledgeAcademyGivesThreeKnowledge()
		{
			// RB p.13: the knowledge academy gives knowledge each income phase; the Itars' faction board prints 3 on it (2 on the
			// other boards). With an academy on 2-7 in place of their mine, the knowledge academy's game earns 3 knowledge more
			// than the Q.I.C. academy's, which gives an action and no income
			var knowledgeAcademy = Start().PlaceBuilding(Race.Itars, "2-7", BuildingType.AcademyLeft);
			var qicAcademy = Start().PlaceBuilding(Race.Itars, "2-7", BuildingType.AcademyRight);

			var with = IncomeOfNextRound(knowledgeAcademy, Race.Itars, RoundBoosterType.TerraformActionGainCredits);
			var without = IncomeOfNextRound(qicAcademy, Race.Itars, RoundBoosterType.TerraformActionGainCredits);

			knowledgeAcademy.Expect("income the knowledge academy adds", new IncomeGained(0, 0, 3, 0, 0), with.Minus(without));
		}

		private static RuleGame Start() => RuleGame.Start(Race.Itars, Race.Geodens).SkipSetupWithDefaults();

		/// <summary>
		/// The Itars, with their planetary institute and tokens in the Gaia area only, pass round 1 first; the Gaia phase of
		/// round 2 asks them whether to discard 4 for a tile.
		/// </summary>
		private static RuleGame ToTheItarsDecision(int gaiaArea)
		{
			var g = Start()
				.PlaceBuilding(Race.Itars, "5outlined-0", BuildingType.PlanetaryInstitute)
				.Edit(Race.Itars, state => SetPower(state, 0, 0, 0, gaiaArea));
			g.Play(Race.Itars, Pass(RoundBoosterType.TerraformActionGainCredits));
			g.Play(Race.Geodens, Pass(RoundBoosterType.GainCreditsGainQic));
			PlayToGaiaPhaseDecision<ItarsBurnPowerForTechnologyTileDecision>(g, Race.Itars);
			return g;
		}
	}
}
