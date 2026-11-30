using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Players;

namespace GaiaProject.Engine.Logic.Automa
{
	public static class AutomaDecks
	{
		private const int NumberOfCards = 17;
		private const int NumberOfRounds = 6;
		private const int NumberOfSetupCards = 4;

		public static AutomaState Deal(AutomaDifficulty difficulty, Random random)
		{
			var starting = AutomaRules.StartingCards(difficulty);
			var removed = AutomaRules.RemovedCards(difficulty);
			var setAside = Shuffle(
				Enumerable.Range(1, NumberOfCards).Where(c => !starting.Contains(c) && !removed.Contains(c)).ToList(),
				random).Take(NumberOfRounds).ToList();
			var decks = Enumerable.Range(1, NumberOfRounds)
				.Select(round => new AutomaRoundDeck { Cards = Shuffle(starting.Concat(setAside.Take(round)).ToList(), random) })
				.ToList();
			return new AutomaState
			{
				Decks = decks,
				SetupCards = Shuffle(Enumerable.Range(1, NumberOfCards).ToList(), random).Take(NumberOfSetupCards).ToList(),
				Drawn = 0
			};
		}

		private static List<int> Shuffle(List<int> list, Random random)
		{
			for (var n = list.Count; n > 1; n--)
			{
				var k = random.Next(n);
				(list[k], list[n - 1]) = (list[n - 1], list[k]);
			}
			return list;
		}
	}
}
