using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Abstractions;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Logic.Entities.Effects.Gains;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;

namespace GaiaProject.Engine.Logic.ActionHandlers.Rounds
{
	/// <summary>
	/// One Automa turn: a card turn or its pass. Each step is applied through an effect of its own, so that two steps of
	/// the same kind never meet the single-instance effects of the effects applier.
	/// </summary>
	public class AutomaTurnActionHandler : ActionHandlerBase<AutomaTurnAction>
	{
		protected override List<Effect> HandleImpl(GaiaProjectGame game, AutomaTurnAction action)
		{
			var round = game.Rounds.CurrentRound;
			var draw = AutomaDeck.Draw(Player.Automa, round);
			var support = AutomaCards.Get(draw.SupportCard);
			return draw.Passes
				? Pass(game, action, draw, support, round)
				: PlayCard(game, action, draw, AutomaCards.Get(draw.ActionCard!.Value), support);
		}

		private List<Effect> PlayCard(GaiaProjectGame game, AutomaTurnAction action, AutomaDraw draw, DecisionCard card, DecisionCard support)
		{
			var plan = AutomaPlanner.PlanCardTurn(game, card, support);
			action.Summary = $"plays card {card.Number} with support card {support.Number}: {plan.Summary}";

			var effects = new List<Effect> { SetDrawn(draw.Drawn) };
			effects.AddRange(plan.Steps.Select(step => new RawStateChangeEffect(ctx =>
			{
				AutomaStepApplier.Apply(ctx.Game, step, ctx.Action.Id);
				return (ctx.Game, null);
			})));
			effects.AddRange(plan.Vp.Select(vp => new PointsGain(vp.Points, vp.Source)));
			effects.AddRange(plan.Steps
				.OfType<ResearchStep>()
				.Where(step => step.TakesAdvancedTile)
				.Select(step => new LogEffect($"removes the advanced tile of {step.Track.ToDescription()}")));

			// The person is offered power as for any neighbour's build, measured on the board before the turn
			var built = plan.Steps
				.Select(step => step switch
				{
					BuildMineStep mine => mine.HexId,
					UpgradeStep upgrade => upgrade.HexId,
					_ => null
				})
				.FirstOrDefault(hexId => hexId != null);
			if (built != null)
			{
				var hex = game.BoardState.Map.Hexes.Single(h => h.Id == built);
				effects.AddRange(PowerManagementUtils.GetChargePowerEffects(hex, new MapService(game.BoardState.Map), action, game));
			}

			// Waiting for the person's answer ends the turn as a person's build and pass does: passing the turn as well
			// would clear the decision
			if (effects.OfType<PendingDecisionEffect>().Any())
			{
				effects.Add(new AutoPassAfterPendingDecisionsEffect());
			}
			else
			{
				effects.Add(new PassTurnToPlayerEffect(TurnOrderUtils.GetNextPlayer(PlayerInGame.AutomaId, game, true)));
			}
			return effects;
		}

		private List<Effect> Pass(GaiaProjectGame game, AutomaTurnAction action, AutomaDraw draw, DecisionCard support, int round)
		{
			var deck = Player.Automa.Decks[round - 1].Cards;
			action.Summary = Player.Automa.Drawn == deck.Count
				? "passes (no card left)"
				: $"passes (card {deck[draw.Drawn - 1]} carries the pass mark)";

			var effects = new List<Effect>();
			var tile = game.BoardState.ScoringBoard.ScoringTiles.Single(t => t.RoundNumber == round).Id;
			var vp = AutomaRules.WithDifficulty(AutomaRules.PassVp(tile, round), game.Options.Automa.Difficulty);
			if (vp > 0)
			{
				effects.Add(new PointsGain(vp, "round scoring tile"));
			}

			var isLastRound = round == GaiaProjectGame.LastRound;
			if (!isLastRound)
			{
				var booster = AutomaDeck.PassBooster(game, support);
				effects.Add(new AcquireRoundBoosterEffect(booster, Player.State.RoundBooster?.Id));
				effects.Add(new LogEffect($"takes the round booster {booster.ToDescription()}"));
			}
			effects.Add(SetDrawn(0));
			effects.Add(new PlayerPassedEffect());

			var person = game.Players.Single(p => !p.IsAutoma);
			if (!person.HasPassed)
			{
				effects.Add(new PassTurnToPlayerEffect(person.Id));
			}
			else if (!isLastRound)
			{
				effects.Add(new NextTurnEffect());
			}
			return effects;
		}

		private static RawStateChangeEffect SetDrawn(int drawn) => new(ctx =>
		{
			ctx.Game.GetPlayer(PlayerInGame.AutomaId).Automa.Drawn = drawn;
			return (ctx.Game, null);
		});

		protected override (bool isValid, string errorMessage) Validate(GaiaProjectGame game, AutomaTurnAction action)
		{
			if (game.CurrentPhaseId != GamePhase.Rounds)
			{
				return (false, "The Automa plays its card turns in the rounds phase only.");
			}
			if (!Player.IsAutoma || game.CurrentPlayerId != PlayerInGame.AutomaId)
			{
				return (false, "It is not the Automa's turn.");
			}
			if (game.PendingDecisions.Any())
			{
				return (false, "The Automa waits for a pending decision.");
			}
			return (true, null);
		}
	}
}
