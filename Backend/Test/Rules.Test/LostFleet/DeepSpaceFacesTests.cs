using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.LostFleet
{
	/// <summary>The planets on each side of the deep space sector tiles (LF art Sectors/DeepSpace).</summary>
	public class DeepSpaceFacesTests
	{
		private const int MaxGames = 400;

		private static PlanetType? Planet(string printed) => printed switch
		{
			"P" => PlanetType.Protoplanet,
			"X" => PlanetType.Transdim,
			"A" => PlanetType.Asteroids,
			_ => null,
		};

		// Hex 0 of a tile is the one on the left of its picture, 1 the top right, 2 the bottom right
		[Theory]
		[Trait("Rule", "LF-MAP-06")]
		[InlineData("11a", "P", "A", "-")]
		[InlineData("11b", "-", "A", "-")]
		[InlineData("12a", "X", "P", "-")]
		[InlineData("12b", "A", "-", "-")]
		[InlineData("13a", "X", "-", "A")]
		[InlineData("13b", "-", "-", "A")]
		[InlineData("14a", "P", "-", "A")]
		[InlineData("14b", "-", "-", "A")]
		[InlineData("15a", "P", "-", "-")]
		[InlineData("15b", "P", "-", "A")]
		[InlineData("16a", "-", "-", "P")]
		[InlineData("16b", "A", "-", "A")]
		public void ADeepSpaceFaceShowsItsPlanets(string face, string hex0, string hex1, string hex2)
		{
			Hex[]? tile = null;
			for (var i = 0; i < MaxGames && tile == null; i++)
			{
				var map = RuleGame.Create(2, new GameOptions { GameName = "Lost Fleet", Expansion = Expansion.LostFleet }).Game.BoardState.Map;
				var hexes = map.Hexes.Where(h => h.TileKind == TileKind.DeepSpace && h.SectorId == face).ToArray();
				tile = hexes.Length > 0 ? hexes : null;
			}
			Assert.True(tile != null, $"face {face} never came up in {MaxGames} games");

			Assert.Equal(3, tile!.Length);
			var turn = tile[0].SectorRotation;
			var printed = new[] { hex0, hex1, hex2 };
			for (var i = 0; i < 3; i++)
			{
				var hex = tile.Single(h => h.Index == (i + turn) % 3);
				Assert.True(Planet(printed[i]) == hex.PlanetType, $"tile hex {i} of {face} (turn {turn}) holds {hex.PlanetType?.ToString() ?? "nothing"}, printed {printed[i]}");
			}
		}
	}
}
