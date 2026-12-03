using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;

namespace GaiaProject.Engine.Logic.Automa
{
	public sealed record AutomaVp(int Points, string Source);

	/// <summary>
	/// One Automa card turn: the steps in the order they apply, the VP gains above zero (already raised by the
	/// difficulty), and what was done or why nothing was.
	/// </summary>
	public sealed record AutomaTurnPlan(IReadOnlyList<AutomaStep> Steps, IReadOnlyList<AutomaVp> Vp, string Summary);

	/// <summary>
	/// Plans an Automa card turn on a clone of the game: each step is chosen on the board the steps before it left, so
	/// the game passed in never changes.
	/// </summary>
	public static class AutomaPlanner
	{
		public static AutomaTurnPlan PlanCardTurn(GaiaProjectGame game, DecisionCard action, DecisionCard support)
		{
			var faction = AutomaFactions.Get(game.GetPlayer(PlayerInGame.AutomaId).RaceId!.Value);
			var turn = new Turn(game.Clone(), faction, support);
			AutomaVp gain;
			if (action.Action == AutomaAction.FactionAction)
			{
				foreach (var step in faction.Steps)
				{
					turn.Take(g => FactionStep(g, step, support));
				}
				gain = new AutomaVp(faction.Vp, "faction action");
			}
			else
			{
				turn.Take(g => CardStep(g, action.Action, support));
				if (action.Action == AutomaAction.PowerQic && faction.Ongoing == AutomaOngoing.XenosDoublePowerQic)
				{
					turn.Take(g => AutomaChoices.ChoosePowerQic(g, support));
				}
				gain = new AutomaVp(action.Vp, $"card {action.Number}");
			}

			var difficulty = game.Options.Automa.Difficulty;
			var vp = new[] { gain }
				.Concat(turn.OngoingVp)
				.Select(v => v with { Points = AutomaRules.WithDifficulty(v.Points, difficulty) })
				.Where(v => v.Points > 0)
				.ToList();
			var summary = turn.Done.Count > 0 ? string.Join(", then ", turn.Done) : NothingDone(action.Action);
			return new AutomaTurnPlan(turn.Steps, vp, summary);
		}

		private static AutomaStep CardStep(GaiaProjectGame game, AutomaAction action, DecisionCard support) => action switch
		{
			AutomaAction.BuildMine => (AutomaStep)AutomaChoices.ChooseMine(game, support) ?? AutomaChoices.ChooseUpgrade(game, support),
			AutomaAction.Upgrade => AutomaChoices.ChooseUpgrade(game, support),
			AutomaAction.PowerQic => AutomaChoices.ChoosePowerQic(game, support),
			AutomaAction.ResearchHighest => AutomaChoices.ChooseResearch(game, support, true),
			AutomaAction.ResearchRandom => AutomaChoices.ChooseResearch(game, support, false),
			_ => throw new ArgumentOutOfRangeException(nameof(action), action, "Not a card action.")
		};

		private static AutomaStep FactionStep(GaiaProjectGame game, FactionStep step, DecisionCard support) => step.Kind switch
		{
			AutomaStepKind.BuildMine => (AutomaStep)AutomaChoices.ChooseMine(game, support, step.Range, step.TieBreak) ?? AutomaChoices.ChooseUpgrade(game, support),
			AutomaStepKind.UpgradeElseBuildMine => (AutomaStep)AutomaChoices.ChooseUpgrade(game, support) ?? AutomaChoices.ChooseMine(game, support, step.Range),
			AutomaStepKind.FiraksUpgrade => AutomaChoices.ChooseUpgrade(game, support, UpgradeList.Firaks),
			AutomaStepKind.PowerQic => AutomaChoices.ChoosePowerQic(game, support),
			AutomaStepKind.ResearchRandom => AutomaChoices.ChooseResearch(game, support, false),
			AutomaStepKind.ResearchGaiaProject => AutomaChoices.ResearchOn(game, ResearchTrackType.Gaiaformation),
			_ => throw new ArgumentOutOfRangeException(nameof(step), step.Kind, "Unknown faction step.")
		};

		private static string NothingDone(AutomaAction action) => action switch
		{
			AutomaAction.BuildMine => "no mine to build and nothing to upgrade",
			AutomaAction.Upgrade => "nothing to upgrade",
			AutomaAction.PowerQic => "no power or Q.I.C. action left",
			AutomaAction.FactionAction => "no step of the faction action can be done",
			_ => "no research track to advance"
		};

		private sealed class Turn
		{
			private readonly GaiaProjectGame _game;
			private readonly FactionCard _faction;
			private readonly DecisionCard _support;

			public Turn(GaiaProjectGame game, FactionCard faction, DecisionCard support)
			{
				_game = game;
				_faction = faction;
				_support = support;
			}

			public List<AutomaStep> Steps { get; } = new();

			public List<AutomaVp> OngoingVp { get; } = new();

			public List<string> Done { get; } = new();

			// Chooses a step on the board as it stands, applies it, then the ongoing ability it sets off.
			public void Take(Func<GaiaProjectGame, AutomaStep> choose)
			{
				var step = choose(_game);
				if (step == null)
				{
					return;
				}

				var isNewPlanetType = step is BuildMineStep mine && !_game.GetPlayer(PlayerInGame.AutomaId).State.KnownPlanetTypes.Contains(ColonizedType(HexAt(mine.HexId)));
				Done.Add(Describe(step));
				AutomaStepApplier.Apply(_game, step);
				Steps.Add(step);

				switch (_faction.Ongoing)
				{
					case AutomaOngoing.GeodensFirstPlanetType when isNewPlanetType:
						OngoingVp.Add(new AutomaVp(_faction.OngoingVp, "Geodens ability"));
						break;
					case AutomaOngoing.HadschHallasTradingStation when step is UpgradeStep { To: BuildingType.TradingStation }:
						OngoingVp.Add(new AutomaVp(_faction.OngoingVp, "Hadsch Hallas ability"));
						break;
					case AutomaOngoing.FiraksResearchAfterResearchLab when step is UpgradeStep { To: BuildingType.ResearchLab }:
						Take(g => AutomaChoices.ChooseResearch(g, _support, false));
						break;
				}
			}

			private Hex HexAt(string id) => _game.BoardState.Map.Hexes.Single(h => h.Id == id);

			private static PlanetType ColonizedType(Hex hex) =>
				hex.PlanetType == PlanetType.Transdim ? PlanetType.Gaia : hex.PlanetType!.Value;

			private string Describe(AutomaStep step) => step switch
			{
				BuildMineStep mine => $"builds a mine in {HexAt(mine.HexId).TileWords()}",
				UpgradeStep upgrade => $"upgrades {upgrade.From.ToDescription()} to {upgrade.To.ToDescription()} in {HexAt(upgrade.HexId).TileWords()}",
				PowerQicStep { Power: { } power } => $"takes the power action \"{power.ToDescription()}\"",
				PowerQicStep { Qic: { } qic } => $"takes the Q.I.C. action \"{qic.ToDescription()}\"",
				ResearchStep { TakesAdvancedTile: true } research => $"stays at level 4 in {research.Track.ToDescription()}",
				ResearchStep research => $"advances in {research.Track.ToDescription()}",
				ExploreShipStep explore => $"explores the {LostFleetRules.Name(explore.Ship)}",
				ShipSpaceStep { AlsoCovers: { } left } space =>
					$"takes the {ShipActions.Kind(space.Ship, space.Space)} action of the {LostFleetRules.Name(space.Ship)} and covers its {ShipActions.Kind(space.Ship, left)} action",
				ShipSpaceStep space => $"takes the {ShipActions.Kind(space.Ship, space.Space)} action of the {LostFleetRules.Name(space.Ship)}",
				_ => throw new ArgumentOutOfRangeException(nameof(step), step, "Unknown Automa step.")
			};
		}
	}
}
