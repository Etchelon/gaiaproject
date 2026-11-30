using System;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Model.Board;
using Xunit;

namespace Engine.Test.Logic.FederationRules
{
	public class IvitsFederationExpandedEffectTests
	{
		/// <summary>The Ivits' federation of 1-18 (3), 1-17 (2) and 2-10 (2) with a satellite on 2-5: 7 power, 3 buildings.</summary>
		private static FederationScene SceneWithFederation() => FederationScene.For(Race.Ivits)
			.Build("1-18", BuildingType.PlanetaryInstitute)
			.Build("1-17", BuildingType.TradingStation)
			.Build("2-10", BuildingType.TradingStation)
			.ExistingFederation("1-18", "1-17", "2-10", "2-5");

		private static void Apply(FederationScene scene, params string[] hexIds)
		{
			var hexes = scene.Game.BoardState.Map.Hexes.Where(h => hexIds.Contains(h.Id)).ToList();
			new IvitsFederationExpandedEffect(hexes) { PlayerId = scene.PlayerId }.ApplyTo(scene.Game);
		}

		[Fact]
		public void OnlyTheHexesNotHeldYetJoinAndOnlyStructuresBringPowerAndBuildings()
		{
			var scene = SceneWithFederation().Build("2-7", BuildingType.TradingStation);

			// 1-17 is held already, 2-7 is a new structure, 2-2 a new space with no structure yet
			Apply(scene, "1-17", "2-7", "2-2");

			var federation = scene.Game.GetPlayer(scene.PlayerId).State.Federations.Single();
			Assert.Equal(new[] { "1-17", "1-18", "2-10", "2-2", "2-5", "2-7" }, federation.HexIds.OrderBy(h => h, StringComparer.Ordinal));
			Assert.Equal(9, federation.TotalPowerValue);
			Assert.Equal(4, federation.NumBuildings);
		}

		[Fact]
		public void ASpaceStationBringsItsPowerValueButIsNoBuilding()
		{
			var scene = SceneWithFederation().Build("1-16", BuildingType.IvitsSpaceStation);
			var station = scene.Game.BoardState.Map.Hexes.Single(h => h.Id == "1-16").Buildings.Single();

			Apply(scene, "1-16");

			var federation = scene.Game.GetPlayer(scene.PlayerId).State.Federations.Single();
			Assert.Equal(7 + station.PowerValueInFederation, federation.TotalPowerValue);
			Assert.Equal(3, federation.NumBuildings);
		}
	}
}
