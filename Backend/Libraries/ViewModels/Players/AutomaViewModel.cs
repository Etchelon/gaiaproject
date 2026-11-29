using System.Collections.Generic;
using GaiaProject.Engine.Enums;

namespace GaiaProject.ViewModels.Players
{
	/// <summary>A card of the Automa's panel: its number and its text, composed by the server from the card table.</summary>
	public class AutomaCardViewModel
	{
		public int Number { get; set; }
		public string Text { get; set; }
	}

	/// <summary>The Automa's panel: what its round deck shows, never the decks or the setup cards.</summary>
	public class AutomaViewModel
	{
		public AutomaDifficulty Difficulty { get; set; }
		public int CardsLeft { get; set; }
		public List<int> Discard { get; set; }
		/// <summary>Null before the round's first turn.</summary>
		public AutomaCardViewModel ActionCard { get; set; }
		/// <summary>Null before the round's first turn.</summary>
		public AutomaCardViewModel SupportCard { get; set; }
	}
}
