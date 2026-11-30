using System;
using System.Linq;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Model;
using Xunit;

namespace Engine.Test.Logic.Automa
{
	public class AutomaPlannerTests
	{
		// The power and Q.I.C. spaces picked by numbered selection over the ten free spaces (seven power, three Q.I.C.).
		// Card 2 counts 2 right: index 1.
		private const PowerActionType SecondSpace = PowerActionType.Gain2TerraformingSteps;

		// Card 3 counts 3 right: index 2, then index 2 of the nine spaces still free.
		private const PowerActionType ThirdSpace = PowerActionType.Gain2Ores;
		private const PowerActionType ThirdOfTheRemainingNine = PowerActionType.Gain7Credits;

		// Card 7 counts 4 right: index 3.
		private const PowerActionType FourthSpace = PowerActionType.Gain7Credits;

		private GaiaProjectGame _game;

		private PlayerInGame Automa => _game.GetPlayer(PlayerInGame.AutomaId);

		private string Hex(int row, int column) => SoloGames.At(_game, row, column).Id;

		private static DecisionCard Card(int number) => AutomaCards.Get(number);

		private static AutomaTurnPlan Plan(GaiaProjectGame game, int action, int support) =>
			AutomaPlanner.PlanCardTurn(game, Card(action), Card(support));

		// An Automa with a mine at (12, 7) on its home planet.
		private GaiaProjectGame Board(Race faction, PlanetType home, AutomaDifficulty difficulty = AutomaDifficulty.Automa)
		{
			EmptyBoard(faction, difficulty);
			SoloGames.Planet(_game, 12, 7, home);
			SoloGames.Build(_game, PlayerInGame.AutomaId, 12, 7, BuildingType.Mine);
			return _game;
		}

		private GaiaProjectGame EmptyBoard(Race faction, AutomaDifficulty difficulty = AutomaDifficulty.Automa)
		{
			_game = SoloGames.Rounds(faction, faction == Race.Terrans ? Race.Gleens : Race.Terrans, difficulty);
			return _game;
		}

		private void Planets(PlanetType type, params (int Row, int Column)[] at)
		{
			foreach (var (row, column) in at)
			{
				SoloGames.Planet(_game, row, column, type);
			}
		}

		private GaiaProjectGame Geodens(AutomaDifficulty difficulty = AutomaDifficulty.Automa) =>
			Board(Race.Geodens, PlanetType.Volcanic, difficulty);

		private GaiaProjectGame GeodensWithoutPowerOrQic()
		{
			var game = Geodens();
			var board = game.BoardState.ResearchBoard;
			board.PowerActions.ToList().ForEach(a => a.IsAvailable = false);
			board.QicActions.ToList().ForEach(a => a.IsAvailable = false);
			return game;
		}

		private GaiaProjectGame GeodensAlptraumaWithDesert()
		{
			var game = Geodens(AutomaDifficulty.Alptrauma);
			Planets(PlanetType.Desert, (10, 7));
			return game;
		}

		private GaiaProjectGame GeodensAlptrauma() => Geodens(AutomaDifficulty.Alptrauma);

		private GaiaProjectGame TerransWithIceAndTransdim()
		{
			var game = Board(Race.Terrans, PlanetType.Terra);
			Planets(PlanetType.Ice, (10, 7));
			Planets(PlanetType.Transdim, (10, 9));
			return game;
		}

		private GaiaProjectGame HadschHallasWithAMine() => Board(Race.HadschHallas, PlanetType.Oxide);

		private GaiaProjectGame HadschHallasWithNothingToUpgrade()
		{
			var game = EmptyBoard(Race.HadschHallas);
			SoloGames.Build(game, PlayerInGame.AutomaId, 12, 7, BuildingType.PlanetaryInstitute);
			SoloGames.Build(game, PlayerInGame.AutomaId, 8, 7, BuildingType.AcademyLeft);
			SoloGames.Build(game, PlayerInGame.AutomaId, 16, 7, BuildingType.AcademyRight);
			Planets(PlanetType.Oxide, (14, 9));
			return game;
		}

		private GaiaProjectGame XenosWithDesert()
		{
			var game = Xenos();
			Planets(PlanetType.Desert, (10, 7));
			return game;
		}

		private GaiaProjectGame Xenos() => Board(Race.Xenos, PlanetType.Desert);

		private GaiaProjectGame Itars() => Board(Race.Itars, PlanetType.Ice);

		private GaiaProjectGame ItarsWithOneSpaceLeft()
		{
			var game = Itars();
			var board = game.BoardState.ResearchBoard;
			board.PowerActions.ToList().ForEach(a => a.IsAvailable = false);
			board.QicActions.Where(a => a.Type != QicActionType.GainPointsPerPlanetTypes).ToList().ForEach(a => a.IsAvailable = false);
			return game;
		}

		private GaiaProjectGame TaklonsWithTitaniumAndAPersonMine()
		{
			var game = Board(Race.Taklons, PlanetType.Swamp);
			Planets(PlanetType.Titanium, (10, 7), (14, 7));
			SoloGames.Build(game, SoloGames.PersonId, 16, 7, BuildingType.Mine);
			return game;
		}

		private GaiaProjectGame FiraksWithInstituteAndAMine()
		{
			var game = Board(Race.Firaks, PlanetType.Titanium);
			Automa.State.Buildings.PlanetaryInstitute = true;
			return game;
		}

		private GaiaProjectGame FiraksWithAStationOnly()
		{
			var game = EmptyBoard(Race.Firaks);
			SoloGames.Build(game, PlayerInGame.AutomaId, 12, 7, BuildingType.TradingStation);
			var buildings = Automa.State.Buildings;
			buildings.PlanetaryInstitute = true;
			buildings.AcademyLeft = true;
			buildings.AcademyRight = true;
			return game;
		}

		[Fact]
		public void ABuildWithNothingInRangeUpgradesInstead()
		{
			var plan = Plan(Geodens(), 4, 2);

			Assert.Equal(new AutomaStep[] { new UpgradeStep(Hex(12, 7), BuildingType.Mine, BuildingType.TradingStation) }, plan.Steps);
			Assert.Equal(new[] { new AutomaVp(1, "card 4") }, plan.Vp);
			Assert.Equal($"upgrades Mine to Trading Station in sector {SoloGames.At(_game, 12, 7).SectorNumber + 1}", plan.Summary);
		}

		[Fact]
		public void CardVpComeEvenWhenNothingHappens()
		{
			var plan = Plan(GeodensWithoutPowerOrQic(), 12, 4);

			Assert.Empty(plan.Steps);
			Assert.Equal(new[] { new AutomaVp(3, "card 12") }, plan.Vp);
			Assert.Equal("no power or Q.I.C. action left", plan.Summary);
		}

		[Fact]
		public void ATileTakingResearchStepSaysTheAutomaStaysAtLevelFour()
		{
			var game = Geodens();
			foreach (var advancement in Automa.State.ResearchAdvancements)
			{
				advancement.Steps = advancement.Track == ResearchTrackType.Navigation ? 4 : 5;
			}

			var plan = Plan(game, 7, 4);

			Assert.Equal(new AutomaStep[] { new ResearchStep(ResearchTrackType.Navigation, true) }, plan.Steps);
			Assert.Contains("stays at level 4 in", plan.Summary);
			Assert.DoesNotContain("advances in", plan.Summary);
		}

		[Fact]
		public void CardSevenGivesNoVp()
		{
			var plan = Plan(GeodensAlptrauma(), 7, 1);

			Assert.Equal(new AutomaStep[] { new ResearchStep(ResearchTrackType.Terraformation, false) }, plan.Steps);
			Assert.Empty(plan.Vp);
		}

		[Fact]
		public void AlptraumaRaisesEachGain()
		{
			var plan = Plan(GeodensAlptraumaWithDesert(), 6, 4);

			Assert.Equal(new AutomaStep[] { new BuildMineStep(Hex(10, 7)) }, plan.Steps);
			Assert.Equal(new[] { new AutomaVp(4, "card 6"), new AutomaVp(3, "Geodens ability") }, plan.Vp);
		}

		[Fact]
		public void GeodensGainNothingExtraForAPlanetTypeTheyAlreadyHave()
		{
			var game = Geodens();
			// The home planet is volcanic: a second volcanic planet in range is not a new planet type
			SoloGames.Planet(game, 10, 7, PlanetType.Volcanic);

			var plan = Plan(game, 6, 4);

			Assert.Equal(new AutomaStep[] { new BuildMineStep(Hex(10, 7)) }, plan.Steps);
			Assert.Equal(new[] { new AutomaVp(3, "card 6") }, plan.Vp);
		}

		[Fact]
		public void TerransResearchGaiaProjectThenMine()
		{
			var plan = Plan(TerransWithIceAndTransdim(), 9, 4);

			Assert.Equal(new AutomaStep[] { new ResearchStep(ResearchTrackType.Gaiaformation, false), new BuildMineStep(Hex(10, 9)) }, plan.Steps);
			Assert.Equal(new[] { new AutomaVp(2, "faction action") }, plan.Vp);
		}

		[Fact]
		public void GeodensResearchRandomThenPowerQic()
		{
			var plan = Plan(Geodens(), 13, 7);

			Assert.Equal(new AutomaStep[] { new ResearchStep(ResearchTrackType.Gaiaformation, false), new PowerQicStep(FourthSpace, null) }, plan.Steps);
			Assert.Equal(new[] { new AutomaVp(1, "faction action") }, plan.Vp);
		}

		[Fact]
		public void HadschHallasUpgradeOrBuild()
		{
			var plan = Plan(HadschHallasWithAMine(), 9, 4);

			Assert.Equal(new AutomaStep[] { new UpgradeStep(Hex(12, 7), BuildingType.Mine, BuildingType.TradingStation) }, plan.Steps);
			Assert.Equal(new[] { new AutomaVp(1, "faction action"), new AutomaVp(3, "Hadsch Hallas ability") }, plan.Vp);

			plan = Plan(HadschHallasWithNothingToUpgrade(), 9, 4);

			Assert.Equal(new AutomaStep[] { new BuildMineStep(Hex(14, 9)) }, plan.Steps);
			Assert.Equal(new[] { new AutomaVp(1, "faction action") }, plan.Vp);
		}

		[Fact]
		public void XenosFactionActionIsNotDoubled()
		{
			var plan = Plan(XenosWithDesert(), 9, 2);

			Assert.Equal(new AutomaStep[] { new BuildMineStep(Hex(10, 7)), new PowerQicStep(SecondSpace, null) }, plan.Steps);
			Assert.Equal(new[] { new AutomaVp(2, "faction action") }, plan.Vp);
		}

		[Fact]
		public void XenosCardPowerQicIsDoubled()
		{
			var plan = Plan(Xenos(), 5, 3);

			Assert.Equal(new AutomaStep[] { new PowerQicStep(ThirdSpace, null), new PowerQicStep(ThirdOfTheRemainingNine, null) }, plan.Steps);
			Assert.Equal(new[] { new AutomaVp(1, "card 5") }, plan.Vp);
		}

		[Fact]
		public void ItarsTwoPowerQicWithOneSupportCard()
		{
			var plan = Plan(Itars(), 9, 3);

			Assert.Equal(new AutomaStep[] { new PowerQicStep(ThirdSpace, null), new PowerQicStep(ThirdOfTheRemainingNine, null) }, plan.Steps);
			Assert.Equal(new[] { new AutomaVp(4, "faction action") }, plan.Vp);

			plan = Plan(ItarsWithOneSpaceLeft(), 9, 3);

			Assert.Equal(new AutomaStep[] { new PowerQicStep(null, QicActionType.GainPointsPerPlanetTypes) }, plan.Steps);
			Assert.Equal(new[] { new AutomaVp(4, "faction action") }, plan.Vp);
		}

		[Fact]
		public void TaklonsBuildNearestToThePersonThenPowerQic()
		{
			var plan = Plan(TaklonsWithTitaniumAndAPersonMine(), 9, 3);

			Assert.Equal(new AutomaStep[] { new BuildMineStep(Hex(14, 7)), new PowerQicStep(ThirdSpace, null) }, plan.Steps);
			Assert.Equal(new[] { new AutomaVp(2, "faction action") }, plan.Vp);
		}

		[Fact]
		public void FiraksOwnListThenResearchAfterALab()
		{
			var plan = Plan(FiraksWithInstituteAndAMine(), 9, 4);

			Assert.Equal(new AutomaStep[] { new UpgradeStep(Hex(12, 7), BuildingType.Mine, BuildingType.TradingStation) }, plan.Steps);
			Assert.Equal(new[] { new AutomaVp(2, "faction action") }, plan.Vp);

			plan = Plan(FiraksWithAStationOnly(), 1, 4);

			Assert.Equal(new AutomaStep[]
			{
				new UpgradeStep(Hex(12, 7), BuildingType.TradingStation, BuildingType.ResearchLab),
				new ResearchStep(ResearchTrackType.ArtificialIntelligence, false)
			}, plan.Steps);
			Assert.Equal(new[] { new AutomaVp(1, "card 1") }, plan.Vp);
		}

		[Fact]
		public void PlanningChangesNothing()
		{
			var turns = new (Func<GaiaProjectGame> Board, int Action, int Support)[]
			{
				(() => Geodens(), 4, 2),
				(GeodensWithoutPowerOrQic, 12, 4),
				(GeodensAlptrauma, 7, 1),
				(GeodensAlptraumaWithDesert, 6, 4),
				(TerransWithIceAndTransdim, 9, 4),
				(() => Geodens(), 13, 7),
				(HadschHallasWithAMine, 9, 4),
				(HadschHallasWithNothingToUpgrade, 9, 4),
				(XenosWithDesert, 9, 2),
				(Xenos, 5, 3),
				(Itars, 9, 3),
				(ItarsWithOneSpaceLeft, 9, 3),
				(TaklonsWithTitaniumAndAPersonMine, 9, 3),
				(FiraksWithInstituteAndAMine, 9, 4),
				(FiraksWithAStationOnly, 1, 4)
			};
			foreach (var (board, action, support) in turns)
			{
				var game = board();
				var before = GameDocumentSerializer.ToJson(game);

				var plan = Plan(game, action, support);

				Assert.True(plan.Steps.Count + plan.Vp.Count > 0, "Each board plans something.");
				Assert.Equal(before, GameDocumentSerializer.ToJson(game));
			}
		}
	}
}
