using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using static Rules.Test.Gaia.GaiaSteps;
using static Rules.Test.Scenario.RuleSteps;
using Xunit;

namespace Rules.Test.Gaia
{
	/// <summary>Start a Gaia project (RB p.12): what it needs and what it leaves on the board. See GaiaSteps for the game.</summary>
	public class GaiaProjectTests
	{
		[Fact]
		[Trait("Rule", "ACT-GAIA-01")]
		public void AGaiaProjectNeedsAGaiaformerOnTheFactionBoard()
		{
			// RB p.12: a Gaia project needs an available Gaiaformer. The Terrans' only one goes on 1-10; after the Taklons
			// pass, a second project on 7outlined-3 (one Q.I.C. for range) is refused
			var g = Start().Edit(Race.Terrans, state => state.Resources.Qic = 2);
			StartGaiaProject(g, "1-10");
			g.Play(Race.Taklons, Pass(FreeBooster(g)));

			g.Refuses(Race.Terrans, new StartGaiaProjectAction { HexId = "7outlined-3" }, "gaiaformers");
		}

		[Fact]
		[Trait("Rule", "ACT-GAIA-02")]
		public void AGaiaProjectNeedsATransdimPlanetWithoutAGaiaformer()
		{
			// RB p.12: the planet must be a Transdim planet with no Gaiaformer. At level 3 the Terrans have two Gaiaformers;
			// with one on 1-10, the other cannot go on 1-10 too, nor on the Desert planet 3-18 next to 3-16, nor on the Gaia
			// planet 3-6 (2 spaces from 3-16, one Q.I.C. for range)
			var g = ResearchGaiaProjectTo(Start(), 3).Edit(Race.Terrans, state =>
			{
				SetPower(state, 12, 0, 0);
				state.Resources.Qic = 2;
			});
			StartGaiaProject(g, "1-10");

			g.Refuses(Race.Terrans, new StartGaiaProjectAction { HexId = "1-10" }, "already taken");
			// The engine gives the same message for a planet that is not Transdim (LATER.md)
			g.Refuses(Race.Terrans, new StartGaiaProjectAction { HexId = "3-18" }, "already taken");
			g.Refuses(Race.Terrans, new StartGaiaProjectAction { HexId = "3-6" }, "already taken");
		}

		[Fact]
		[Trait("Rule", "ACT-GAIA-03")]
		public void TheTransdimPlanetMustBeInRangeQicBoostsIncluded()
		{
			// RB p.12: accessibility as for a mine (RB p.11). 3-0 is 3 spaces from the Terrans' nearest planet: refused with
			// no Q.I.C., started with one, which is spent
			var g = Start().Edit(Race.Terrans, state => state.Resources.Qic = 0);
			g.Refuses(Race.Terrans, new StartGaiaProjectAction { HexId = "3-0" }, "range");
			g.Edit(Race.Terrans, state => state.Resources.Qic = 1);

			g.Play(Race.Terrans, new StartGaiaProjectAction { HexId = "3-0" });

			g.Expect("Terrans Q.I.C. left", 0, g.Player(Race.Terrans).State.Resources.Qic);
		}

		[Fact]
		[Trait("Rule", "ACT-GAIA-04")]
		public void NoGaiaProjectAtLevelZero()
		{
			// RB p.22: level 0 of the Gaia Project area, no Gaia project. The Taklons start there (their faction board shows
			// no level in it); 2-17 is 2 spaces from their 2-11, in range with one Q.I.C.
			var g = RuleGame.Start(Race.Taklons, Race.Terrans)
				.SkipSetupWithDefaults()
				.Edit(Race.Taklons, state =>
				{
					SetPower(state, 8, 0, 0);
					state.Resources.Qic = 2;
				});

			g.Refuses(Race.Taklons, new StartGaiaProjectAction { HexId = "2-17" }, "gaiaformers");
		}

		[Fact]
		[Trait("Rule", "ACT-GAIA-11")]
		public void StartingAGaiaProjectPutsAGaiaformerOnThePlanet()
		{
			// RB p.12: the Gaiaformer is placed on the Transdim planet
			var g = Start();

			g.Play(Race.Terrans, new StartGaiaProjectAction { HexId = "1-10" });

			var structure = g.Hex("1-10").Buildings.Single();
			g.Expect("structure on 1-10", BuildingType.Gaiaformer, structure.Type);
			g.Expect("owner of the structure on 1-10", g.Player(Race.Terrans).Id, structure.PlayerId);
			g.Expect("Terrans Gaiaformers available", 0, g.Player(Race.Terrans).State.Gaiaformers.Count(gf => gf.Unlocked && gf.Available));
		}

		[Fact]
		[Trait("Rule", "ACT-GAIA-12")]
		public void APlanetWithAGaiaformerIsNoStartingPointForRange()
		{
			// RB p.12: a planet carrying a Gaiaformer is not colonized, so range is not counted from it. The Terrans' project
			// goes on 3-0 (one Q.I.C. for range); the Volcanic planet 1-17 is next to 3-0 but 2 spaces from 1-7, out of range
			// 1 with no Q.I.C. left
			var g = Start().Edit(Race.Terrans, state => state.Resources.Qic = 1);
			StartGaiaProject(g, "3-0");
			g.Play(Race.Taklons, Pass(FreeBooster(g)));
			g.Edit(Race.Terrans, state =>
			{
				state.Resources.Ores = 15;
				state.Resources.Credits = 15;
				state.Resources.Qic = 0;
			});

			g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = "1-17" }, "range");
		}

		[Fact]
		[Trait("Rule", "ACT-GAIA-13")]
		public void AGaiaformerOnAGaiaPlanetIsFreeOnlyOnceAMineIsBuiltThere()
		{
			// RB p.12: the Gaiaformer stays on the transformed planet and starts no new project until a mine is built there.
			// The Terrans' only Gaiaformer goes on 1-10 in round 1; in round 2 (the Taklons passed first, so they play first
			// and pass) a project on 7outlined-3 is refused, then the mine on 1-10 frees the Gaiaformer for it
			var g = Start();
			StartGaiaProject(g, "1-10");
			g.Play(Race.Taklons, Pass(FreeBooster(g)));
			g.Play(Race.Terrans, Pass(FreeBooster(g)));
			g.SkipToRound(2);
			g.Play(Race.Taklons, Pass(FreeBooster(g)));
			g.Edit(Race.Terrans, state =>
			{
				SetPower(state, 8, 0, 0);
				state.Resources.Ores = 10;
				state.Resources.Credits = 10;
				state.Resources.Qic = 1;
			});
			g.Refuses(Race.Terrans, new StartGaiaProjectAction { HexId = "7outlined-3" }, "gaiaformers");

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "1-10" });
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Terrans, new StartGaiaProjectAction { HexId = "7outlined-3" });

			g.Expect("structure on 7outlined-3", BuildingType.Gaiaformer, g.Hex("7outlined-3").Buildings.Single().Type);
		}

		[Fact]
		[Trait("Rule", "ACT-GAIA-14")]
		public void APlayerHasAtMostThreeGaiaformers()
		{
			// RB p.3, p.12: three Gaiaformers. At level 4 the Terrans have all three (RB p.22); with them on 1-10,
			// 7outlined-3 and 3-0 (one Q.I.C. each for range) a fourth project on 2-17 is refused
			var g = ResearchGaiaProjectTo(Start(), 4).Edit(Race.Terrans, state =>
			{
				SetPower(state, 12, 0, 0);
				state.Resources.Qic = 3;
			});
			StartGaiaProject(g, "1-10");
			StartGaiaProject(g, "7outlined-3");
			StartGaiaProject(g, "3-0");

			g.Refuses(Race.Terrans, new StartGaiaProjectAction { HexId = "2-17" }, "gaiaformers");
		}
	}
}
