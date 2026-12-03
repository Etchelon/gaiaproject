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
					Ships = { new ShipState { Id = Spaceship.Eclipse, Shuttles = { new ShuttleOnShip { PlayerId = "P1", Space = 2 } } } }
				}
			};

			var read = GameDocumentSerializer.FromJson<BoardState>(GameDocumentSerializer.ToJson(board));
			var clone = board.Clone();
			clone.LostFleet.Ships[0].Shuttles[0].Space = 4;

			Assert.Equal(Spaceship.Eclipse, read.LostFleet.Ships[0].Id);
			Assert.Equal("P1", read.LostFleet.Ships[0].Shuttles[0].PlayerId);
			Assert.Equal(2, read.LostFleet.Ships[0].Shuttles[0].Space);
			Assert.NotSame(board.LostFleet, clone.LostFleet);
			Assert.NotSame(board.LostFleet.Ships[0], clone.LostFleet.Ships[0]);
			Assert.NotSame(board.LostFleet.Ships[0].Shuttles[0], clone.LostFleet.Ships[0].Shuttles[0]);
			Assert.Equal("P1", clone.LostFleet.Ships[0].Shuttles[0].PlayerId);
			Assert.Equal(2, board.LostFleet.Ships[0].Shuttles[0].Space);
		}
	}
}
