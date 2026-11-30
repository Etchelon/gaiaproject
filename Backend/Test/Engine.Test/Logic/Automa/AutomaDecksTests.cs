using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Automa;
using Xunit;

namespace Engine.Test.Logic.Automa
{
	public class AutomaDecksTests
	{
		public static IEnumerable<object[]> AllDifficultiesAndSeeds() =>
			from difficulty in Enum.GetValues<AutomaDifficulty>()
			from seed in Enumerable.Range(0, 20)
			select new object[] { difficulty, seed };

		[Theory]
		[InlineData(AutomaDifficulty.Automalein, 6)]
		[InlineData(AutomaDifficulty.Automa, 7)]
		[InlineData(AutomaDifficulty.Automaechtig, 8)]
		[InlineData(AutomaDifficulty.Ultoma, 9)]
		[InlineData(AutomaDifficulty.Alptrauma, 9)]
		public void DeckSizesOfEveryRound(AutomaDifficulty difficulty, int roundOne)
			=> Assert.Equal(Enumerable.Range(roundOne, 6), AutomaDecks.Deal(difficulty, new Random(3)).Decks.Select(d => d.Cards.Count));

		[Theory]
		[MemberData(nameof(AllDifficultiesAndSeeds))]
		public void EachRoundIsThePreviousPlusOneSetAsideCard(AutomaDifficulty difficulty, int seed)
		{
			var state = AutomaDecks.Deal(difficulty, new Random(seed));
			Assert.Superset(AutomaRules.StartingCards(difficulty).ToHashSet(), state.Decks[0].Cards.ToHashSet());
			for (var r = 1; r < 6; r++)
			{
				var added = state.Decks[r].Cards.Except(state.Decks[r - 1].Cards).ToList();
				Assert.Single(added);
				Assert.Superset(state.Decks[r - 1].Cards.ToHashSet(), state.Decks[r].Cards.ToHashSet());
				Assert.DoesNotContain(added[0], AutomaRules.StartingCards(difficulty));
				Assert.DoesNotContain(added[0], AutomaRules.RemovedCards(difficulty));
			}
			Assert.Equal(state.Decks[5].Cards.Count, state.Decks[5].Cards.Distinct().Count());
			Assert.Equal(4, state.SetupCards.Distinct().Count());
			Assert.All(state.SetupCards, c => Assert.InRange(c, 1, 17));
			Assert.Equal(0, state.Drawn);
		}

		[Fact]
		public void AutomaleinNeverDealsCardTwo()
		{
			for (var seed = 0; seed < 20; seed++)
			{
				var state = AutomaDecks.Deal(AutomaDifficulty.Automalein, new Random(seed));
				Assert.All(state.Decks, d => Assert.DoesNotContain(2, d.Cards));
			}
		}

		[Fact]
		public void ASeedGivesOneDeal()
		{
			Assert.Equal(
				GameDocumentSerializer.ToJson(AutomaDecks.Deal(AutomaDifficulty.Ultoma, new Random(7))),
				GameDocumentSerializer.ToJson(AutomaDecks.Deal(AutomaDifficulty.Ultoma, new Random(7))));
		}

		[Fact]
		public void DecksAreShuffled()
		{
			var orders = Enumerable.Range(0, 20)
				.Select(seed => string.Join(",", AutomaDecks.Deal(AutomaDifficulty.Automa, new Random(seed)).Decks[5].Cards))
				.Distinct();
			Assert.True(orders.Count() > 1);
		}
	}
}
