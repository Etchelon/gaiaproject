using System;
using System.Linq;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.Logic.Automa
{
	/// <summary>
	/// The Automa's move failed: a bug to fix, not a move to refuse. It names the game and the cards in play.
	/// </summary>
	public class AutomaTurnException : Exception
	{
		public AutomaTurnException(GaiaProjectGame game, Exception inner)
			: base(Describe(game), inner)
		{
		}

		private static string Describe(GaiaProjectGame game)
		{
			var round = game.Rounds?.CurrentRound ?? 0;
			var automa = game.Players?.SingleOrDefault(p => p.IsAutoma)?.Automa;
			var drawn = automa?.Drawn ?? 0;
			var deck = round >= 1 && automa != null && round <= automa.Decks.Count
				? automa.Decks[round - 1].Cards
				: null;
			string Card(int position) => deck != null && position >= 1 && position <= deck.Count
				? deck[position - 1].ToString()
				: "none";
			return $"The Automa's move failed in game {game.Id}: round {round}, cards drawn {drawn}, action card {Card(drawn)}, support card {Card(drawn - 1)}";
		}
	}
}
