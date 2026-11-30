using System;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Players;

namespace GaiaProject.Engine.Logic.Automa
{
	/// <summary>
	/// What a turn draws: the number of cards drawn after it, the action card (null when the Automa passes) and the
	/// support card.
	/// </summary>
	public sealed record AutomaDraw(int Drawn, int? ActionCard, int SupportCard, bool Passes);

	/// <summary>
	/// Reads the Automa's deck of the round: what a turn draws, the booster it takes on passing and the cards its panel shows.
	/// </summary>
	public static class AutomaDeck
	{
		private const int BottomCards = 3;

		public static AutomaDraw Draw(AutomaState state, int round)
		{
			var deck = state.Decks[round - 1].Cards;
			var drawn = state.Drawn;
			if (drawn == 0)
			{
				return new AutomaDraw(2, deck[1], deck[0], false);
			}
			if (drawn == deck.Count)
			{
				return new AutomaDraw(drawn, null, deck[drawn - 1], true);
			}

			var card = deck[drawn];
			var passes = drawn >= deck.Count - BottomCards && AutomaCards.Get(card).PassX;
			return new AutomaDraw(drawn + 1, passes ? null : card, deck[drawn - 1], passes);
		}

		public static RoundBoosterType PassBooster(GaiaProjectGame game, DecisionCard support) =>
			game.BoardState.RoundBoosters.AvailableRoundBooster
				.Where(b => !b.IsTaken)
				.ElementAt(support.PassBooster - 1)
				.Id;

		public static (int? Action, int? Support, int[] Discard, int CardsLeft) Shown(AutomaState state, int round)
		{
			var deck = state.Decks[Math.Clamp(round, 1, GaiaProjectGame.LastRound) - 1].Cards;
			var drawn = state.Drawn;
			return (
				drawn >= 2 ? deck[drawn - 1] : (int?)null,
				drawn >= 2 ? deck[drawn - 2] : (int?)null,
				deck.Take(Math.Max(0, drawn - 2)).ToArray(),
				deck.Count - drawn);
		}
	}
}
