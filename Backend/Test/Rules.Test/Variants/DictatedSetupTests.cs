using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using GaiaProject.Engine.Commands;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.Catalog;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using Rules.Test.Guard;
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

		private static GameOptions LostFleetOptions()
		{
			var options = Options();
			options.Expansion = Expansion.LostFleet;
			return options;
		}

		private static GameOptions SoloLostFleetOptions()
		{
			var options = LostFleetOptions();
			options.Automa = new AutomaOptions();
			return options;
		}

		private static RuleGame Create(DictatedSetup setup, GameOptions? options = null, int players = 2) =>
			RuleGame.Create(new CreateGameCommand { PlayerIds = Enumerable.Range(2, players - 1).Select(RuleGame.SeatId).ToArray(), Options = options ?? Options(), Setup = setup }, RuleGame.SeatId(1));

		[Fact]
		[Trait("Kind", "Other")]
		public void EveryDictatedPieceIsWhereTheSetupPutsIt()
		{
			var setup = new DictatedSetup
			{
				Factions = new[] { Race.Xenos, Race.Terrans },
				RoundScoringTiles = GameCatalog.InPlay<RoundScoringTileType>(Expansion.None).Reverse().Take(6).ToArray(),
				FinalScoringTiles = new[] { FinalScoringTileType.Satellites, FinalScoringTileType.BuildingsInAFederation },
				RoundBoosters = GameCatalog.InPlay<RoundBoosterType>(Expansion.None).Reverse().Take(5).ToArray(),
				StandardTiles = GameCatalog.InPlay<StandardTechnologyTileType>(Expansion.None).Reverse().ToArray(),
				AdvancedTiles = GameCatalog.InPlay<AdvancedTechnologyTileType>(Expansion.None).Reverse().Take(6).ToArray(),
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
			var roundTiles = GameCatalog.InPlay<RoundScoringTileType>(Expansion.None).Take(6).ToArray();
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

		/// <summary>Name, setup, options, players (the Automa not counted) and the reason of the refusal.</summary>
		public static IEnumerable<object[]> IllegalSetups()
		{
			var auction = Options();
			auction.Auction = true;
			var baseSolo = Options();
			baseSolo.Automa = new AutomaOptions();
			var turnOrder = Options();
			turnOrder.FactionSelectionMode = RaceSelectionMode.TurnOrder;
			var roundTiles = GameCatalog.InPlay<RoundScoringTileType>(Expansion.None);
			var boosters = GameCatalog.InPlay<RoundBoosterType>(Expansion.None);
			return new[]
			{
				new object[] { "five round tiles", new DictatedSetup { RoundScoringTiles = roundTiles.Take(5).ToArray() }, Options(), 2, "exactly 6 round scoring tiles" },
				new object[] { "three final tiles", new DictatedSetup { FinalScoringTiles = GameCatalog.InPlay<FinalScoringTileType>(Expansion.None).Take(3).ToArray() }, Options(), 2, "exactly 2" },
				new object[] { "four boosters for 2 players", new DictatedSetup { RoundBoosters = boosters.Take(4).ToArray() }, Options(), 2, "exactly 5 round boosters" },
				new object[] { "eight standard tiles", new DictatedSetup { StandardTiles = Enum.GetValues<StandardTechnologyTileType>().Take(8).ToArray() }, Options(), 2, "exactly 9" },
				new object[] { "seven advanced tiles", new DictatedSetup { AdvancedTiles = GameCatalog.InPlay<AdvancedTechnologyTileType>(Expansion.None).Take(7).ToArray() }, Options(), 2, "exactly 6" },
				new object[] { "a new advanced tile in a base game", new DictatedSetup { AdvancedTiles = GameCatalog.InPlay<AdvancedTechnologyTileType>(Expansion.None).Take(5).Append(AdvancedTechnologyTileType.Passive4PointsPerQicAction).ToArray() }, Options(), 2, "is not one of the game's advanced tech tiles" },
				new object[] { "an unknown round tile", new DictatedSetup { RoundScoringTiles = roundTiles.Take(5).Append((RoundScoringTileType)99).ToArray() }, Options(), 2, "is not one of the game's round scoring tiles" },
				new object[] { "a new booster in a base game", new DictatedSetup { RoundBoosters = boosters.Take(4).Append(RoundBoosterType.GaiaProjectActionGainPower).ToArray() }, Options(), 2, "is not one of the game's round boosters" },
				new object[] { "the same booster twice",new DictatedSetup { RoundBoosters = boosters.Take(4).Append(boosters[0]).ToArray() }, Options(), 2, "twice" },
				new object[] { "one faction for two seats", new DictatedSetup { Factions = new[] { Race.Terrans } }, Options(), 2, "one faction per seat: 2" },
				new object[] { "no faction", new DictatedSetup { Factions = new[] { Race.None, Race.Terrans } }, Options(), 2, "is not one of the game's factions" },
				new object[] { "two factions of a colour", new DictatedSetup { Factions = new[] { Race.Terrans, Race.Lantids } }, Options(), 2, "share a faction board" },
				new object[] { "a new faction in a base game", new DictatedSetup { Factions = new[] { Race.Darkanians, Race.Terrans } }, Options(), 2, "Darkanians is not one of the game's factions." },
				new object[] { "factions chosen in turn order", new DictatedSetup { Factions = new[] { Race.Terrans, Race.Xenos } }, turnOrder, 2, "dealt at random" },
				new object[] { "factions in an auction", new DictatedSetup { Factions = new[] { Race.Terrans, Race.Xenos } }, auction, 2, "in an auction" },
				new object[] { "an Automa ship in a 2-player game", new DictatedSetup { AutomaShip = Spaceship.Eclipse }, LostFleetOptions(), 2, "needs a solo Lost Fleet game" },
				new object[] { "an Automa ship in a base solo game", new DictatedSetup { AutomaShip = Spaceship.Eclipse }, baseSolo, 1, "needs a solo Lost Fleet game" },
				new object[] { "the Twilight for the Automa", new DictatedSetup { AutomaShip = Spaceship.Twilight }, SoloLostFleetOptions(), 1, "Twilight is not a spaceship of the solo game." },
				new object[] { "an undefined ship for the Automa", new DictatedSetup { AutomaShip = (Spaceship)99 }, SoloLostFleetOptions(), 1, "99 is not a spaceship of the solo game." },
				new object[] { "ship pieces in a base game", new DictatedSetup { Ships = Boards.LostFleetShips(2) }, Options(), 2, "Dictated ship pieces need a Lost Fleet game." },
				new object[] { "two of the three ships", new DictatedSetup { Ships = Boards.LostFleetShips(2).Take(2).ToArray() }, LostFleetOptions(), 2, "must name each spaceship of the game once: Eclipse, TFMars, Twilight." },
				new object[] { "a ship left out (null)", new DictatedSetup { Ships = ShipPieces(s => s[1] = null!) }, LostFleetOptions(), 2, "must name each spaceship of the game once" },
				new object[] { "the Eclipse twice", new DictatedSetup { Ships = ShipPieces(s => s[1].Ship = Spaceship.Eclipse) }, LostFleetOptions(), 2, "must name each spaceship of the game once" },
				new object[] { "a tile on the Twilight", new DictatedSetup { Ships = ShipPieces(s => s[0].TechTile = StandardTechnologyTileType.Immediate1Ore3Knowledge) }, LostFleetOptions(), 2, "The Twilight has no place for a standard tech tile." },
				new object[] { "no tile on the Eclipse", new DictatedSetup { Ships = ShipPieces(s => s[2].TechTile = null) }, LostFleetOptions(), 2, "The Eclipse needs one of the spaceships' standard tech tiles." },
				new object[] { "a base tile on the Eclipse", new DictatedSetup { Ships = ShipPieces(s => s[2].TechTile = StandardTechnologyTileType.Immediate7Points) }, LostFleetOptions(), 2, "The Eclipse needs one of the spaceships' standard tech tiles." },
				new object[] { "a tile on two ships", new DictatedSetup { Ships = ShipPieces(s => s[1].TechTile = StandardTechnologyTileType.PassiveRange1) }, LostFleetOptions(), 2, "The dictated ship pieces name PassiveRange1 twice." },
				new object[] { "a base token", new DictatedSetup { Ships = ShipPieces(s => s[0].FederationToken = FederationTokenType.Credits) }, LostFleetOptions(), 2, "Credits is not one of the spaceships' federation tokens." },
				new object[] { "a token on two ships", new DictatedSetup { Ships = ShipPieces(s => { s[0].FederationToken = FederationTokenType.ShipPoints; s[1].FederationToken = FederationTokenType.ShipPoints; }) }, LostFleetOptions(), 2, "The dictated ship pieces name ShipPoints twice." },
				new object[] { "an Economy tile in a base game", new DictatedSetup { EconomyTile = EconomyTileSide.Power }, Options(), 2, "A dictated Economy tile needs a Lost Fleet game." },
				new object[] { "an undefined side of the Economy tile", new DictatedSetup { EconomyTile = (EconomyTileSide)2 }, LostFleetOptions(), 2, "2 is not a side of the Economy tile." },
				new object[] { "an extension side in a base game", new DictatedSetup { ExtensionSide = ExtensionSide.VictoryPoints }, Options(), 2, "A dictated extension side needs a Lost Fleet game." },
				new object[] { "an undefined side of the extension", new DictatedSetup { ExtensionSide = (ExtensionSide)7 }, LostFleetOptions(), 3, "7 is not a side of the scoring board extension." },
				new object[] { "the Shuttles side with 2 players", new DictatedSetup { ExtensionSide = ExtensionSide.Shuttles }, LostFleetOptions(), 2, "The extension shows its 25 VP side with 2 players and in the solo game." },
				new object[] { "the Shuttles side in the solo game", new DictatedSetup { ExtensionSide = ExtensionSide.Shuttles }, SoloLostFleetOptions(), 1, "The extension shows its 25 VP side with 2 players and in the solo game." },
				new object[] { "an extension tile in a base game", new DictatedSetup { ExtraAdvancedTile = AdvancedTechnologyTileType.ActionGain3Ores }, Options(), 2, "A dictated extension tile needs a Lost Fleet game." },
				new object[] { "an undefined extension tile", new DictatedSetup { ExtraAdvancedTile = (AdvancedTechnologyTileType)99 }, LostFleetOptions(), 2, "99 is not one of the game's advanced tech tiles." },
				new object[] { "the extension tile above a research area too", new DictatedSetup { ExtraAdvancedTile = AdvancedTechnologyTileType.ActionGain1Qic5Credits, AdvancedTiles = GameCatalog.InPlay<AdvancedTechnologyTileType>(Expansion.None).Take(6).ToArray() }, LostFleetOptions(), 2, "The dictated advanced tech tiles name ActionGain1Qic5Credits twice." },
				new object[] { "artifacts in a base game", new DictatedSetup { Artifacts = new[] { ArtifactType.AsteroidMine, ArtifactType.ProtoplanetMine } }, Options(), 2, "Dictated artifacts need a Lost Fleet game." },
				new object[] { "artifacts in a solo Lost Fleet game", new DictatedSetup { Artifacts = new[] { ArtifactType.AsteroidMine } }, SoloLostFleetOptions(), 1, "This game has no Twilight: its artifacts cannot be dictated." },
				new object[] { "one artifact for 2 players", new DictatedSetup { Artifacts = new[] { ArtifactType.AsteroidMine } }, LostFleetOptions(), 2, "A dictated setup names exactly 2 artifacts." },
				new object[] { "an undefined artifact", new DictatedSetup { Artifacts = new[] { ArtifactType.AsteroidMine, (ArtifactType)99 } }, LostFleetOptions(), 2, "99 is not one of the artifacts." },
				new object[] { "the asteroid tile with a map of 5 asteroids", new DictatedSetup { Map = MapWithDeepSpace("11a", "12a", "13a", "14a", "15a", "16a"), FinalScoringTiles = new[] { FinalScoringTileType.Asteroids, FinalScoringTileType.GaiaPlanets } }, LostFleetOptions(), 2, "needs at least 6" },
				new object[] { "an artifact twice", new DictatedSetup { Artifacts = new[] { ArtifactType.AsteroidMine, ArtifactType.AsteroidMine } }, LostFleetOptions(), 2, "The dictated artifacts name AsteroidMine twice." },
				new object[] { "a terraforming row in a base game", new DictatedSetup { TerraformingRow = TerraformingBoard.StandardTypes.ToArray() }, Options(), 2, "A dictated terraforming row needs a Lost Fleet game." },
				new object[] { "a terraforming row of six", new DictatedSetup { TerraformingRow = TerraformingBoard.StandardTypes.Take(6).ToArray() }, LostFleetOptions(), 2, "names the seven standard planet types, each once" },
				new object[] { "Gaia in the terraforming row", new DictatedSetup { TerraformingRow = TerraformingBoard.StandardTypes.Take(6).Append(PlanetType.Gaia).ToArray() }, LostFleetOptions(), 2, "names the seven standard planet types, each once" },
				new object[] { "Terra twice in a terraforming row of seven", new DictatedSetup { TerraformingRow = TerraformingBoard.StandardTypes.Where(t => t != PlanetType.Ice).Append(PlanetType.Terra).ToArray() }, LostFleetOptions(), 2, "names the seven standard planet types, each once" },
			}.Concat(NewColourSetups());
		}

		/// <summary>The new factions of a colour share a faction board, as the base factions of a colour do.</summary>
		private static IEnumerable<object[]> NewColourSetups() => new[]
		{
			new object[] { "two pink factions", new DictatedSetup { Factions = new[] { Race.Darkanians, Race.Tinkeroids } }, LostFleetOptions(), 2, "share a faction board" },
			new object[] { "two turquoise factions", new DictatedSetup { Factions = new[] { Race.Moweyds, Race.SpaceGiants } }, LostFleetOptions(), 2, "share a faction board" },
		};

		/// <summary>The rule tests' 2-player board with these deep space faces, in its turns.</summary>
		private static DictatedMap MapWithDeepSpace(params string[] deepSpace)
		{
			var map = Boards.LostFleet(2);
			map.DeepSpace = deepSpace;
			return map;
		}

		/// <summary>The pieces of the rule tests' 2-player board (the Twilight, the T F Mars, the Eclipse), spoiled.</summary>
		private static DictatedShip[] ShipPieces(Action<DictatedShip[]> spoil)
		{
			var ships = Boards.LostFleetShips(2);
			spoil(ships);
			return ships;
		}

		[Theory]
		[Trait("Kind", "Other")]
		[MemberData(nameof(IllegalSetups))]
		public void AnIllegalSetupIsRefusedWithItsReason(string name, DictatedSetup setup, GameOptions options, int players, string reason)
		{
			Assert.False(string.IsNullOrEmpty(name));
			Assert.Contains(reason, Assert.ThrowsAny<Exception>(() => Create(setup, options, players)).Message);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-01")]
		public void TwoFactionsOfANewColourAreRefused()
		{
			// LF p.7, LF art Races/Boards_original: the Darkanians and the Tinkeroids share the pink board, the Moweyds and the Space Giants the turquoise one
			foreach (var row in NewColourSetups())
			{
				AnIllegalSetupIsRefusedWithItsReason((string)row[0], (DictatedSetup)row[1], (GameOptions)row[2], (int)row[3], (string)row[4]);
			}
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-01")]
		public void OneNewFactionOfEachColourIsAccepted()
		{
			// LF p.7: the colour rule refuses only two factions of a colour, so a pink one beside a turquoise one is legal
			var pairs = new[]
			{
				new[] { Race.Darkanians, Race.Moweyds },
				new[] { Race.Darkanians, Race.SpaceGiants },
				new[] { Race.Tinkeroids, Race.Moweyds },
				new[] { Race.Tinkeroids, Race.SpaceGiants },
			};
			foreach (var pair in pairs)
			{
				var setup = new DictatedSetup { Factions = pair };
				Assert.Null(DictatedSetupValidator.Validate(new CreateGameCommand { PlayerIds = new[] { RuleGame.SeatId(2) }, Options = LostFleetOptions(), Setup = setup }));

				var g = Create(setup, LostFleetOptions());
				g.Expect($"factions of the game dictated with {pair[0]} and {pair[1]}", string.Join(", ", pair.OrderBy(f => f)),
					string.Join(", ", g.Game.Players.Select(p => p.RaceId!.Value).OrderBy(f => f)));
			}
		}

		[Theory]
		[Trait("Kind", "Other")]
		[InlineData(Race.Darkanians)]
		[InlineData(Race.Tinkeroids)]
		[InlineData(Race.Moweyds)]
		[InlineData(Race.SpaceGiants)]
		public void ANewFactionCanBeDictatedIntoALostFleetGame(Race faction)
		{
			// The only way a new faction comes into a game until the part that finishes it makes it pickable
			var g = Create(new DictatedSetup { Factions = new[] { faction, Race.Terrans } }, LostFleetOptions());

			g.Expect($"seat of the {faction}", 1, g.Game.Players.Count(p => p.RaceId == faction));

			// Whatever the drawn turn order and board, the Terrans place both their mines first and the new faction its one
			// structure after them (LF p.8), on a planet of its starting type (LF p.13)
			foreach (var race in new[] { Race.Terrans, Race.Terrans, faction })
			{
				var type = FactionBoards.StartingPlanet(race);
				var free = g.Game.BoardState.Map.Hexes.First(h => h.PlanetType == type && !h.Buildings.Any());
				g.Play(race, new PlaceInitialStructureAction { TargetHexId = free.Id });
			}
			g.Expect("setup step after the last structure", SetupSubPhase.SelectRoundBoosters, g.Game.Setup.SubPhase);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ADictatedMapIsBuiltAsNamed()
		{
			var dictated = Boards.LostFleet(2);
			var map = Create(new DictatedSetup { Map = dictated }, LostFleetOptions()).Game.BoardState.Map;

			for (var k = 0; k < dictated.Sectors.Length; k++)
			{
				var sector = map.Hexes.Where(h => h.TileKind == TileKind.SpaceSector && h.SectorNumber == k).ToList();
				Assert.Equal(19, sector.Count);
				Assert.All(sector, h => Assert.Equal((dictated.Sectors[k], dictated.SectorRotations[k]), (h.SectorId, h.SectorRotation)));
			}
			// The tile in notch n is numbered 6 + n, the tile in hole h 12 + h
			for (var n = 0; n < dictated.DeepSpace.Length; n++)
			{
				var tile = map.Hexes.Where(h => h.TileKind == TileKind.DeepSpace && h.SectorNumber == 7 + n).ToList();
				Assert.Equal(3, tile.Count);
				Assert.All(tile, h => Assert.Equal((dictated.DeepSpace[n], dictated.DeepSpaceTurns[n]), (h.SectorId, h.SectorRotation)));
			}
			// 12b has asteroids on its tile hex 0 and lies in N2 in turn 1: they are on N2's hex 1, (14, 14)
			Assert.Equal(("12b", PlanetType.Asteroids), map.Hexes.Where(h => (h.Row, h.Column) == (14, 14)).Select(h => (h.SectorId, h.PlanetType!.Value)).Single());
			for (var h = 0; h < dictated.Interspace.Length; h++)
			{
				var hole = map.Hexes.Single(x => x.TileKind == TileKind.Interspace && x.SectorNumber == 13 + h);
				Assert.Equal(dictated.Interspace[h], hole.Spaceship?.ToString() ?? hole.PlanetType?.ToString() ?? "Empty");
			}

			var again = Create(new DictatedSetup { Map = Boards.LostFleet(2) }, LostFleetOptions()).Game.BoardState.Map;
			Assert.Equal(GameDocumentSerializer.ToJson(map), GameDocumentSerializer.ToJson(again));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ASoloDictatedMapIsBuiltAsNamed()
		{
			var dictated = Boards.LostFleet(1);
			var map = Create(new DictatedSetup { Map = dictated }, SoloLostFleetOptions(), players: 1).Game.BoardState.Map;

			Assert.Equal(MapShape.LostFleet1P, map.Shape);
			// The Rebellion lies on its hole, H1 at (9, 9), and the Twilight is not on the board
			var hole = Array.IndexOf(dictated.Interspace, nameof(Spaceship.Rebellion));
			var rebellion = map.Hexes.Single(h => h.Spaceship == Spaceship.Rebellion);
			Assert.Equal(($"I{hole + 1}", 9, 9), (rebellion.SectorId, rebellion.Row, rebellion.Column));
			Assert.DoesNotContain(map.Hexes, h => h.Spaceship == Spaceship.Twilight);
			// As on the 2-player board, the tile in notch n is numbered 6 + n, the tile in hole h 12 + h
			Assert.Equal(Enumerable.Range(7, 6), map.Hexes.Where(h => h.TileKind == TileKind.DeepSpace).Select(h => h.SectorNumber).Distinct().Order());
			Assert.Equal(Enumerable.Range(13, 6), map.Hexes.Where(h => h.TileKind == TileKind.Interspace).Select(h => h.SectorNumber).Order());
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ASoloDictatedMapWithTheTwilightIsRefused()
		{
			var map = Boards.LostFleet(1);
			map.Interspace[Array.IndexOf(map.Interspace, nameof(Spaceship.Rebellion))] = nameof(Spaceship.Twilight);

			var refusal = Assert.ThrowsAny<Exception>(() => Create(new DictatedSetup { Map = map }, SoloLostFleetOptions(), players: 1));

			Assert.Contains("The dictated interspace tiles must be", refusal.Message);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheTwoPlayerMapInASoloGameIsRefused()
		{
			// Its set holds the Twilight, which the solo game does not use
			var refusal = Assert.ThrowsAny<Exception>(() => Create(new DictatedSetup { Map = Boards.LostFleet(2) }, SoloLostFleetOptions(), players: 1));

			Assert.Contains("The dictated interspace tiles must be", refusal.Message);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheRobotsTwoPlayerSetupLaysTheBoardOfTheRuleTests()
		{
			// The browser robot creates its 2-player Lost Fleet games with this file: its map must stay Boards.LostFleet(2)
			var path = Path.Combine(CatalogGuardTests.RepositoryRoot(), "scripts", "fixtures", "setups", "lost-fleet-2p.json");
			var setup = JsonSerializer.Deserialize<DictatedSetup>(File.ReadAllText(path), new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
			var expected = Boards.LostFleet(2);

			Assert.Equal(expected.Sectors, setup.Map.Sectors);
			Assert.Equal(expected.SectorRotations, setup.Map.SectorRotations);
			Assert.Equal(expected.DeepSpace, setup.Map.DeepSpace);
			Assert.Equal(expected.DeepSpaceTurns, setup.Map.DeepSpaceTurns);
			Assert.Equal(expected.Interspace, setup.Map.Interspace);
			// ... and its artifacts those of the rule tests, so that the two stay one board
			Assert.Equal(Boards.LostFleetArtifacts, setup.Artifacts);
		}

		public static IEnumerable<object[]> IllegalMaps()
		{
			static void Swap<T>(T[] list, int i, int j) => (list[i], list[j]) = (list[j], list[i]);
			return new[]
			{
				new object[] { "six sectors", (Action<DictatedMap>)(m => m.Sectors = m.Sectors.Take(6).ToArray()), "exactly 7 sectors" },
				new object[] { "5outlined in the centre", (Action<DictatedMap>)(m => Swap(m.Sectors, 0, 4)), "with one of 1, 2, 3, 4 in the centre" },
				new object[] { "a sector twice", (Action<DictatedMap>)(m => m.Sectors[6] = m.Sectors[5]), "The dictated sectors must be 1, 2, 3, 4, 5outlined, 6outlined, 7outlined" },
				new object[] { "rotation 6", (Action<DictatedMap>)(m => m.SectorRotations[3] = 6), "6 is not a rotation of a sector (0 to 5)" },
				new object[] { "tile 17", (Action<DictatedMap>)(m => m.DeepSpace[2] = "17a"), "the tiles 11 to 16, each once, with side a or b" },
				new object[] { "both sides of tile 11", (Action<DictatedMap>)(m => m.DeepSpace[1] = m.DeepSpace[0][..^1] + "b"), "the tiles 11 to 16, each once" },
				new object[] { "turn 3", (Action<DictatedMap>)(m => m.DeepSpaceTurns[4] = 3), "3 is not a turn of a deep space tile (0 to 2)" },
				new object[] { "ships on neighbouring holes", (Action<DictatedMap>)(m => Swap(m.Interspace, 0, 1)), "with every two ships at least 5 spaces apart" },
				new object[] { "the Rebellion in a 2-player game", (Action<DictatedMap>)(m => m.Interspace[Array.IndexOf(m.Interspace, "Twilight")] = "Rebellion"), "The dictated interspace tiles must be" },
				new object[] { "five interspace tiles", (Action<DictatedMap>)(m => m.Interspace = m.Interspace.Take(5).ToArray()), "exactly 6 interspace tiles" },
				new object[] { "no turns", (Action<DictatedMap>)(m => m.DeepSpaceTurns = null!), "A dictated map names exactly 6" },
			};
		}

		[Theory]
		[Trait("Kind", "Other")]
		[MemberData(nameof(IllegalMaps))]
		public void AnIllegalDictatedMapIsRefusedWithItsReason(string name, Action<DictatedMap> spoil, string reason)
		{
			Assert.False(string.IsNullOrEmpty(name));
			var map = Boards.LostFleet(2);
			spoil(map);
			Assert.Contains(reason, Assert.ThrowsAny<Exception>(() => Create(new DictatedSetup { Map = map }, LostFleetOptions())).Message);
		}

		// Not a case of the theory above, whose games are all Lost Fleet games
		[Fact]
		[Trait("Kind", "Other")]
		public void ADictatedMapInABaseGameIsRefused()
		{
			Assert.Contains("A dictated map needs a Lost Fleet game.", Assert.ThrowsAny<Exception>(() => Create(new DictatedSetup { Map = Boards.LostFleet(2) })).Message);
		}

		/// <summary>
		/// The create command of a 3- or 4-player Lost Fleet game with the rule tests' pieces for that many players. Its setup is judged by
		/// the validator directly, as in the class's other cases of the validator.
		/// </summary>
		private static CreateGameCommand LargerLostFleetCommand(int players, DictatedMap map) => new()
		{
			PlayerIds = Enumerable.Range(2, players - 1).Select(RuleGame.SeatId).ToArray(),
			Options = LostFleetOptions(),
			Setup = new DictatedSetup
			{
				Map = map,
				Ships = Boards.LostFleetShips(players),
				Artifacts = Boards.LostFleetArtifactsFor(players),
				RoundBoosters = Boards.LostFleetBoostersFor(players),
			},
		};

		public static IEnumerable<object[]> IllegalLargerMaps()
		{
			static void Swap<T>(T[] list, int i, int j) => (list[i], list[j]) = (list[j], list[i]);
			return new[]
			{
				new object[] { "sector 8 at 3 players", 3, (Action<DictatedMap>)(m => m.Sectors[Array.IndexOf(m.Sectors, "10")] = "8"), "The dictated sectors must be" },
				new object[] { "sector 5outlined in the centre at 3 players", 3, (Action<DictatedMap>)(m => Swap(m.Sectors, 0, Array.IndexOf(m.Sectors, "5outlined"))), "with one of 1, 2, 3, 4 in the centre" },
				new object[] { "sector 5 on its solid side at 3 players", 3, (Action<DictatedMap>)(m => m.Sectors[Array.IndexOf(m.Sectors, "5outlined")] = "5"), "The dictated sectors must be" },
				new object[] { "six deep space tiles at 3 players", 3, (Action<DictatedMap>)(m => m.DeepSpace = m.DeepSpace.Take(6).ToArray()), "names exactly 8 deep space tiles" },
				// The ships on H1 and H2, 3 spaces apart
				new object[] { "ships on neighbouring holes at 3 players", 3, (Action<DictatedMap>)(m => Swap(m.Interspace, 1, 2)), "with every two ships at least 4 spaces apart" },
				new object[] { "a second blank tile for the protoplanet at 3 players", 3, (Action<DictatedMap>)(m => m.Interspace[Array.IndexOf(m.Interspace, "Protoplanet")] = "Empty"), "The dictated interspace tiles must be" },
				new object[] { "centres 1 and 5 at 4 players", 4, (Action<DictatedMap>)(m => Swap(m.Sectors, 1, Array.IndexOf(m.Sectors, "5"))), "with two of 1, 2, 3, 4 in the centre" },
				new object[] { "sector 5 on its outlined side at 4 players", 4, (Action<DictatedMap>)(m => m.Sectors[Array.IndexOf(m.Sectors, "5")] = "5outlined"), "The dictated sectors must be" },
				// The Eclipse moved from H7 to H10, 3 spaces from the Twilight on H1 and 3 from the TFMars on H5
				new object[] { "ships on H1 and H10 at 4 players", 4, (Action<DictatedMap>)(m => Swap(m.Interspace, Array.IndexOf(m.Interspace, "Eclipse"), 9)), "with every two ships at least 4 spaces apart" },
			};
		}

		[Theory]
		[Trait("Kind", "Other")]
		[MemberData(nameof(IllegalLargerMaps))]
		public void AThreeOrFourPlayerDictatedMapIsRefusedWhenItBreaksTheLayout(string name, int players, Action<DictatedMap> spoil, string reason)
		{
			Assert.False(string.IsNullOrEmpty(name));
			Assert.Null(DictatedSetupValidator.Validate(LargerLostFleetCommand(players, Boards.LostFleet(players))));
			var map = Boards.LostFleet(players);
			spoil(map);
			Assert.Contains(reason, DictatedSetupValidator.Validate(LargerLostFleetCommand(players, map)));
		}

		// Not a row of the theory above, whose setups name no final scoring tile. A 4-player board cannot fall short: its
		// eight tiles hold at least 3 asteroids and its interspace set 4 (LF p.5), so no such case exists at 4 players.
		[Fact]
		[Trait("Kind", "Other")]
		public void AThreePlayerDictatedMapShortOfAsteroidsIsRefusedWithTheAsteroidTile()
		{
			// Every tile on its "a" side: 11a, 13a and 14a hold one asteroid each, the others none, and the interspace set 2
			var map = Boards.LostFleet(3);
			map.DeepSpace = new[] { "11a", "12a", "13a", "14a", "15a", "16a", "17a", "18a" };
			var command = LargerLostFleetCommand(3, map);
			Assert.Null(DictatedSetupValidator.Validate(command));

			command.Setup.FinalScoringTiles = new[] { FinalScoringTileType.Asteroids, FinalScoringTileType.Satellites };
			Assert.Equal("The dictated map holds 5 asteroids: the final scoring tile for the most asteroids needs at least 6.", DictatedSetupValidator.Validate(command));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ADictatedLostFleetSetupWithFiveSeatsIsRefusedWithAReason()
		{
			// The server judges the setup before the engine refuses the seats: the validator answers on the 4-player board
			var command = new CreateGameCommand
			{
				PlayerIds = Enumerable.Range(2, 4).Select(RuleGame.SeatId).ToArray(),
				Options = LostFleetOptions(),
				Setup = new DictatedSetup { Map = Boards.LostFleet(4), Ships = Boards.LostFleetShips(4), Artifacts = Boards.LostFleetArtifactsFor(4) },
			};
			Assert.Equal("A dictated setup names exactly 5 artifacts.", DictatedSetupValidator.Validate(command));

			// The engine gives its own reason first
			Assert.Contains("at most 3 other players", Assert.ThrowsAny<Exception>(() => RuleGame.Create(command, RuleGame.SeatId(1))).Message);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ADictatedMapWithEqualNeighbouringPlanetsIsRefused()
		{
			var dictated = Boards.LostFleet(2);
			var map = Create(new DictatedSetup { Map = dictated }, LostFleetOptions()).Game.BoardState.Map;

			// The first turn of an outer sector that the engine's own check finds faulty
			for (var k = 1; k < dictated.Sectors.Length; k++)
			{
				for (var steps = 1; steps < MapService.MaxRotationSteps; steps++)
				{
					var service = new MapService(map, clone: true);
					service.RotateSector(dictated.Sectors[k], steps, clockwise: false);
					if (service.FindInvalidHexes().isValid)
					{
						continue;
					}
					dictated.SectorRotations[k] = service.GetHex($"{dictated.Sectors[k]}-0").SectorRotation;
					var refusal = Assert.ThrowsAny<Exception>(() => Create(new DictatedSetup { Map = dictated }, LostFleetOptions()));
					Assert.Contains("planets side by side", refusal.Message);
					return;
				}
			}
			Assert.Fail("No turn of an outer sector puts two equal planets side by side: the test proves nothing");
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
