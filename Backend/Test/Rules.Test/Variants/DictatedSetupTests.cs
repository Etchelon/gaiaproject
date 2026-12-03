using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Commands;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.Variants
{
	/// <summary>
	/// A create command that dictates factions and tiles instead of having them drawn: a development tool for tests and the
	/// browser robot, not a rule of the game.
	/// </summary>
	public class DictatedSetupTests
	{
		private const int Games = 20;

		private static GameOptions Options() => new() { GameName = "Dictated", FactionSelectionMode = RaceSelectionMode.Random, TurnOrderSelectionMode = TurnOrderSelectionMode.Random };

		private static RuleGame Create(DictatedSetup setup, GameOptions? options = null, int players = 2) =>
			RuleGame.Create(new CreateGameCommand { PlayerIds = Enumerable.Range(2, players - 1).Select(RuleGame.SeatId).ToArray(), Options = options ?? Options(), Setup = setup }, RuleGame.SeatId(1));

		[Fact]
		[Trait("Kind", "Other")]
		public void EveryDictatedPieceIsWhereTheSetupPutsIt()
		{
			var setup = new DictatedSetup
			{
				Factions = new[] { Race.Xenos, Race.Terrans },
				RoundScoringTiles = Enum.GetValues<RoundScoringTileType>().Reverse().Take(6).ToArray(),
				FinalScoringTiles = new[] { FinalScoringTileType.Satellites, FinalScoringTileType.BuildingsInAFederation },
				RoundBoosters = Enum.GetValues<RoundBoosterType>().Reverse().Take(5).ToArray(),
				StandardTiles = Enum.GetValues<StandardTechnologyTileType>().Reverse().ToArray(),
				AdvancedTiles = Enum.GetValues<AdvancedTechnologyTileType>().Reverse().Take(6).ToArray(),
			};
			var g = Create(setup);
			var board = g.Game.BoardState;
			var tracks = board.ResearchBoard.Tracks.OrderBy(t => t.Id).ToList();

			g.Expect("faction of P1, the creator", Race.Xenos, g.PlayerById("P1").RaceId);
			g.Expect("faction of P2", Race.Terrans, g.PlayerById("P2").RaceId);
			Assert.Equal(setup.RoundScoringTiles, board.ScoringBoard.ScoringTiles.OrderBy(t => t.RoundNumber).Select(t => t.Id));
			Assert.Equal(setup.FinalScoringTiles, new[] { board.ScoringBoard.FinalScoring1.Id, board.ScoringBoard.FinalScoring2.Id });
			Assert.Equal(setup.RoundBoosters, board.RoundBoosters.AvailableRoundBooster.Select(b => b.Id));
			Assert.Equal(setup.StandardTiles.Take(6), tracks.Select(t => t.StandardTiles.Type));
			Assert.Equal(setup.AdvancedTiles, tracks.Select(t => t.AdvancedTileType));
			Assert.Equal(setup.StandardTiles.Skip(6), board.ResearchBoard.FreeStandardTiles.Select(t => t.Type));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void WhatIsNotDictatedIsDrawnAsUsual()
		{
			var roundTiles = Enum.GetValues<RoundScoringTileType>().Take(6).ToArray();
			var games = Enumerable.Range(0, Games).Select(_ => Create(new DictatedSetup { RoundScoringTiles = roundTiles })).ToList();

			foreach (var g in games)
			{
				var board = g.Game.BoardState;
				var tracks = board.ResearchBoard.Tracks;
				Assert.Equal(roundTiles, board.ScoringBoard.ScoringTiles.OrderBy(t => t.RoundNumber).Select(t => t.Id));
				g.Expect("different final scoring tiles", 2, new[] { board.ScoringBoard.FinalScoring1.Id, board.ScoringBoard.FinalScoring2.Id }.Distinct().Count());
				g.Expect("different round boosters", 5, board.RoundBoosters.AvailableRoundBooster.Select(b => b.Id).Distinct().Count());
				g.Expect("different standard tech tiles", 9, tracks.Select(t => t.StandardTiles.Type).Concat(board.ResearchBoard.FreeStandardTiles.Select(t => t.Type)).Distinct().Count());
				g.Expect("different advanced tech tiles", 6, tracks.Select(t => t.AdvancedTileType).Distinct().Count());
				g.Expect("players with a faction", 2, g.Game.Players.Count(p => p.RaceId.HasValue && p.RaceId != Race.None));
				g.Expect("colours of the factions", 2, g.Game.Players.Select(p => RaceUtils.GetColor(p.RaceId!.Value)).Distinct().Count());
			}
			games[0].Expect("different round boosters across games", true,
				games.Select(g => string.Join(",", g.Game.BoardState.RoundBoosters.AvailableRoundBooster.Select(b => b.Id))).Distinct().Count() > 1);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheAutomaIsDrawnAFactionOfAnotherColourThanTheDictatedOne()
		{
			var options = Options();
			options.Automa = new AutomaOptions();
			var games = Enumerable.Range(0, Games).Select(_ => Create(new DictatedSetup { Factions = new[] { Race.Terrans } }, options, players: 1)).ToList();

			foreach (var g in games)
			{
				var person = g.PlayerById("P1");
				var automa = g.Game.Players.Single(p => p.Id == PlayerInGame.AutomaId);
				g.Expect("faction of the person", Race.Terrans, person.RaceId);
				g.Expect("the Automa has a faction", true, automa.RaceId.HasValue && automa.RaceId != Race.None);
				g.Expect("colours of the two factions", 2, new[] { person.RaceId!.Value, automa.RaceId!.Value }.Select(RaceUtils.GetColor).Distinct().Count());
			}
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheAutomaIsDrawnAnyFactionWhenNoneIsDictated()
		{
			var options = Options();
			options.Automa = new AutomaOptions();

			var g = Create(new DictatedSetup(), options, players: 1);

			var automa = g.Game.Players.Single(p => p.Id == PlayerInGame.AutomaId);
			g.Expect("the Automa has a faction", true, automa.RaceId.HasValue && automa.RaceId != Race.None);
		}

		public static IEnumerable<object[]> IllegalSetups()
		{
			var auction = Options();
			auction.Auction = true;
			var turnOrder = Options();
			turnOrder.FactionSelectionMode = RaceSelectionMode.TurnOrder;
			var roundTiles = Enum.GetValues<RoundScoringTileType>();
			var boosters = Enum.GetValues<RoundBoosterType>();
			return new[]
			{
				new object[] { "five round tiles", new DictatedSetup { RoundScoringTiles = roundTiles.Take(5).ToArray() }, Options(), "exactly 6 round scoring tiles" },
				new object[] { "three final tiles", new DictatedSetup { FinalScoringTiles = Enum.GetValues<FinalScoringTileType>().Take(3).ToArray() }, Options(), "exactly 2" },
				new object[] { "four boosters for 2 players", new DictatedSetup { RoundBoosters = boosters.Take(4).ToArray() }, Options(), "exactly 5 round boosters" },
				new object[] { "eight standard tiles", new DictatedSetup { StandardTiles = Enum.GetValues<StandardTechnologyTileType>().Take(8).ToArray() }, Options(), "exactly 9" },
				new object[] { "seven advanced tiles", new DictatedSetup { AdvancedTiles = Enum.GetValues<AdvancedTechnologyTileType>().Take(7).ToArray() }, Options(), "exactly 6" },
				new object[] { "an unknown round tile", new DictatedSetup { RoundScoringTiles = roundTiles.Take(5).Append((RoundScoringTileType)99).ToArray() }, Options(), "is not one of the game's round scoring tiles" },
				new object[] { "the same booster twice", new DictatedSetup { RoundBoosters = boosters.Take(4).Append(boosters[0]).ToArray() }, Options(), "twice" },
				new object[] { "one faction for two seats", new DictatedSetup { Factions = new[] { Race.Terrans } }, Options(), "one faction per seat: 2" },
				new object[] { "no faction", new DictatedSetup { Factions = new[] { Race.None, Race.Terrans } }, Options(), "is not one of the game's factions" },
				new object[] { "two factions of a colour", new DictatedSetup { Factions = new[] { Race.Terrans, Race.Lantids } }, Options(), "share a faction board" },
				new object[] { "factions chosen in turn order", new DictatedSetup { Factions = new[] { Race.Terrans, Race.Xenos } }, turnOrder, "dealt at random" },
				new object[] { "factions in an auction", new DictatedSetup { Factions = new[] { Race.Terrans, Race.Xenos } }, auction, "in an auction" },
			};
		}

		[Theory]
		[Trait("Kind", "Other")]
		[MemberData(nameof(IllegalSetups))]
		public void AnIllegalSetupIsRefusedWithItsReason(string name, DictatedSetup setup, GameOptions options, string reason)
		{
			Assert.False(string.IsNullOrEmpty(name));
			Assert.Contains(reason, Assert.ThrowsAny<Exception>(() => Create(setup, options)).Message);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ACommandWithoutASetupIsLegal()
		{
			Assert.Null(DictatedSetupValidator.Validate(new CreateGameCommand { PlayerIds = new[] { "P2" }, Options = Options() }));
			Assert.Null(DictatedSetupValidator.Validate(new CreateGameCommand { PlayerIds = new[] { "P2" }, Options = Options(), Setup = new DictatedSetup() }));
		}
	}
}
