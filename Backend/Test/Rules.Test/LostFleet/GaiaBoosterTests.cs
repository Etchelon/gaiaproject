using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.ActionHandlers.Rounds;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The special action of the rulebook's new booster 4, GaiaProjectActionGainPower (LF p.14, Appendix III; LF art
	/// Boards/RoundBoosters/BOOgpr.webp), on the board of TileSteps: the Terrans, first, hold it, with 4, 4 and 0 power tokens
	/// and their one Gaiaformer (Gaia Project level 1). The Transdim planet 1-10 is next to their 1-7, the Transdim planet
	/// 2-17 3 spaces from it; the Titanium planet 4-0 is next to their 3-16.
	/// </summary>
	public class GaiaBoosterTests
	{
		private const string Transdim = "1-10";
		private const string FarTransdim = "2-17";
		private const string Titanium = "4-0";

		[Fact]
		[Trait("Rule", "LF-TILE-05")]
		public void TheBoosterStartsAGaiaProjectWithoutMovingPowerTokens()
		{
			// LF p.14: "perform a 'Start a Gaia Project' action once without needing to move any power tokens into the green Gaia
			// Area, and immediately transform the transdim planet into a Gaia planet"
			var g = Start();
			g.Play(Race.Terrans, Use());
			g.Play(Race.Terrans, Project(Transdim));

			ExpectPower(g, Race.Terrans, 4, 4, 0);
			g.Expect("Terrans' tokens in the Gaia area", 0, g.Player(Race.Terrans).State.Resources.Power.GaiaArea);
			g.Expect("1-10 turned Gaia", true, g.Hex(Transdim).WasGaiaformed);
			g.Expect("planet on 1-10", PlanetType.Gaia, g.Hex(Transdim).ActualPlanetType);
			// RB p.12: the Gaiaformer stands on the planet
			g.Expect("structure on 1-10", BuildingType.Gaiaformer, g.Hex(Transdim).Buildings.Single().Type);
			var state = g.Player(Race.Terrans).State;
			g.Expect("the Gaiaformer on 1-10 available", false, state.Gaiaformers.Single(gf => gf.OnHexId == Transdim).Available);
			g.Expect("Terrans' booster used", true, state.RoundBooster.Used);
			g.Expect("Terrans' decision", PendingDecisionType.PerformConversionOrPassTurn, g.Player(Race.Terrans).Actions.PendingDecision?.Type);
		}

		[Fact]
		[Trait("Rule", "LF-TILE-05")]
		public void TheMineAndTheGaiaformerFollowInTheSameRound()
		{
			// LF p.14: "this means you can build a mine on it as a later action in this round and then use the Gaiaformer again
			// this round". RB p.12: the mine on the Gaia planet of the player's own Gaiaformer costs the mine only (1 ore and 2
			// credits), and the Gaiaformer returns
			var g = Start();
			g.Play(Race.Terrans, Use());
			g.Play(Race.Terrans, Project(Transdim));
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Xenos, Pass(FreeBooster(g)));
			g.Edit(Race.Terrans, state => (state.Resources.Ores, state.Resources.Credits, state.Resources.Qic) = (1, 2, 0));
			// Their one Gaiaformer stands on 1-10: none is available before the mine
			g.Expect("Terrans have an available Gaiaformer before the mine", false,
				GaiaformingUtils.HasAvailableGaiaformer(g.Player(Race.Terrans).State));

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = Transdim });

			g.Expect("round", 1, g.Game.Rounds.CurrentRound);
			g.Expect("structure on 1-10", BuildingType.Mine, g.Hex(Transdim).Buildings.Single().Type);
			g.Expect("Terrans have an available Gaiaformer", true, GaiaformingUtils.HasAvailableGaiaformer(g.Player(Race.Terrans).State));
		}

		[Fact]
		[Trait("Rule", "LF-TILE-05")]
		public void TheActionIsUsedOnceARoundAndAlone()
		{
			// LF p.14: a special action, used "once"; RB p.23: a booster's action cannot be combined with another action. Having
			// taken it, the Terrans cannot build a mine on 4-0 instead, though they could pay it
			var g = Start().Edit(Race.Terrans, state => (state.Resources.Ores, state.Resources.Credits) = (10, 10));
			g.Play(Race.Terrans, Use());

			var mine = g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = Titanium }, "start the Gaia project");
			g.Expect("the mine refused without an exception", true, mine.Clean);
			g.Expect("Terrans' moves", "StartGaiaProject", string.Join(",", g.Player(Race.Terrans).Actions.PossibleActions));

			g.Play(Race.Terrans, Project(Transdim));
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Xenos, Pass(FreeBooster(g)));

			var again = g.Refuses(Race.Terrans, Use(), "already used");
			g.Expect("the second use refused without an exception", true, again.Clean);
		}

		[Fact]
		[Trait("Rule", "LF-TILE-05")]
		public void QicExtendTheRangeOfTheBoostersGaiaProject()
		{
			// LF p.14: "The transdim planet must be within your range. You may still spend Q.I.C.s to increase your range". 2-17
			// is 3 spaces from 1-7, the Terrans' range is 1 (RB p.11: each Q.I.C. adds 2)
			var none = Start().Edit(Race.Terrans, state => state.Resources.Qic = 0);
			none.Play(Race.Terrans, Use());
			var far = none.Refuses(Race.Terrans, Project(FarTransdim), "not in range");
			none.Expect("the far planet refused without an exception", true, far.Clean);
			none.Play(Race.Terrans, Project(Transdim));
			none.Expect("structure on 1-10", BuildingType.Gaiaformer, none.Hex(Transdim).Buildings.Single().Type);

			var one = Start().Edit(Race.Terrans, state => state.Resources.Qic = 1);
			one.Play(Race.Terrans, Use());
			one.Play(Race.Terrans, Project(FarTransdim));
			one.Expect("structure on 2-17", BuildingType.Gaiaformer, one.Hex(FarTransdim).Buildings.Single().Type);
			one.Expect("planet on 2-17", PlanetType.Gaia, one.Hex(FarTransdim).ActualPlanetType);
			one.Expect("Terrans' Q.I.C. after the Gaia project", 0, one.Player(Race.Terrans).State.Resources.Qic);
			ExpectPower(one, Race.Terrans, 4, 4, 0);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void WithoutAGaiaProjectToStartTheBoosterIsRefusedAndStaysUnused()
		{
			// The author's call 2: without an available Gaiaformer the action is refused before the booster is marked as used,
			// and the turn's action is still the Terrans'
			var g = Start().Edit(Race.Terrans, state =>
			{
				state.Gaiaformers.ForEach(gf => gf.Available = false);
				(state.Resources.Ores, state.Resources.Credits) = (10, 10);
			});
			var refusal = g.Refuses(Race.Terrans, Use(), "cannot start a Gaia project");
			g.Expect("refused without an exception", true, refusal.Clean);
			g.Expect("Terrans' booster used", false, g.Player(Race.Terrans).State.RoundBooster.Used);
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = Titanium });
			g.Expect("structure on 4-0", BuildingType.Mine, g.Hex(Titanium).Buildings.Single().Type);

			// Nor with no Transdim planet in reach: 1-10 turned Gaia already, 2-17 out of range without Q.I.C.
			var noPlanet = Start()
				.Edit(Race.Terrans, state => state.Resources.Qic = 0)
				.EditGame(game => game.BoardState.Map.Hexes.Single(h => h.Id == Transdim).WasGaiaformed = true);
			noPlanet.Expect("Transdim planets in the Terrans' reach", 0,
				GaiaformingUtils.TransdimPlanetsInReach(noPlanet.Game, noPlanet.Player(Race.Terrans)).Count);
			var none = noPlanet.Refuses(Race.Terrans, Use(), "cannot start a Gaia project");
			noPlanet.Expect("refused without an exception", true, none.Clean);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ARollbackReplaysTheBoostersGaiaProject()
		{
			// The rollback replays the stored moves from the game's start without validating them, so no arranged position
			var g = TileSteps.StartWithBoosters(
				RoundBoosterType.GaiaProjectActionGainPower, RoundBoosterType.GainOreGainKnowledge,
				RoundBoosterType.GainCreditsGainQic, RoundBoosterType.TerraformActionGainCredits, RoundBoosterType.BoostRangeGainPower);
			g.Play(Race.Terrans, Use());
			var use = g.Game.Actions.Last().Id;
			g.Play(Race.Terrans, Project(Transdim));
			var project = g.Game.Actions.Last().Id;
			g.Play(Race.Terrans, new PassTurnAction());

			// GameManager.GetGameAtAction also replays the PassTurn that follows the action asked for
			var afterProject = g.GameAtAction(project);
			var planet = afterProject.BoardState.Map.Hexes.Single(h => h.Id == Transdim);
			g.Expect("planet on 1-10 after the Gaia project", PlanetType.Gaia, planet.ActualPlanetType);
			g.Expect("structure on 1-10 after the Gaia project", BuildingType.Gaiaformer, planet.Buildings.Single().Type);
			g.Expect("Terrans' tokens in the Gaia area after the Gaia project", 0,
				afterProject.Players.Single(p => p.RaceId == Race.Terrans).State.Resources.Power.GaiaArea);

			var afterUse = g.GameAtAction(use);
			var terrans = afterUse.Players.Single(p => p.RaceId == Race.Terrans).State;
			g.Expect("Terrans' booster used after the use", true, terrans.RoundBooster.Used);
			g.Expect("planet on 1-10 after the use", PlanetType.Transdim, afterUse.BoardState.Map.Hexes.Single(h => h.Id == Transdim).ActualPlanetType);
			g.Expect("Terrans' mark after the use", ShipActionEffect.InstantGaiaProject, terrans.PendingShipEffect);
		}

		/// <summary>The Terrans hold the booster, the Xenos GainOreGainKnowledge; the Terrans' power tokens are 4, 4 and 0.</summary>
		private static RuleGame Start()
		{
			return TileSteps.StartWithBoosters(
					RoundBoosterType.GaiaProjectActionGainPower, RoundBoosterType.GainOreGainKnowledge,
					RoundBoosterType.GainCreditsGainQic, RoundBoosterType.TerraformActionGainCredits, RoundBoosterType.BoostRangeGainPower)
				.Edit(Race.Terrans, state => SetPower(state, 4, 4, 0));
		}

		private static UseRoundBoosterAction Use() => new();

		private static StartGaiaProjectAction Project(string hexId) => new() { HexId = hexId };
	}
}
