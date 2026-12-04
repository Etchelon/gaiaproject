using System;
using System.Collections;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Catalog;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.LostFleet
{
	/// <summary>The components a game is set up from, by its expansion (game option).</summary>
	public class CatalogTests
	{
		[Theory]
		[Trait("Rule", "LF-OPT-02")]
		[InlineData(typeof(Race), 15)]                        // 14 factions and None (RB p.2)
		[InlineData(typeof(RoundScoringTileType), 10)]        // RB p.5
		[InlineData(typeof(FinalScoringTileType), 6)]         // RB p.5
		[InlineData(typeof(StandardTechnologyTileType), 9)]   // RB p.4
		[InlineData(typeof(AdvancedTechnologyTileType), 15)]  // RB p.4
		[InlineData(typeof(RoundBoosterType), 10)]            // RB p.5
		[InlineData(typeof(FederationTokenType), 7)]          // six types and the Gleens' one (RB p.2)
		[InlineData(typeof(PowerActionType), 7)]              // research board
		[InlineData(typeof(QicActionType), 3)]                // research board
		public void ABaseGameIsSetUpFromTheBaseComponents(Type component, int expected)
		{
			// The catalog is generic over the enum: the theory names the enum as a type, so it is called through reflection
			var inPlay = typeof(GameCatalog).GetMethod(nameof(GameCatalog.InPlay))!
				.MakeGenericMethod(component)
				.Invoke(null, new object[] { Expansion.None });

			Assert.Equal(expected, ((IEnumerable)inPlay!).Cast<object>().Count());
		}

		[Theory]
		[Trait("Kind", "Other")]
		[InlineData(typeof(RoundBoosterType), 14)]            // LF p.3: the new ones shuffled in with the base game's
		[InlineData(typeof(RoundScoringTileType), 13)]        // LF p.3
		[InlineData(typeof(FinalScoringTileType), 9)]         // LF p.3
		[InlineData(typeof(AdvancedTechnologyTileType), 21)]  // LF p.3
		public void ALostFleetGameAddsTheNewTiles(Type component, int inPlay)
		{
			var components = typeof(GameCatalog).GetMethod(nameof(GameCatalog.InPlay))!
				.MakeGenericMethod(component)
				.Invoke(null, new object[] { Expansion.LostFleet });

			Assert.Equal(inPlay, ((IEnumerable)components!).Cast<object>().Count());
		}

		[Fact]
		[Trait("Rule", "LF-OPT-02")]
		public void ABaseGameOffersTheFourteenFactions()
		{
			// RB p.2: seven double-sided faction boards, one colour each
			var factions = GameCatalog.Factions(Expansion.None);

			Assert.Equal(14, factions.Count);
			Assert.DoesNotContain(Race.None, factions);
			var byColour = factions.GroupBy(RaceUtils.GetColor).ToList();
			Assert.Equal(7, byColour.Count);
			Assert.All(byColour, colour => Assert.Equal(2, colour.Count()));
		}

		private static readonly Race[] NewFactions = { Race.Darkanians, Race.Tinkeroids, Race.Moweyds, Race.SpaceGiants };

		[Fact]
		[Trait("Kind", "Other")]
		public void OnlyTheFinishedNewFactionsAreInTheDraws()
		{
			// Part 7b finishes the Darkanians and the Space Giants: every draw and picker of a Lost Fleet game holds them. The
			// Tinkeroids and the Moweyds stay unfinished: only a dictated setup of a Lost Fleet game may name them
			var lostFleet = GameCatalog.Factions(Expansion.LostFleet);
			var baseGame = GameCatalog.Factions(Expansion.None);
			var dictatableLostFleet = GameCatalog.DictatableFactions(Expansion.LostFleet);
			var dictatableBase = GameCatalog.DictatableFactions(Expansion.None);

			Assert.Equal(14, baseGame.Count);
			Assert.All(NewFactions, f => Assert.DoesNotContain(f, baseGame));
			Assert.Equal(baseGame.Append(Race.Darkanians).Append(Race.SpaceGiants).ToHashSet(), lostFleet.ToHashSet());
			Assert.Equal(16, lostFleet.Count);
			Assert.DoesNotContain(Race.Tinkeroids, lostFleet);
			Assert.DoesNotContain(Race.Moweyds, lostFleet);
			Assert.Equal(18, dictatableLostFleet.Count);
			Assert.Equal(18, dictatableLostFleet.Distinct().Count());
			Assert.Equal(lostFleet.ToHashSet(), dictatableLostFleet.Where(lostFleet.Contains).ToHashSet());
			Assert.Equal(new[] { Race.Tinkeroids, Race.Moweyds }.ToHashSet(), dictatableLostFleet.Where(f => !lostFleet.Contains(f)).ToHashSet());
			Assert.Equal(baseGame, dictatableBase);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-01")]
		public void TheNewFactionsArePinkAndTurquoise()
		{
			// LF p.7: two new sets of coloured components; LF art Races/Boards_original: the pair of a colour shares a board
			var pink = RaceUtils.GetColor(Race.Darkanians);
			var turquoise = RaceUtils.GetColor(Race.Moweyds);
			var baseColours = GameCatalog.Factions(Expansion.None).Select(RaceUtils.GetColor).ToHashSet();

			Assert.Equal(pink, RaceUtils.GetColor(Race.Tinkeroids));
			Assert.Equal(turquoise, RaceUtils.GetColor(Race.SpaceGiants));
			Assert.NotEqual(pink, turquoise);
			Assert.DoesNotContain(pink, baseColours);
			Assert.DoesNotContain(turquoise, baseColours);
		}

		[Fact]
		[Trait("Rule", "LF-OPT-02")]
		public void AnUnknownExpansionHasNoComponents()
		{
			// game option: a game is a base game or a Lost Fleet game, nothing else
			var unknown = (Expansion)99;

			Assert.Throws<ArgumentOutOfRangeException>(() => GameCatalog.InPlay<Race>(unknown));
			Assert.Throws<ArgumentOutOfRangeException>(() => GameCatalog.IsInPlay(unknown, Race.Terrans));
			Assert.Throws<ArgumentOutOfRangeException>(() => GameCatalog.OnShips<StandardTechnologyTileType>(unknown));
		}

		[Fact]
		[Trait("Rule", "LF-OPT-02")]
		public void AFactionOutsideTheGamesSetCannotBeChosen()
		{
			// game option: a faction can only be chosen among those of the game's set
			var g = RuleGame.StartWithoutRaces(2, new GameOptions { GameName = "Catalog", FactionSelectionMode = RaceSelectionMode.TurnOrder });

			var unknown = g.RefusesAs("P1", new SelectRaceAction { Race = (Race)99 }, "not part of this game");
			var none = g.RefusesAs("P1", new SelectRaceAction { Race = Race.None }, "not part of this game");

			Assert.True(unknown.Clean);
			Assert.True(none.Clean);
		}
	}
}
