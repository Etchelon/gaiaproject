using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Races.RaceSteps;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.Races
{
	/// <summary>
	/// The Bal T'aks (RB p.6, p.21). Their faction board, as printed: 4 ore, 15 credits, 3 knowledge and no Q.I.C., 2 power
	/// tokens in area I and 2 in area II, level 1 of Gaia Project. 2-player games on the 2-player introductory map: the Bal
	/// T'aks' starting mines stand on the Volcanic planets 1-17 and 5outlined-16, the Terrans' on 1-7 and 3-16; the Transdim
	/// planet 3-0 is next to 1-17.
	/// </summary>
	public class BalTaksTests
	{
		[Fact]
		[Trait("Rule", "RACE-BALTAKS-01")]
		public void TheBalTaksStartWithTheirFactionBoardsResources()
		{
			// RB p.6: ore, knowledge and credits on the printed starting spaces of the resource track (4, 3 and 15 on the Bal
			// T'aks' board), no Q.I.C. printed below the name, the power tokens printed in each area (2 in area I, 2 in area
			// II), level 1 of the research area the board shows (Gaia Project), with that level's one-time bonus: RB p.6, p.22,
			// a Gaiaformer
			var g = ChosenFirst(Race.BalTaks);

			ExpectResources(g, Race.BalTaks, ore: 4, credits: 15, knowledge: 3, qic: 0);
			ExpectStartingPower(g, Race.BalTaks, 2, 2, 0);
			ExpectResearchLevels(g, Race.BalTaks, ResearchTrackType.Gaiaformation);
			g.Expect("Bal T'aks Gaiaformers", 1, AvailableGaiaformers(g));
		}

		[Fact]
		[Trait("Rule", "RACE-BALTAKS-02")]
		public void TheBalTaksHomePlanetTypeIsVolcanic()
		{
			// RB p.21: the Bal T'aks' planet type is Volcanic; RB p.19: starting mines go on planets of the home type. 1-17 is
			// Volcanic, 1-18 Oxide
			ExpectHomePlanet(Race.BalTaks, Race.Terrans, "1-17", "1-18");
		}

		[Fact]
		[Trait("Rule", "RACE-BALTAKS-03")]
		public void TheBalTaksCannotAdvanceInNavigation()
		{
			// RB p.21: the Bal T'aks cannot advance in Navigation; RB p.15: a step costs 4 knowledge, which they have
			var g = Start().Edit(Race.BalTaks, state => state.Resources.Knowledge = 4);

			g.Refuses(Race.BalTaks, new ResearchTechnologyAction { TrackId = ResearchTrackType.Navigation }, "navigation track");
		}

		[Fact]
		[Trait("Rule", "RACE-BALTAKS-04")]
		public void TheTileBelowNavigationGivesTheBalTaksNoAdvance()
		{
			// RB p.21: the Bal T'aks may take the tech tile below Navigation, but they do not advance; RB p.13: a research lab
			// gives a tile. The trading station on 1-17 becomes a research lab and the Bal T'aks take the tile below Navigation
			var g = Start()
				.PlaceBuilding(Race.BalTaks, "1-17", BuildingType.TradingStation)
				.Edit(Race.BalTaks, state =>
				{
					state.Resources.Credits = 15;
					state.Resources.Ores = 15;
				});

			g.Play(Race.BalTaks, UpgradeTo("1-17", BuildingType.ResearchLab));
			var tile = ChooseTileBelow(g, Race.BalTaks, ResearchTrackType.Navigation);

			g.Expect("Bal T'aks tile", true, g.Player(Race.BalTaks).State.StandardTechnologyTiles.Any(t => t.Id == tile));
			g.Expect("Bal T'aks level in Navigation", 0, ResearchLevel(g, Race.BalTaks, ResearchTrackType.Navigation));
		}

		[Fact]
		[Trait("Rule", "RACE-BALTAKS-05")]
		public void AsAFreeActionTheBalTaksMoveAGaiaformerToTheirGaiaAreaForAQic()
		{
			// RB p.21: as a free action the Bal T'aks move a Gaiaformer from its space on the faction board to their Gaia area
			// and gain 1 Q.I.C.
			var g = Start();
			var qic = g.Player(Race.BalTaks).State.Resources.Qic;

			MoveGaiaformer(g);

			g.Expect("Bal T'aks Q.I.C. gained", 1, g.Player(Race.BalTaks).State.Resources.Qic - qic);
			g.Expect("Bal T'aks Gaiaformers in the Gaia area", 1, g.Player(Race.BalTaks).State.Gaiaformers.Count(gf => gf.SpentInGaiaArea));
			g.Expect("Bal T'aks Gaiaformers available", 0, AvailableGaiaformers(g));
		}

		[Fact]
		[Trait("Rule", "RACE-BALTAKS-06")]
		public void AGaiaformerInTheGaiaAreaCannotStartAGaiaProject()
		{
			// RB p.21: a Gaiaformer in the Bal T'aks' Gaia area is not available until the next Gaia phase; RB p.12: a Gaia
			// project needs an available Gaiaformer. With 6 power tokens (level 1) and the Transdim planet 3-0 next to 1-17, the
			// Bal T'aks lack only the Gaiaformer
			var g = Start().Edit(Race.BalTaks, state => SetPower(state, 6, 0, 0));
			MoveGaiaformer(g);

			g.Refuses(Race.BalTaks, new StartGaiaProjectAction { HexId = "3-0" }, "available gaiaformers");
		}

		[Fact]
		[Trait("Rule", "RACE-BALTAKS-07")]
		public void InTheNextGaiaPhaseTheGaiaformerReturnsToTheFactionBoard()
		{
			// RB p.21: in the next Gaia phase the Gaiaformers in the Bal T'aks' Gaia area return to their spaces on the faction
			// board; RB p.12: an available Gaiaformer starts a Gaia project. In round 2 the Bal T'aks start one on 3-0
			var g = Start();
			MoveGaiaformer(g);
			g.Play(Race.BalTaks, Pass(RoundBoosterType.TerraformActionGainCredits));
			g.SkipToRound(2);
			PassUntilTurnOf(g, Race.BalTaks);
			g.Edit(Race.BalTaks, state => SetPower(state, 6, 0, 0));

			g.Expect("Bal T'aks Gaiaformers available in round 2", 1, AvailableGaiaformers(g));
			g.Play(Race.BalTaks, new StartGaiaProjectAction { HexId = "3-0" });

			g.Expect("Gaiaformer on 3-0", BuildingType.Gaiaformer, g.Hex("3-0").Buildings.Single().Type);
		}

		[Fact]
		[Trait("Rule", "RACE-BALTAKS-08")]
		public void WithThePlanetaryInstituteTheBalTaksAdvanceInNavigation()
		{
			// RB p.21: with their planetary institute the Bal T'aks can advance in Navigation; RB p.15: a step costs 4 knowledge
			var g = Start()
				.PlaceBuilding(Race.BalTaks, "1-17", BuildingType.PlanetaryInstitute)
				.Edit(Race.BalTaks, state => state.Resources.Knowledge = 4);

			g.Play(Race.BalTaks, new ResearchTechnologyAction { TrackId = ResearchTrackType.Navigation });

			g.Expect("Bal T'aks level in Navigation", 1, ResearchLevel(g, Race.BalTaks, ResearchTrackType.Navigation));
		}

		[Fact]
		[Trait("Rule", "RACE-BALTAKS-09")]
		public void TheBalTaksQicAcademyGivesFourCredits()
		{
			// RB p.13, p.16: the Q.I.C. academy's special action, once per round; the Bal T'aks' faction board prints 4 credits
			// on it instead of 1 Q.I.C. With the academy on 1-17
			var g = Start().PlaceBuilding(Race.BalTaks, "1-17", BuildingType.AcademyRight);
			var before = g.Player(Race.BalTaks).State.Resources.Clone();

			g.Play(Race.BalTaks, new UseRightAcademyAction());

			var after = g.Player(Race.BalTaks).State.Resources;
			g.Expect("Bal T'aks credits gained", 4, after.Credits - before.Credits);
			g.Expect("Bal T'aks Q.I.C. gained", 0, after.Qic - before.Qic);
		}

		private static RuleGame Start() => RuleGame.Start(Race.BalTaks, Race.Terrans).SkipSetupWithDefaults();

		private static void MoveGaiaformer(RuleGame g)
		{
			g.Play(Race.BalTaks, new ConversionsAction { Conversions = new List<Conversion> { Conversion.BalTaksGaiaformerToQic } });
		}

		private static int AvailableGaiaformers(RuleGame g)
		{
			return g.Player(Race.BalTaks).State.Gaiaformers.Count(gf => gf.Unlocked && gf.Available);
		}
	}
}
