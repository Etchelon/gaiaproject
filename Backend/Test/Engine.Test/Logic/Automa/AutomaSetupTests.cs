using System;
using System.Collections.Generic;
using System.IO;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Model;
using Xunit;

namespace Engine.Test.Logic.Automa
{
	[Collection(SoloCreationCollection.Name)]
	public class AutomaSetupTests : IDisposable
	{
		private readonly TextWriter _console = Console.Out;

		public AutomaSetupTests()
		{
			Console.SetOut(TextWriter.Null);
		}

		public void Dispose()
		{
			Console.SetOut(_console);
		}

		private static GaiaProjectGame Geodens(params int[] setupCards)
		{
			var game = SoloGames.Rounds(Race.Geodens, Race.Terrans);
			game.GetPlayer(PlayerInGame.AutomaId).Automa.SetupCards = new List<int>(setupCards);
			return game;
		}

		private static (int, int) Position(GaiaProjectGame game)
		{
			var hex = AutomaSetup.ChooseStartingMine(game);
			return (hex.Row, hex.Column);
		}

		[Fact]
		public void TheCentreHexIsIndexNineOfTheCentreSector()
		{
			var centre = AutomaSetup.CentreHex(new MapService(2, MapShape.Standard2P).Map);
			Assert.Equal((9, 3), (centre.Index, centre.SectorNumber));
		}

		[Fact]
		public void StartingMineNearestTheCentre()
		{
			var game = Geodens(1, 1, 1, 1);
			SoloGames.Planet(game, 10, 7, PlanetType.Volcanic);
			SoloGames.Planet(game, 16, 7, PlanetType.Volcanic);

			Assert.Equal((10, 7), Position(game));
		}

		[Fact]
		public void StartingMineTieUsesItsSetupCard()
		{
			// Card 4 points left, card 1 right; (14,7) comes first in board order (same column, lower on the screen)
			var left = Geodens(4, 1, 1, 1);
			SoloGames.Planet(left, 10, 7, PlanetType.Volcanic);
			SoloGames.Planet(left, 14, 7, PlanetType.Volcanic);
			Assert.Equal((10, 7), Position(left));

			var right = Geodens(1, 4, 4, 4);
			SoloGames.Planet(right, 10, 7, PlanetType.Volcanic);
			SoloGames.Planet(right, 14, 7, PlanetType.Volcanic);
			Assert.Equal((14, 7), Position(right));

			// With one Automa mine on the map, the second setup card decides
			var second = Geodens(1, 4, 1, 1);
			SoloGames.Build(second, PlayerInGame.AutomaId, 16, 7, BuildingType.Mine);
			SoloGames.Planet(second, 10, 7, PlanetType.Volcanic);
			SoloGames.Planet(second, 14, 7, PlanetType.Volcanic);
			Assert.Equal((10, 7), Position(second));

			var secondRight = Geodens(4, 1, 4, 4);
			SoloGames.Build(secondRight, PlayerInGame.AutomaId, 16, 7, BuildingType.Mine);
			SoloGames.Planet(secondRight, 10, 7, PlanetType.Volcanic);
			SoloGames.Planet(secondRight, 14, 7, PlanetType.Volcanic);
			Assert.Equal((14, 7), Position(secondRight));
		}

		[Fact]
		public void NoNativePlanetThrows()
		{
			var game = Geodens(1, 1, 1, 1);
			SoloGames.Planet(game, 10, 7, PlanetType.Terra);

			Assert.Throws<InvalidOperationException>(() => AutomaSetup.ChooseStartingMine(game));
		}

		[Fact]
		public void StartingBoosterAtTheSetupPosition()
		{
			var game = Geodens(1, 1, 1, 5);
			var boosters = game.BoardState.RoundBoosters.AvailableRoundBooster;
			foreach (var booster in boosters)
			{
				booster.PlayerId = null;
			}
			Assert.Equal(boosters[4].Id, AutomaSetup.ChooseStartingBooster(game));

			game.GetPlayer(PlayerInGame.AutomaId).Automa.SetupCards[3] = 3;
			Assert.Equal(boosters[2].Id, AutomaSetup.ChooseStartingBooster(game));

			// Only the untaken boosters count
			boosters[0].PlayerId = SoloGames.PersonId;
			Assert.Equal(boosters[3].Id, AutomaSetup.ChooseStartingBooster(game));
		}
	}
}
