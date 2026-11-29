using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;
using Xunit;

namespace Engine.Test.Logic.Automa
{
	public class AutomaChoicesTests
	{
		private GaiaProjectGame _game;

		private PlayerInGame Automa => _game.GetPlayer(PlayerInGame.AutomaId);

		private string Hex(int row, int column) => SoloGames.At(_game, row, column).Id;

		// A Geodens Automa (home Volcanic) with a mine at (12, 7), against Terrans.
		private GaiaProjectGame Board(Race faction = Race.Geodens, PlanetType home = PlanetType.Volcanic)
		{
			_game = SoloGames.Rounds(faction, Race.Terrans);
			SoloGames.Planet(_game, 12, 7, home);
			SoloGames.Build(_game, PlayerInGame.AutomaId, 12, 7, BuildingType.Mine);
			return _game;
		}

		private GaiaProjectGame EmptyBoard(Race faction = Race.Geodens)
		{
			_game = SoloGames.Rounds(faction, Race.Terrans);
			return _game;
		}

		private void Planets(PlanetType type, params (int Row, int Column)[] at)
		{
			foreach (var (row, column) in at)
			{
				SoloGames.Planet(_game, row, column, type);
			}
		}

		private void SetResearch(PlayerInGame player, int steps, params (ResearchTrackType Track, int Steps)[] exceptions)
		{
			foreach (var advancement in player.State.ResearchAdvancements)
			{
				var exception = exceptions.Where(e => e.Track == advancement.Track).ToList();
				advancement.Steps = exception.Count > 0 ? exception[0].Steps : steps;
			}
		}

		private static DecisionCard Card(int number) => AutomaCards.Get(number);

		[Fact]
		public void MineGoesWithinRange()
		{
			var game = Board();
			Planets(PlanetType.Terra, (10, 9), (16, 9));

			Assert.Equal(new BuildMineStep(Hex(10, 9)), AutomaChoices.ChooseMine(game, Card(4)));
		}

		[Fact]
		public void NothingInRangeGivesNull()
		{
			var game = Board();
			Planets(PlanetType.Terra, (16, 9));

			Assert.Null(AutomaChoices.ChooseMine(game, Card(4)));
		}

		[Fact]
		public void EightMinesGiveNull()
		{
			var game = Board();
			Automa.State.Buildings.Mines = 8;
			Planets(PlanetType.Terra, (10, 9));

			Assert.Null(AutomaChoices.ChooseMine(game, Card(4)));
		}

		[Fact]
		public void GaiaformerIsNotEmpty()
		{
			var game = Board();
			var hex = SoloGames.Planet(game, 10, 9, PlanetType.Transdim);
			hex.Buildings.Add(Building.Factory.Create(BuildingType.Gaiaformer, game.GetPlayer(SoloGames.PersonId), hex.Id, hex.PlanetType));

			Assert.Null(AutomaChoices.ChooseMine(game, Card(4)));
		}

		[Fact]
		public void FewestTerraformingSteps()
		{
			var game = Board();
			Planets(PlanetType.Desert, (10, 7));
			Planets(PlanetType.Ice, (10, 9));

			Assert.Equal(new BuildMineStep(Hex(10, 7)), AutomaChoices.ChooseMine(game, Card(4)));
		}

		[Fact]
		public void GaiaCountsOneTransdimTwo()
		{
			var game = Board();
			Planets(PlanetType.Transdim, (10, 7));
			Planets(PlanetType.Gaia, (10, 9));
			Planets(PlanetType.Swamp, (14, 9));

			Assert.Equal(new BuildMineStep(Hex(10, 9)), AutomaChoices.ChooseMine(game, Card(4)));
		}

		[Fact]
		public void SectorsTilePrefersAnotherSector()
		{
			var game = Board();
			game.BoardState.ScoringBoard.FinalScoring1.Id = FinalScoringTileType.Sectors;
			Planets(PlanetType.Oxide, (10, 9), (13, 10));

			Assert.Equal(new BuildMineStep(Hex(13, 10)), AutomaChoices.ChooseMine(game, Card(1)));
		}

		[Fact]
		public void KnownTypesTilePrefersANewType()
		{
			var game = Board();
			game.BoardState.ScoringBoard.FinalScoring2.Id = FinalScoringTileType.KnownPlanetTypes;
			Automa.State.KnownPlanetTypes.Add(PlanetType.Desert);
			Planets(PlanetType.Desert, (10, 7));
			Planets(PlanetType.Oxide, (10, 9));

			Assert.Equal(new BuildMineStep(Hex(10, 9)), AutomaChoices.ChooseMine(game, Card(2)));
		}

		[Fact]
		public void GaiaTileComesBeforeTerraforming()
		{
			var game = Board();
			game.BoardState.ScoringBoard.FinalScoring1.Id = FinalScoringTileType.GaiaPlanets;
			Planets(PlanetType.Desert, (10, 7));
			Planets(PlanetType.Transdim, (10, 9));

			Assert.Equal(new BuildMineStep(Hex(10, 9)), AutomaChoices.ChooseMine(game, Card(1)));
		}

		[Fact]
		public void NearestToThePersonBreaksTies()
		{
			var game = Board();
			Planets(PlanetType.Desert, (10, 7), (14, 7));
			SoloGames.Build(game, SoloGames.PersonId, 16, 7, BuildingType.Mine);

			Assert.Equal(new BuildMineStep(Hex(14, 7)), AutomaChoices.ChooseMine(game, Card(4)));
		}

		[Fact]
		public void DirectionDecidesTheRest()
		{
			var game = Board();
			Planets(PlanetType.Desert, (10, 7), (14, 7));

			Assert.Equal(new BuildMineStep(Hex(10, 7)), AutomaChoices.ChooseMine(game, Card(4)));
			Assert.Equal(FinalScoringTileType.BuildingsInAFederation, game.BoardState.ScoringBoard.FinalScoring1.Id);
			Assert.Equal(new BuildMineStep(Hex(14, 7)), AutomaChoices.ChooseMine(game, Card(6)));
		}

		[Fact]
		public void FactionTieBreakTransdimFirst()
		{
			var game = Board(Race.Terrans, PlanetType.Terra);
			Planets(PlanetType.Ice, (10, 7));
			Planets(PlanetType.Transdim, (10, 9));

			Assert.Equal(new BuildMineStep(Hex(10, 9)), AutomaChoices.ChooseMine(game, Card(4), 4, MineTieBreak.TransdimPlanet));
		}

		[Fact]
		public void UpgradeFollowsThePriorityList()
		{
			var game = Board();
			SoloGames.Build(game, PlayerInGame.AutomaId, 10, 7, BuildingType.TradingStation);

			Assert.Equal(new UpgradeStep(Hex(10, 7), BuildingType.TradingStation, BuildingType.PlanetaryInstitute), AutomaChoices.ChooseUpgrade(game, Card(4)));

			Automa.State.Buildings.PlanetaryInstitute = true;
			Assert.Equal(new UpgradeStep(Hex(12, 7), BuildingType.Mine, BuildingType.TradingStation), AutomaChoices.ChooseUpgrade(game, Card(4)));
		}

		[Fact]
		public void AcademyLeftThenRight()
		{
			var game = EmptyBoard();
			SoloGames.Build(game, PlayerInGame.AutomaId, 12, 7, BuildingType.ResearchLab);
			Automa.State.Buildings.PlanetaryInstitute = true;

			Assert.Equal(new UpgradeStep(Hex(12, 7), BuildingType.ResearchLab, BuildingType.AcademyLeft), AutomaChoices.ChooseUpgrade(game, Card(4)));

			Automa.State.Buildings.AcademyLeft = true;
			Assert.Equal(new UpgradeStep(Hex(12, 7), BuildingType.ResearchLab, BuildingType.AcademyRight), AutomaChoices.ChooseUpgrade(game, Card(4)));
		}

		[Fact]
		public void NoSupplySkipsAnEntry()
		{
			var game = Board();
			Automa.State.Buildings.TradingStations = 4;
			SoloGames.Build(game, PlayerInGame.AutomaId, 10, 7, BuildingType.ResearchLab);

			Assert.Equal(new UpgradeStep(Hex(10, 7), BuildingType.ResearchLab, BuildingType.AcademyLeft), AutomaChoices.ChooseUpgrade(game, Card(4)));
		}

		[Fact]
		public void UpgradeTieBreaksDistanceThenDirection()
		{
			var game = Board();
			SoloGames.Build(game, PlayerInGame.AutomaId, 10, 7, BuildingType.Mine);
			SoloGames.Build(game, PlayerInGame.AutomaId, 14, 7, BuildingType.Mine);
			Assert.Equal(Hex(10, 7), AutomaChoices.ChooseUpgrade(game, Card(4)).HexId);

			SoloGames.Build(game, SoloGames.PersonId, 16, 7, BuildingType.Mine);
			Assert.Equal(Hex(14, 7), AutomaChoices.ChooseUpgrade(game, Card(4)).HexId);
		}

		[Fact]
		public void FiraksListDowngradesALabBeforeAMine()
		{
			var game = Board(Race.Firaks, PlanetType.Titanium);
			Automa.State.Buildings.PlanetaryInstitute = true;
			SoloGames.Build(game, PlayerInGame.AutomaId, 10, 7, BuildingType.ResearchLab);

			Assert.Equal(new UpgradeStep(Hex(10, 7), BuildingType.ResearchLab, BuildingType.TradingStation), AutomaChoices.ChooseUpgrade(game, Card(4), UpgradeList.Firaks));
			Assert.Equal(new UpgradeStep(Hex(12, 7), BuildingType.Mine, BuildingType.TradingStation), AutomaChoices.ChooseUpgrade(game, Card(4)));
		}

		[Fact]
		public void NothingToUpgradeGivesNull()
		{
			var game = EmptyBoard();
			SoloGames.Build(game, PlayerInGame.AutomaId, 12, 7, BuildingType.PlanetaryInstitute);
			SoloGames.Build(game, PlayerInGame.AutomaId, 8, 7, BuildingType.AcademyLeft);
			SoloGames.Build(game, PlayerInGame.AutomaId, 16, 7, BuildingType.AcademyRight);

			Assert.Null(AutomaChoices.ChooseUpgrade(game, Card(4)));
		}

		[Fact]
		public void PowerQicNumberedOverTenSpaces()
		{
			var game = Board();

			Assert.Equal(new PowerQicStep(PowerActionType.Gain2Ores, null), AutomaChoices.ChoosePowerQic(game, Card(3)));
			Assert.Equal(new PowerQicStep(PowerActionType.Gain1TerraformingStep, null), AutomaChoices.ChoosePowerQic(game, Card(5)));
		}

		[Fact]
		public void TakenSpacesAreSkipped()
		{
			var game = Board();
			var board = game.BoardState.ResearchBoard;
			board.PowerActions.ToList().ForEach(a => a.IsAvailable = false);

			Assert.Equal(new PowerQicStep(null, QicActionType.RescoreFederationBonus), AutomaChoices.ChoosePowerQic(game, Card(5)));

			board.QicActions.ToList().ForEach(a => a.IsAvailable = false);
			Assert.Null(AutomaChoices.ChoosePowerQic(game, Card(5)));
		}

		[Fact]
		public void ResearchRandomOverValidTracks()
		{
			var game = Board();
			SetResearch(Automa, 0);

			Assert.Equal(new ResearchStep(ResearchTrackType.Gaiaformation, false), AutomaChoices.ChooseResearch(game, Card(7), false));
		}

		[Fact]
		public void ResearchHighestKeepsTheTopLevel()
		{
			var game = Board();
			SetResearch(Automa, 0, (ResearchTrackType.Economy, 2), (ResearchTrackType.Science, 2));

			Assert.Equal(new ResearchStep(ResearchTrackType.Science, false), AutomaChoices.ChooseResearch(game, Card(2), true));
		}

		[Fact]
		public void LevelFourTakesTheAdvancedTile()
		{
			var game = Board();
			SetResearch(Automa, 5, (ResearchTrackType.Navigation, 4));

			Assert.Equal(new ResearchStep(ResearchTrackType.Navigation, true), AutomaChoices.ChooseResearch(game, Card(7), false));
			Assert.Equal(new ResearchStep(ResearchTrackType.Navigation, true), AutomaChoices.ResearchOn(game, ResearchTrackType.Navigation));
		}

		[Fact]
		public void LevelFourWithoutTileNeedsAFreeTop()
		{
			var game = Board();
			SetResearch(Automa, 5, (ResearchTrackType.Navigation, 4));
			game.BoardState.ResearchBoard.Tracks.Single(t => t.Id == ResearchTrackType.Navigation).IsAdvancedTileAvailable = false;

			Assert.Equal(new ResearchStep(ResearchTrackType.Navigation, false), AutomaChoices.ChooseResearch(game, Card(7), false));

			SetResearch(game.GetPlayer(SoloGames.PersonId), 0, (ResearchTrackType.Navigation, 5));
			Assert.Null(AutomaChoices.ChooseResearch(game, Card(7), false));
			Assert.Null(AutomaChoices.ResearchOn(game, ResearchTrackType.Navigation));
		}
	}
}
