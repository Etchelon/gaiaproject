using System.Collections.Generic;
using System.Linq;

namespace GaiaProject.Engine.Model.Players
{
	public class AutomaRoundDeck
	{
		public List<int> Cards { get; set; } = new List<int>();

		public AutomaRoundDeck Clone()
		{
			return new AutomaRoundDeck { Cards = Cards.ToList() };
		}
	}

	public class AutomaState
	{
		/// <summary>Decks[r - 1].Cards is round r's deck, top card first.</summary>
		public List<AutomaRoundDeck> Decks { get; set; } = new List<AutomaRoundDeck>();
		public List<int> SetupCards { get; set; } = new List<int>();
		public int Drawn { get; set; }

		public AutomaState Clone()
		{
			return new AutomaState
			{
				Decks = Decks.Select(d => d.Clone()).ToList(),
				SetupCards = SetupCards.ToList(),
				Drawn = Drawn
			};
		}
	}
}
