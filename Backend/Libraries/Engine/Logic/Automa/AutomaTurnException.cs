using System;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.Logic.Automa
{
	/// <summary>
	/// The Automa's move failed: a bug to fix, not a move to refuse. It names the game and the cards in play.
	/// </summary>
	public class AutomaTurnException : Exception
	{
		// The game is the state before the failing action
		public AutomaTurnException(GaiaProjectGame game, Exception inner)
			: base(Describe(game), inner)
		{
		}

		private static string Describe(GaiaProjectGame game)
		{
			var round = game.Rounds?.CurrentRound ?? 0;
			var automa = game.Players?.SingleOrDefault(p => p.IsAutoma)?.Automa;
			var deck = round >= 1 && automa != null && round <= automa.Decks.Count
				? automa.Decks[round - 1].Cards
				: null;
			string Card(int position) => deck != null && position >= 1 && position <= deck.Count
				? deck[position - 1].ToString()
				: "none";

			var head = $"The Automa's move failed in game {game.Id}: round {round}";
			if (game.CurrentPhaseId == GamePhase.Rounds && automa != null && deck != null)
			{
				try
				{
					var draw = AutomaDeck.Draw(automa, round);
					if (!draw.Passes)
					{
						return $"{head}, cards drawn {draw.Drawn}, action card {draw.ActionCard}, support card {draw.SupportCard}";
					}
				}
				catch (ArgumentOutOfRangeException)
				{
					// A deck that cannot be drawn from is the bug being reported: fall through to the last cards drawn
				}
			}

			// Setup or a pass: no card turn is known, so the cards named are the ones last drawn
			var drawn = automa?.Drawn ?? 0;
			var step = game.CurrentPhaseId == GamePhase.Rounds ? "passing" : "setup";
			return $"{head}, {step}, cards drawn {drawn}, last drawn: action card {Card(drawn)}, support card {Card(drawn - 1)}";
		}
	}
}
