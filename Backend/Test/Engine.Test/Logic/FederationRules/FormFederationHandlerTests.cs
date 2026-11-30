using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic;
using GaiaProject.Engine.Logic.ActionHandlers.Rounds;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Xunit;

namespace Engine.Test.Logic.FederationRules
{
	public class FormFederationHandlerTests
	{
		/// <summary>The Terrans' planetary institute on 3-16 (3) next to a trading station on 3-18 (2), and a trading station on 3-12 (2), a space (3-14) away.</summary>
		private static FederationScene BaseScene() => FederationScene.For(Race.Terrans)
			.Build("3-16", BuildingType.PlanetaryInstitute)
			.Build("3-18", BuildingType.TradingStation)
			.Build("3-12", BuildingType.TradingStation);

		private static FederationCreatedEffect Form(FederationScene scene, bool validate, string[] buildings, params string[] satellites)
		{
			var action = new FormFederationAction
			{
				PlayerId = scene.PlayerId,
				SelectedBuildings = buildings.ToList(),
				SelectedSatellites = satellites.ToList(),
				SelectedFederationToken = FederationTokenType.Credits,
			};
			var handler = new FormFederationActionHandler();
			handler.ToggleActionValidation(validate);
			return handler.Handle(scene.Game, action).OfType<FederationCreatedEffect>().Single();
		}

		[Fact]
		public void TheFederationHoldsTheWholeGroupsAndTheSatellites()
		{
			var scene = BaseScene().Power(0, 0, 5);

			var formed = Form(scene, true, new[] { "3-16", "3-12" }, "3-14");

			Assert.Equal(new[] { "3-12", "3-14", "3-16", "3-18" }, formed.FederatedHexesIds.OrderBy(h => h, System.StringComparer.Ordinal));
		}

		[Fact]
		public void AFederationMoveReplaysWithValidationOff()
		{
			var scene = BaseScene();

			var formed = Form(scene, false, new[] { "3-16", "3-18", "3-12" });

			Assert.Equal(new[] { "3-12", "3-16", "3-18" }, formed.FederatedHexesIds.OrderBy(h => h, System.StringComparer.Ordinal));
		}

		[Fact]
		public void APlanetWithoutAStructureIsRefusedCleanly()
		{
			var scene = BaseScene();

			var ex = Assert.Throws<InvalidActionException>(() => Form(scene, true, new[] { "3-16", "3-18", "2-0" }));

			Assert.Contains("2-0", ex.Message);
		}
	}
}
