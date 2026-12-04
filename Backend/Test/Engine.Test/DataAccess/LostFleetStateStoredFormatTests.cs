using System.Collections.Generic;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Players;
using Xunit;

namespace Engine.Test.DataAccess
{
	/// <summary>
	/// How the Lost Fleet's ships and shuttles, the new factions' three-step types and the Moweyds' power rings are stored: a
	/// base board, and a player without those types or rings, are written as before.
	/// </summary>
	public class LostFleetStateStoredFormatTests
	{
		[Fact]
		public void ABaseBoardIsWrittenWithoutTheLostFleet()
		{
			var json = GameDocumentSerializer.ToJson(new BoardState());

			Assert.DoesNotContain("LostFleet", json);
		}

		[Fact]
		public void ShipsAndShuttlesRoundTripAndCloneDeeply()
		{
			var board = new BoardState
			{
				LostFleet = new LostFleetState
				{
					Ships =
					{
						new ShipState
						{
							Id = Spaceship.Eclipse,
							Shuttles = { new ShuttleOnShip { PlayerId = "P1", Space = 2 } },
							TechTiles = new TechnologyTilePile { Type = StandardTechnologyTileType.PassiveRange1, Total = 4, Remaining = 3 },
							FederationToken = FederationTokenType.ShipPoints,
							Artifacts = new List<ArtifactType?> { ArtifactType.AsteroidMine, null },
						}
					},
					Extension = new ScoringBoardExtension { Side = ExtensionSide.Shuttles, AdvancedTile = AdvancedTechnologyTileType.ActionGain3Ores, IsAdvancedTileAvailable = true },
					EconomyTile = EconomyTileSide.VictoryPoints,
					TerraformingRow = new List<PlanetType> { PlanetType.Ice, PlanetType.Terra, PlanetType.Swamp, PlanetType.Desert, PlanetType.Oxide, PlanetType.Titanium, PlanetType.Volcanic },
				}
			};

			var read = GameDocumentSerializer.FromJson<BoardState>(GameDocumentSerializer.ToJson(board));
			var clone = board.Clone();
			clone.LostFleet.Ships[0].Shuttles[0].Space = 4;
			clone.LostFleet.Extension.IsAdvancedTileAvailable = false;

			Assert.Equal(Spaceship.Eclipse, read.LostFleet.Ships[0].Id);
			Assert.Equal("P1", read.LostFleet.Ships[0].Shuttles[0].PlayerId);
			Assert.Equal(2, read.LostFleet.Ships[0].Shuttles[0].Space);
			Assert.Equal((StandardTechnologyTileType.PassiveRange1, 4, 3), (read.LostFleet.Ships[0].TechTiles.Type, read.LostFleet.Ships[0].TechTiles.Total, read.LostFleet.Ships[0].TechTiles.Remaining));
			Assert.Equal(FederationTokenType.ShipPoints, read.LostFleet.Ships[0].FederationToken);
			Assert.NotSame(board.LostFleet, clone.LostFleet);
			Assert.NotSame(board.LostFleet.Ships[0], clone.LostFleet.Ships[0]);
			Assert.NotSame(board.LostFleet.Ships[0].Shuttles[0], clone.LostFleet.Ships[0].Shuttles[0]);
			Assert.Equal("P1", clone.LostFleet.Ships[0].Shuttles[0].PlayerId);
			Assert.Equal(2, board.LostFleet.Ships[0].Shuttles[0].Space);
			Assert.NotSame(board.LostFleet.Ships[0].TechTiles, clone.LostFleet.Ships[0].TechTiles);
			Assert.Equal((StandardTechnologyTileType.PassiveRange1, 4, 3), (clone.LostFleet.Ships[0].TechTiles.Type, clone.LostFleet.Ships[0].TechTiles.Total, clone.LostFleet.Ships[0].TechTiles.Remaining));
			Assert.Equal(FederationTokenType.ShipPoints, clone.LostFleet.Ships[0].FederationToken);
			Assert.Equal(new ArtifactType?[] { ArtifactType.AsteroidMine, null }, read.LostFleet.Ships[0].Artifacts);
			Assert.NotSame(board.LostFleet.Ships[0].Artifacts, clone.LostFleet.Ships[0].Artifacts);
			Assert.Equal(new ArtifactType?[] { ArtifactType.AsteroidMine, null }, clone.LostFleet.Ships[0].Artifacts);
			Assert.Equal((ExtensionSide.Shuttles, AdvancedTechnologyTileType.ActionGain3Ores, true), (read.LostFleet.Extension.Side, read.LostFleet.Extension.AdvancedTile, read.LostFleet.Extension.IsAdvancedTileAvailable));
			Assert.Equal(EconomyTileSide.VictoryPoints, read.LostFleet.EconomyTile);
			Assert.NotSame(board.LostFleet.Extension, clone.LostFleet.Extension);
			Assert.Equal((ExtensionSide.Shuttles, AdvancedTechnologyTileType.ActionGain3Ores), (clone.LostFleet.Extension.Side, clone.LostFleet.Extension.AdvancedTile));
			Assert.True(board.LostFleet.Extension.IsAdvancedTileAvailable);
			Assert.Equal(EconomyTileSide.VictoryPoints, clone.LostFleet.EconomyTile);
			var row = new[] { PlanetType.Ice, PlanetType.Terra, PlanetType.Swamp, PlanetType.Desert, PlanetType.Oxide, PlanetType.Titanium, PlanetType.Volcanic };
			Assert.Equal(row, read.LostFleet.TerraformingRow);
			Assert.Equal(row, clone.LostFleet.TerraformingRow);
			Assert.NotSame(board.LostFleet.TerraformingRow, clone.LostFleet.TerraformingRow);
		}

		[Fact]
		public void AStateStoredBeforeTheBoardsReadsWithoutThem()
		{
			var read = GameDocumentSerializer.FromJson<BoardState>("{\"LostFleet\":{\"Ships\":[]}}");

			Assert.Null(read.LostFleet.Extension);
			Assert.Null(read.LostFleet.EconomyTile);
			Assert.Null(read.LostFleet.TerraformingRow);
		}

		[Fact]
		public void APlayerWithoutThreeStepTypesIsWrittenWithoutThem()
		{
			var json = GameDocumentSerializer.ToJson(new PlayerState());

			Assert.DoesNotContain("ThreeStepPlanetTypes", json);
		}

		[Fact]
		public void TheThreeStepTypesRoundTripAndCloneDeeply()
		{
			var types = new[] { PlanetType.Terra, PlanetType.Swamp, PlanetType.Titanium };
			var state = new PlayerState { ThreeStepPlanetTypes = new List<PlanetType>(types) };

			var read = GameDocumentSerializer.FromJson<PlayerState>(GameDocumentSerializer.ToJson(state));
			var clone = state.Clone();

			Assert.Equal(types, read.ThreeStepPlanetTypes);
			Assert.Equal(types, clone.ThreeStepPlanetTypes);
			Assert.NotSame(state.ThreeStepPlanetTypes, clone.ThreeStepPlanetTypes);
		}

		[Fact]
		public void APlayerWithoutRingsIsWrittenWithoutThem()
		{
			var json = GameDocumentSerializer.ToJson(new PlayerState());

			Assert.DoesNotContain("PowerRingHexIds", json);
		}

		[Fact]
		public void TheRingsRoundTripAndCloneDeeply()
		{
			var hexIds = new[] { "I4-0", "5outlined-0" };
			var state = new PlayerState { PowerRingHexIds = new List<string>(hexIds) };

			var read = GameDocumentSerializer.FromJson<PlayerState>(GameDocumentSerializer.ToJson(state));
			var clone = state.Clone();

			Assert.Equal(hexIds, read.PowerRingHexIds);
			Assert.Equal(hexIds, clone.PowerRingHexIds);
			Assert.NotSame(state.PowerRingHexIds, clone.PowerRingHexIds);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void APlayerWithoutTinkeringTilesIsWrittenWithoutThem()
		{
			var json = GameDocumentSerializer.ToJson(new PlayerState());

			Assert.DoesNotContain("TinkeringTiles", json);
			Assert.DoesNotContain("CurrentTinkeringTile", json);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheTinkeringTilesRoundTripAndCloneDeeply()
		{
			var tiles = new[] { TinkeringTileType.MineWithOneFreeStep, TinkeringTileType.OneQic, TinkeringTileType.TwoQic };
			var state = new PlayerState
			{
				TinkeringTiles = new List<TinkeringTileType>(tiles),
				CurrentTinkeringTile = TinkeringTileType.ChargeFourPower,
			};

			var read = GameDocumentSerializer.FromJson<PlayerState>(GameDocumentSerializer.ToJson(state));
			var clone = state.Clone();

			Assert.Equal(tiles, read.TinkeringTiles);
			Assert.Equal(TinkeringTileType.ChargeFourPower, read.CurrentTinkeringTile);
			Assert.Equal(tiles, clone.TinkeringTiles);
			Assert.Equal(TinkeringTileType.ChargeFourPower, clone.CurrentTinkeringTile);
			Assert.NotSame(state.TinkeringTiles, clone.TinkeringTiles);
		}

		[Fact]
		public void AShipStoredBeforeTheArtifactsReadsWithoutThem()
		{
			var read = GameDocumentSerializer.FromJson<BoardState>("{\"LostFleet\":{\"Ships\":[{\"Id\":0}]}}");

			Assert.Equal(Spaceship.Twilight, read.LostFleet.Ships[0].Id);
			Assert.Null(read.LostFleet.Ships[0].Artifacts);
		}
	}
}
