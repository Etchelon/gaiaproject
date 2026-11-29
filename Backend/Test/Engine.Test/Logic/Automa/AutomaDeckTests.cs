using System.Linq;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Model.Players;
using Xunit;

namespace Engine.Test.Logic.Automa
{
	public class AutomaDeckTests
	{
		// Round 1's deck, top card first: of the bottom three (7, 5, 13) only card 5 carries the pass mark.
		private static AutomaState State(int drawn) => new AutomaState
		{
			Decks = new[] { new AutomaRoundDeck { Cards = new[] { 4, 8, 1, 2, 7, 5, 13 }.ToList() } }
				.Concat(Enumerable.Range(0, 5).Select(_ => new AutomaRoundDeck { Cards = new[] { 1, 2, 3 }.ToList() }))
				.ToList(),
			Drawn = drawn
		};

		[Fact]
		public void TheFirstTurnDrawsTwo() => Assert.Equal(new AutomaDraw(2, 8, 4, false), AutomaDeck.Draw(State(drawn: 0), 1));

		// Card 1 has the pass mark but is not one of the bottom three
		[Fact]
		public void ALaterTurnDrawsOne() => Assert.Equal(new AutomaDraw(3, 1, 8, false), AutomaDeck.Draw(State(drawn: 2), 1));

		[Fact]
		public void ABottomCardWithoutTheMarkIsPlayed() => Assert.Equal(new AutomaDraw(5, 7, 2, false), AutomaDeck.Draw(State(drawn: 4), 1));

		[Fact]
		public void ABottomCardWithTheMarkPasses() => Assert.Equal(new AutomaDraw(6, null, 7, true), AutomaDeck.Draw(State(drawn: 5), 1));

		[Fact]
		public void AnEmptyDeckPasses() => Assert.Equal(new AutomaDraw(7, null, 13, true), AutomaDeck.Draw(State(drawn: 7), 1));

		[Fact]
		public void ThePanelShowsTheLastTwoCards()
		{
			var (action, support, discard, cardsLeft) = AutomaDeck.Shown(State(drawn: 4), 1);
			Assert.Equal((2, 1, 3), (action, support, cardsLeft));
			Assert.Equal(new[] { 4, 8 }, discard);

			(action, support, discard, cardsLeft) = AutomaDeck.Shown(State(drawn: 0), 1);
			Assert.Null(action);
			Assert.Null(support);
			Assert.Empty(discard);
			Assert.Equal(7, cardsLeft);
		}
	}
}
