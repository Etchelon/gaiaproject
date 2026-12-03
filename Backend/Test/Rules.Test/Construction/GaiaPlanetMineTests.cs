using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using Xunit;

namespace Rules.Test.Construction
{
	/// <summary>
	/// Mines on Gaia planets (RB p.11-12). A 2-player game on the 2-player introductory map: the Terrans' starting mines stand
	/// on 1-7 and 3-16, the Taklons' on 1-6 and 2-11.
	/// </summary>
	public class GaiaPlanetMineTests
	{
		/// <summary>A Transdim planet 3 spaces from the Terrans' 1-7 and 4 from the Taklons' 1-6.</summary>
		private const string Transdim = "3-0";

		/// <summary>A printed Gaia planet 2 spaces from the Terrans' 3-16.</summary>
		private const string GaiaPlanet = "3-6";

		[Theory]
		[Trait("Rule", "ACT-MINE-09")]
		[InlineData(Race.Terrans, Race.Taklons)]
		[InlineData(Race.Taklons, Race.Terrans)]
		public void MineOnAGaiaPlanetCostsOneQicMoreWhateverTheHomeType(Race race, Race other)
		{
			// RB p.11: a Gaia planet is made habitable with 1 Q.I.C., whatever the home planet type; the mine costs 1 ore and
			// 2 credits. The player's mine on 3-12 is 2 spaces from the Gaia planet 3-6, and the player researches level 2 of
			// navigation (range 2, RB p.22) first, so no Q.I.C. goes on range
			var g = RuleGame.Start(race, other)
				.SkipSetupWithDefaults()
				.PlaceBuilding(race, "3-12", BuildingType.Mine)
				.Edit(race, state =>
				{
					state.Resources.Ores = 5;
					state.Resources.Credits = 5;
					state.Resources.Knowledge = 4;
					state.Resources.Qic = 1;
					state.ResearchAdvancements.Find(a => a.Track == ResearchTrackType.Navigation)!.Steps = 1;
				});
			g.Play(race, new ResearchTechnologyAction { TrackId = ResearchTrackType.Navigation });
			g.Play(race, new PassTurnAction());
			g.Play(other, Pass(FreeBooster(g)));
			var before = g.Player(race).State.Resources;

			g.Play(race, new ColonizePlanetAction { TargetHexId = "3-6" });

			var after = g.Player(race).State.Resources;
			g.Expect($"{race} Q.I.C. spent", 1, before.Qic - after.Qic);
			g.Expect($"{race} ore spent", 1, before.Ores - after.Ores);
			g.Expect($"{race} credits spent", 2, before.Credits - after.Credits);
		}

		[Fact]
		[Trait("Rule", "ACT-MINE-21")]
		public void OnlyTheOwnerOfTheGaiaformerCanBuildAMineUnderIt()
		{
			// RB p.11: only the faction owning the Gaiaformer on a Gaia planet can colonize it. The Taklons, who play first in
			// round 2, have the Q.I.C. to reach it (4 spaces from 1-6: range 1 + 2 x 2) and the resources for a mine
			var g = WithGaiaformedPlanet()
				.Edit(Race.Taklons, state =>
				{
					state.Resources.Ores = 10;
					state.Resources.Credits = 10;
					state.Resources.Qic = 3;
				});

			g.Refuses(Race.Taklons, new ColonizePlanetAction { TargetHexId = Transdim });
		}

		[Fact]
		[Trait("Rule", "ACT-MINE-22")]
		public void TheGaiaformerOwnerReachesTheGaiaPlanetWhateverTheDistance()
		{
			// RB p.11: the planet is accessible to the Gaiaformer's owner. It is 3 spaces from the Terrans' nearest planet, out
			// of their range 1, and they have no Q.I.C. for range
			var g = WithGaiaformedPlanet();
			g.Play(Race.Taklons, Pass(FreeBooster(g)));
			g.Edit(Race.Terrans, state => state.Resources.Qic = 0);

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = Transdim });

			g.Expect("structure on the planet", BuildingType.Mine, g.Hex(Transdim).Buildings.Single().Type);
		}

		[Fact]
		[Trait("Rule", "ACT-MINE-23")]
		public void AMineUnderTheOwnGaiaformerCostsNoQic()
		{
			// RB p.11: the owner does not pay the Q.I.C. that makes a Gaia planet habitable; the mine costs 1 ore and 2
			// credits (the RB p.11 example)
			var g = WithGaiaformedPlanet();
			g.Play(Race.Taklons, Pass(FreeBooster(g)));
			g.Edit(Race.Terrans, state => state.Resources.Qic = 2);
			var before = g.Player(Race.Terrans).State.Resources;

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = Transdim });

			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans Q.I.C. spent", 0, before.Qic - after.Qic);
			g.Expect("Terrans ore spent", 1, before.Ores - after.Ores);
			g.Expect("Terrans credits spent", 2, before.Credits - after.Credits);
		}

		[Fact]
		[Trait("Rule", "ACT-MINE-24")]
		public void TheGaiaformerReturnsToTheFactionBoardWhenTheMineIsBuilt()
		{
			// RB p.11-12: after the mine is built, the Gaiaformer returns to the faction board, available again
			var g = WithGaiaformedPlanet();
			g.Play(Race.Taklons, Pass(FreeBooster(g)));

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = Transdim });

			var gaiaformers = g.Player(Race.Terrans).State.Gaiaformers.Where(gf => gf.Unlocked).ToList();
			g.Expect("Terrans Gaiaformers available", 1, gaiaformers.Count(gf => gf.Available));
			g.Expect("Terrans Gaiaformers on a planet", 0, gaiaformers.Count(gf => gf.OnHexId != null));
			g.Expect("structures on the planet", 1, g.Hex(Transdim).Buildings.Count);
		}

		/// <summary>
		/// Round 2's actions, the Taklons first: in round 1 the Terrans started a Gaia project on the Transdim planet (one
		/// Q.I.C. for range) and the Taklons passed first; the Gaia phase has made it a Gaia planet carrying the Gaiaformer.
		/// The Terrans have resources for a mine.
		/// </summary>
		[Fact]
		[Trait("Rule", "ACT-MINE-09")]
		[Trait("Rule", "ACT-MINE-13")]
		public void AGaiaPlanetMineOutOfRangeNeedsAQicForRangeAndOneForThePlanet()
		{
			// RB p.11: the Gaia planet takes 1 Q.I.C.; RB p.11: each Q.I.C. adds 2 to the range. The Gaia planet 3-6 is 2 spaces
			// from the Terrans' 3-16 (range 1): with a single Q.I.C. the mine is refused
			var g = RuleGame.Start(Race.Terrans, Race.Taklons).SkipSetupWithDefaults().Edit(Race.Terrans, state =>
			{
				state.Resources.Ores = 5;
				state.Resources.Credits = 5;
				state.Resources.Qic = 1;
			});

			g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = "3-6" }, "qic");
		}

		[Theory]
		[Trait("Rule", "ACT-POWERQIC-22")]
		[InlineData(PowerActionType.Gain1TerraformingStep)]
		[InlineData(PowerActionType.Gain2TerraformingSteps)]
		public void TheMineOfATerraformingPowerActionCannotGoOnAGaiaPlanet(PowerActionType type)
		{
			// Owner ruling 2026-12-03: free terraforming steps are for a planet that needs terraforming, and a Gaia planet takes
			// none (RB p.11). The Gaia planet 3-6, 2 spaces from the Terrans' 3-16, takes their mine in an ordinary turn with 1
			// Q.I.C. for the range and 1 for the planet; after the power action the same mine is refused
			var ordinary = WithGaiaPlanetInReach();
			ordinary.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = GaiaPlanet });
			ordinary.Expect("structure on 3-6 in an ordinary turn", BuildingType.Mine, ordinary.Hex(GaiaPlanet).Buildings.Single().Type);

			var g = WithGaiaPlanetInReach();
			g.Play(Race.Terrans, new PowerAction { ActionId = type });
			var refusal = g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = GaiaPlanet }, "A Gaia planet takes no terraforming");

			g.Expect("refused without an exception", true, refusal.Clean);
			g.Expect("structures on 3-6", 0, g.Hex(GaiaPlanet).Buildings.Count);
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-22")]
		public void TheMineOfBoosterFoursActionCannotGoOnAGaiaPlanet()
		{
			// Owner ruling 2026-12-03, as for the power action: booster 4's free step (RB p.23) cannot end on the Gaia planet 3-6
			var g = WithGaiaPlanetInReach().Edit(Race.Terrans, state =>
				state.RoundBooster = new RoundBooster { Id = RoundBoosterType.TerraformActionGainCredits, Used = false });
			g.Play(Race.Terrans, new UseRoundBoosterAction());

			var refusal = g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = GaiaPlanet }, "A Gaia planet takes no terraforming");

			g.Expect("refused without an exception", true, refusal.Clean);
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-22")]
		public void TheMineOfATerraformingActionCannotGoOnATransdimPlanetTurnedGaia()
		{
			// Owner ruling 2026-12-03; RB p.10: a Gaia planet made by a Gaia project is a Gaia planet for every rule. The Terrans'
			// own Gaiaformer stands on it, so the mine would be accepted in an ordinary turn (ACT-MINE-22)
			var g = WithGaiaformedPlanet();
			g.Play(Race.Taklons, Pass(FreeBooster(g)));
			g.Edit(Race.Terrans, state => SetPower(state, 0, 0, 12));
			g.Play(Race.Terrans, new PowerAction { ActionId = PowerActionType.Gain1TerraformingStep });

			var refusal = g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = Transdim }, "A Gaia planet takes no terraforming");

			g.Expect("refused without an exception", true, refusal.Clean);
			g.Expect("structure on the planet", BuildingType.Gaiaformer, g.Hex(Transdim).Buildings.Single().Type);
		}

		/// <summary>The Terrans, first in round 1, with 2 Q.I.C., power in area III and plenty of ore and credits.</summary>
		private static RuleGame WithGaiaPlanetInReach()
		{
			return RuleGame.Start(Race.Terrans, Race.Taklons).SkipSetupWithDefaults().Edit(Race.Terrans, state =>
			{
				SetPower(state, 0, 0, 12);
				state.Resources.Ores = 15;
				state.Resources.Credits = 15;
				state.Resources.Qic = 2;
			});
		}

		private static RuleGame WithGaiaformedPlanet()
		{
			var g = RuleGame.Start(Race.Terrans, Race.Taklons)
				.SkipSetupWithDefaults()
				.Edit(Race.Terrans, state => state.Resources.Qic = 1);
			g.Play(Race.Terrans, new StartGaiaProjectAction { HexId = Transdim });
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Taklons, Pass(FreeBooster(g)));
			g.Play(Race.Terrans, Pass(FreeBooster(g)));
			g.SkipToRound(2);
			g.Expect("planet after the Gaia phase", PlanetType.Gaia, g.Hex(Transdim).ActualPlanetType);
			return g.Edit(Race.Terrans, state =>
			{
				state.Resources.Ores = 10;
				state.Resources.Credits = 10;
			});
		}
	}
}
