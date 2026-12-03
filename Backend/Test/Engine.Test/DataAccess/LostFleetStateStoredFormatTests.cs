using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Board;
using Xunit;

namespace Engine.Test.DataAccess
{
	/// <summary>How the Lost Fleet's ships and shuttles are stored: a base board is written as before.</summary>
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
						}
					}
				}
			};

			var read = GameDocumentSerializer.FromJson<BoardState>(GameDocumentSerializer.ToJson(board));
			var clone = board.Clone();
			clone.LostFleet.Ships[0].Shuttles[0].Space = 4;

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
		}
	}
}
