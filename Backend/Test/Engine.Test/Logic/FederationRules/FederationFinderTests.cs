using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.Entities.Effects.Costs;
using GaiaProject.Engine.Logic.FederationRules;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Xunit;

namespace Engine.Test.Logic.FederationRules
{
	public class FederationFinderTests
	{
		private static readonly string[] Base = { "3-16", "3-18", "3-12" };

		/// <summary>The Terrans' planetary institute on 3-16 (3) next to a trading station on 3-18 (2), and a trading station on 3-12 (2), a space (3-14) away.</summary>
		private static FederationScene BaseScene() => FederationScene.For(Race.Terrans)
			.Build("3-16", BuildingType.PlanetaryInstitute)
			.Build("3-18", BuildingType.TradingStation)
			.Build("3-12", BuildingType.TradingStation);

		/// <summary>The Ivits' first federation (1-18, 1-17, 2-10 and a satellite on 2-5, 7 in all) with one token, and Q.I.C. for satellites.</summary>
		private static FederationScene IvitsWithFirstFederation() => FederationScene.For(Race.Ivits)
			.Build("1-18", BuildingType.PlanetaryInstitute)
			.Build("1-17", BuildingType.TradingStation)
			.Build("2-10", BuildingType.TradingStation)
			.ExistingFederation("1-18", "1-17", "2-10", "2-5")
			.Token(FederationTokenType.Credits)
			.Qic(2);

		private static string Join(IEnumerable<string> ids) => string.Join(",", ids);

		[Fact]
		public void GroupsAreAdjacentLooseStructures()
		{
			var finder = BaseScene().Finder();

			Assert.Equal(2, finder.Groups.Count);
			Assert.Equal("3-12", Join(finder.Groups[0].HexIds));
			Assert.Equal(2, finder.Groups[0].PowerValue);
			Assert.Equal("3-16,3-18", Join(finder.Groups[1].HexIds));
			Assert.Equal(5, finder.Groups[1].PowerValue);
		}

		[Fact]
		public void TheBaseFederationIsSuggested()
		{
			var suggestions = BaseScene().Finder().Suggest();

			var suggestion = Assert.Single(suggestions.Suggestions);
			Assert.Equal(new[] { "3-12", "3-16", "3-18" }, suggestion.Buildings);
			Assert.Equal(new[] { "3-14" }, suggestion.Satellites);
			Assert.Equal(7, suggestion.PowerValue);
			Assert.False(suggestions.MoreExist);
			Assert.True(suggestions.Complete);
		}

		[Fact]
		public void JudgeAcceptsTheBaseFederation()
		{
			var selection = BaseScene().Finder().Judge(Base, new[] { "3-14" });

			Assert.True(selection.IsLegal);
			Assert.Null(selection.Error);
			Assert.Equal(7, selection.PowerValue);
		}

		[Fact]
		public void SelectingOneHexOfAGroupTakesTheGroup()
		{
			var selection = BaseScene().Finder().Judge(new[] { "3-16", "3-12" }, new[] { "3-14" });

			Assert.True(selection.IsLegal);
			Assert.Equal(new[] { "3-12", "3-16", "3-18" }, selection.Buildings);
		}

		[Fact]
		public void AHexThatIsNotALooseStructureIsRefused()
		{
			var finder = BaseScene().Finder();

			var planet = finder.Judge(new[] { "3-16", "3-18", "2-0" }, new string[0]);
			var unknown = finder.Judge(new[] { "nowhere" }, null);

			Assert.False(planet.IsLegal);
			Assert.Contains("2-0", planet.Error);
			Assert.False(unknown.IsLegal);
			Assert.Contains("nowhere", unknown.Error);
		}

		[Fact]
		public void AStructureAlreadyInAFederationIsRefused()
		{
			var finder = BaseScene()
				.Build("4-0", BuildingType.AcademyLeft)
				.Build("4-4", BuildingType.AcademyRight)
				.ExistingFederation("3-16", "3-18", "3-14", "3-12")
				.Finder();

			var selection = finder.Judge(new[] { "3-16", "4-0", "4-4" }, new[] { "3-13" });

			Assert.False(selection.IsLegal);
			Assert.Contains("another federation", selection.Error);
		}

		[Fact]
		public void ASatelliteOnAPlanetIsRefused()
		{
			var selection = BaseScene().Finder().Judge(Base, new[] { "3-12" });

			Assert.False(selection.IsLegal);
			Assert.Contains("planet", selection.Error);
		}

		[Fact]
		public void TheSameSpaceTwiceIsRefused()
		{
			var selection = BaseScene().Finder().Judge(Base, new[] { "3-14", "3-14" });

			Assert.False(selection.IsLegal);
			Assert.Contains("twice", selection.Error);
		}

		[Fact]
		public void ASpaceHoldingTheOwnSatelliteIsRefused()
		{
			var finder = BaseScene()
				.Build("4-0", BuildingType.AcademyLeft)
				.Build("4-4", BuildingType.AcademyRight)
				.ExistingFederation("4-0", "4-4", "4-1")
				.Finder();

			var selection = finder.Judge(new[] { "3-16", "3-18", "3-12" }, new[] { "4-1" });

			Assert.False(selection.IsLegal);
			Assert.Contains("already have a satellite", selection.Error);
		}

		[Fact]
		public void AFederationNextToAnotherOwnFederationIsRefused()
		{
			var scene = BaseScene()
				.Build("4-0", BuildingType.AcademyLeft)
				.Build("4-4", BuildingType.AcademyRight)
				.ExistingFederation("4-0", "4-4", "3-13");
			var finder = scene.Finder();

			var selection = finder.Judge(Base, new[] { "3-14" });

			Assert.False(selection.IsLegal);
			Assert.Contains("next to one of your federations", selection.Error);
			Assert.Equal(new[] { "3-12", "3-16", "3-18" }, selection.Buildings);
			Assert.DoesNotContain(finder.Groups, g => g.HexIds.Contains("3-16"));
			var map = new MapService(scene.Game.BoardState.Map);
			var forbidden = new[] { "4-0", "4-4", "3-13" }.SelectMany(h => map.GetAdjacentHexes(h)).Select(h => h.Id).ToHashSet();
			Assert.DoesNotContain(finder.SatelliteHexes, forbidden.Contains);
			Assert.Empty(finder.Suggest().Suggestions);
		}

		[Fact]
		public void PlanetsApartAreNotConnected()
		{
			var selection = BaseScene().Finder().Judge(Base, new string[0]);

			Assert.Contains("not connected", selection.Error);
		}

		[Fact]
		public void TooLittlePowerIsRefused()
		{
			var finder = FederationScene.For(Race.Terrans)
				.Build("3-16", BuildingType.PlanetaryInstitute)
				.Build("3-18", BuildingType.TradingStation)
				.Finder();

			var selection = finder.Judge(new[] { "3-16", "3-18" }, new string[0]);

			Assert.Contains("doesn't have enough power", selection.Error);
			Assert.Empty(finder.Suggest().Suggestions);
		}

		[Fact]
		public void AnEmptySelectionIsRefusedForWantOfPower()
		{
			var selection = BaseScene().Finder().Judge(new string[0], new string[0]);

			Assert.Contains("doesn't have enough power", selection.Error);
		}

		[Fact]
		public void MoreSatellitesThanNeededAreRefused()
		{
			var finder = FederationScene.For(Race.Terrans)
				.Build("3-16", BuildingType.PlanetaryInstitute)
				.Build("3-18", BuildingType.TradingStation)
				.Build("3-10", BuildingType.TradingStation)
				.Finder();
			var all = new[] { "3-16", "3-18", "3-10" };

			var long_ = finder.Judge(all, new[] { "3-14", "3-9", "3-7" });
			var short_ = finder.Judge(all, new[] { "3-17", "3-15" });

			Assert.Contains("fewer satellites", long_.Error);
			Assert.True(short_.IsLegal, short_.Error);
		}

		[Fact]
		public void ANeedlessPlanetIsRefused()
		{
			var finder = BaseScene().Build("4-0", BuildingType.TradingStation).Finder();

			var selection = finder.Judge(new[] { "3-16", "3-18", "4-0", "3-12" }, new[] { "3-13", "3-14" });
			var suggestions = finder.Suggest().Suggestions.Select(s => Join(s.Buildings) + "+" + Join(s.Satellites)).ToList();

			Assert.Contains("fewer buildings", selection.Error);
			Assert.Contains("3-16,3-18,4-0+3-13", suggestions);
			Assert.Contains("3-12,3-16,3-18+3-14", suggestions);
			Assert.DoesNotContain(suggestions, s => s.StartsWith("3-12,3-16,3-18,4-0"));
		}

		[Fact]
		public void TheXenosNeedSixWithTheirInstitute()
		{
			var finder = FederationScene.For(Race.Xenos)
				.Build("3-16", BuildingType.PlanetaryInstitute)
				.Build("3-18", BuildingType.TradingStation)
				.Build("3-12", BuildingType.Mine)
				.Finder();

			Assert.Equal(6, finder.NeededPower);
			Assert.True(finder.Judge(Base, new[] { "3-14" }).IsLegal);
		}

		[Fact]
		public void SatellitesThePlayerCannotPayForAreNotSuggested()
		{
			var finder = BaseScene().Power(0, 0, 0).Finder();

			var selection = finder.Judge(Base, new[] { "3-14" });

			Assert.Equal(0, finder.MaxSatellites);
			Assert.Empty(finder.Suggest().Suggestions);
			Assert.False(selection.IsLegal);
			Assert.Contains("power tokens", selection.Error);
		}

		[Fact]
		public void MaxSatellitesIsWhatTheCostCheckAccepts()
		{
			var taklons = FederationScene.For(Race.Taklons)
				.Build("3-16", BuildingType.PlanetaryInstitute)
				.Build("3-18", BuildingType.TradingStation)
				.Build("3-12", BuildingType.TradingStation)
				.Power(0, 0, 0)
				.Brainstone(PowerPools.BrainstoneLocation.Bowl1);
			var player = taklons.Game.GetPlayer(taklons.PlayerId);
			var context = new ActionContext(new NullAction { PlayerId = taklons.PlayerId }, taklons.Game);
			var expected = 0;
			while (expected < FederationFinder.SatellitesInGame
				&& ResourceUtils.CanPayCost(PowerTokensCost.Remove(expected + 1, player), context, out _))
			{
				++expected;
			}

			Assert.Equal(1, expected);
			Assert.Equal(expected, taklons.Finder().MaxSatellites);
		}

		[Fact]
		public void NoSatelliteIsLeftAfterTwentyThree()
		{
			var finder = BaseScene().SatellitesBuilt(23).Power(4, 0, 0).Finder();

			var selection = finder.Judge(Base, new[] { "3-14" });

			Assert.Equal(0, finder.MaxSatellites);
			Assert.False(selection.IsLegal);
			Assert.Equal("You have no satellites left.", selection.Error);
		}

		[Fact]
		public void TheIvitsPayWithQic()
		{
			var finder = FederationScene.For(Race.Ivits)
				.Build("3-16", BuildingType.PlanetaryInstitute)
				.Build("3-18", BuildingType.TradingStation)
				.Build("3-12", BuildingType.TradingStation)
				.Power(0, 0, 0)
				.Qic(1)
				.Finder();

			Assert.Equal(1, finder.MaxSatellites);
			Assert.Single(finder.Suggest().Suggestions);
		}

		[Fact]
		public void AnIvitsExpansionAddsToTheirFederation()
		{
			var finder = IvitsWithFirstFederation()
				.Build("2-7", BuildingType.AcademyLeft)
				.Build("2-0", BuildingType.AcademyRight)
				.Build("2-1", BuildingType.Mine)
				.Finder();

			var suggestion = Assert.Single(finder.Suggest().Suggestions);
			var apart = finder.Judge(new[] { "2-0" }, new string[0]);

			Assert.Equal(7, finder.NeededPower);
			Assert.Equal(new[] { "2-0", "2-1", "2-7" }, suggestion.Buildings);
			Assert.Equal(new[] { "2-2" }, suggestion.Satellites);
			Assert.Equal(7, suggestion.PowerValue);
			Assert.Contains("not connected", apart.Error);
			Assert.True(finder.Judge(new[] { "2-0" }, new[] { "2-2" }).IsLegal);
		}

		/// <summary>The federation of 14 (7 and 7 more) with one token: worth one more.</summary>
		private static FederationScene IvitsWithFederationOfFourteen() => FederationScene.For(Race.Ivits)
			.Build("1-18", BuildingType.PlanetaryInstitute)
			.Build("1-17", BuildingType.TradingStation)
			.Build("2-10", BuildingType.TradingStation)
			.Build("2-7", BuildingType.AcademyLeft)
			.Build("2-0", BuildingType.AcademyRight)
			.Build("1-16", BuildingType.IvitsSpaceStation)
			.ExistingFederation("1-18", "1-17", "2-10", "2-5", "2-7", "2-2", "2-0", "1-16")
			.Token(FederationTokenType.Credits)
			.Qic(2);

		[Fact]
		public void AnIvitsFederationWorthOneMoreTokenNeedsNothing()
		{
			var finder = IvitsWithFederationOfFourteen().Finder();

			var selection = finder.Judge(new string[0], new string[0]);

			Assert.True(finder.CanTakeTokenWithoutExpanding);
			Assert.Equal(0, finder.NeededPower);
			Assert.Empty(finder.Suggest().Suggestions);
			Assert.True(selection.IsLegal, selection.Error);
			Assert.Empty(selection.Buildings);
		}

		[Fact]
		public void AnIvitsMineNextToTheFederationJoinsIt()
		{
			var finder = IvitsWithFederationOfFourteen().Build("2-1", BuildingType.Mine).Finder();

			var selection = finder.Judge(new string[0], new string[0]);

			Assert.True(selection.IsLegal, selection.Error);
			Assert.Equal(new[] { "2-1" }, selection.Buildings);
			Assert.Equal(1, selection.PowerValue);
		}

		[Fact]
		public void ALantidsMineOnASharedPlanetCounts()
		{
			var finder = FederationScene.For(Race.Lantids)
				.OtherPlayerBuilds(Race.Terrans, "3-12", BuildingType.Mine)
				.Build("3-12", BuildingType.Mine)
				.Build("3-10", BuildingType.Mine)
				.Build("3-16", BuildingType.PlanetaryInstitute)
				.Build("3-18", BuildingType.TradingStation)
				.Finder();

			var selection = finder.Judge(new[] { "3-16", "3-18", "3-12" }, new[] { "3-14" });

			var shared = Assert.Single(finder.Groups, g => g.HexIds.Contains("3-12"));
			Assert.Equal(new[] { "3-10", "3-12" }, shared.HexIds);
			Assert.Equal(2, shared.PowerValue);
			Assert.True(selection.IsLegal, selection.Error);
			Assert.Equal(7, selection.PowerValue);
		}

		[Fact]
		public void TheLostPlanetCounts()
		{
			var finder = FederationScene.For(Race.Terrans)
				.Build("3-16", BuildingType.PlanetaryInstitute)
				.Build("3-14", BuildingType.LostPlanet)
				.Finder();

			var group = Assert.Single(finder.Groups);
			Assert.Equal(new[] { "3-14", "3-16" }, group.HexIds);
			Assert.Equal(4, group.PowerValue);
			Assert.DoesNotContain("3-14", finder.SatelliteHexes);
		}

		/// <summary>Seven trading stations on planets that touch no other, with power tokens for any satellites: many legal federations.</summary>
		private static FederationScene ManyFederations()
		{
			var scene = FederationScene.For(Race.Terrans).Power(20, 0, 0);
			foreach (var hexId in new[] { "3-18", "3-12", "4-0", "2-10", "4-8", "4-12", "3-6" })
			{
				scene.Build(hexId, BuildingType.TradingStation);
			}
			return scene;
		}

		[Fact]
		public void AtMostSixSuggestionsAndAFlag()
		{
			var suggestions = ManyFederations().Finder().Suggest();

			Assert.Equal(FederationFinder.MaxSuggestions, suggestions.Suggestions.Count);
			Assert.True(suggestions.MoreExist);
			Assert.True(suggestions.Complete);
			var keys = suggestions.Suggestions.Select(s => (s.Satellites.Count, s.PowerValue, s.Buildings.Count + s.Satellites.Count)).ToList();
			Assert.Equal(keys.OrderBy(k => k.Item1).ThenBy(k => k.Item2).ThenBy(k => k.Item3), keys);
		}

		[Fact]
		public void ATinyWorkLimitKeepsWhatWasFound()
		{
			var suggestions = ManyFederations().Finder().Suggest(workLimit: 10);

			Assert.False(suggestions.Complete);
			Assert.True(suggestions.Offers(false));
		}

		[Fact]
		public void TheActionIsOfferedWhenThereIsSomethingToDo()
		{
			var one = new FederationSuggestion(new[] { "3-16" }, new string[0], 7);

			Assert.True(new FederationSuggestions(new[] { one }, false, true).Offers(false));
			Assert.True(new FederationSuggestions(new FederationSuggestion[0], false, false).Offers(false));
			Assert.True(new FederationSuggestions(new FederationSuggestion[0], false, true).Offers(true));
			Assert.False(new FederationSuggestions(new FederationSuggestion[0], false, true).Offers(false));
		}
	}
}
