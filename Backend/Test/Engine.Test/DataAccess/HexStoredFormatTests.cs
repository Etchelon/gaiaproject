using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Board;
using Xunit;

namespace Engine.Test.DataAccess
{
	/// <summary>How a hex's tile kind and ship are stored: a space sector's hex is written as before the Lost Fleet.</summary>
	public class HexStoredFormatTests
	{
		[Fact]
		public void ASpaceSectorHexIsWrittenAsBefore()
		{
			var json = GameDocumentSerializer.ToJson(Hex.Create("1", 0, 0, 3, 2, 0, PlanetType.Terra));

			Assert.DoesNotContain("TileKind", json);
			Assert.DoesNotContain("Spaceship", json);
		}

		[Fact]
		public void AnInterspaceHexWithAShipKeepsBoth()
		{
			var hex = Hex.Create("I1", 0, 0, 0, 9, 9, null, TileKind.Interspace, Spaceship.Twilight);

			var json = GameDocumentSerializer.ToJson(hex);
			var read = GameDocumentSerializer.FromJson<Hex>(json);

			Assert.Contains("\"TileKind\":2", json);
			Assert.Contains("\"Spaceship\":0", json);
			Assert.Equal(TileKind.Interspace, read.TileKind);
			Assert.Equal(Spaceship.Twilight, read.Spaceship);
			Assert.Equal(TileKind.Interspace, hex.Clone().TileKind);
			Assert.Equal(Spaceship.Twilight, hex.Clone().Spaceship);
			Assert.False(hex.IsSpace);
		}

		[Fact]
		public void AHexStoredBeforeTheExpansionReadsAsASpaceSectorHex()
		{
			var read = GameDocumentSerializer.FromJson<Hex>("{\"SectorId\":\"1\",\"Index\":3,\"Row\":2,\"Column\":0,\"Buildings\":[]}");

			Assert.Equal(TileKind.SpaceSector, read.TileKind);
			Assert.Null(read.Spaceship);
			Assert.True(read.IsSpace);
		}
	}
}
