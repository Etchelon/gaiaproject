using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Entities;

namespace GaiaProject.Engine.Logic.LostFleet
{
	/// <summary>What a spaceship's action space does once its cost is paid (LF p.13, p.14; LF art Boards/Ships).</summary>
	/// <remarks>
	/// Stored by number through PlayerState.PendingShipEffect: append only, never insert or reorder, or a stored game would
	/// read another effect.
	/// </remarks>
	public enum ShipActionEffect
	{
		RescoreFederationToken, UpgradeTradingStationToResearchLab, RangeBoost,      // Twilight 1, 2, 3
		GainTechnologyTile, UpgradeMineToTradingStation, GainCreditsAndQic,          // Rebellion 1, 2, 3
		PointsPerStandardTechTile, InstantGaiaProject, TerraformingStep,             // T F Mars 1, 2, 3
		PointsPerPlanetType, ResearchStep, AsteroidMine                              // Eclipse 1, 2, 3
	}

	/// <summary>
	/// One action space of a spaceship: Space is 1 to 3 from left to right on the ship's picture; Cost is the one printed
	/// above it, Power being power spent from area III as for a power action. The cost is never changed: build a new
	/// Resources to pay it.
	/// </summary>
	public sealed record ShipActionSpace(Spaceship Ship, int Space, Resources Cost, ShipActionEffect Effect);

	/// <summary>The twelve action spaces of the four spaceships (LF p.10, p.13, p.14; LF art Boards/Ships).</summary>
	public static class ShipActions
	{
		public const int Spaces = 3;

		public static IReadOnlyList<ShipActionSpace> All { get; } = new List<ShipActionSpace>
		{
			new(Spaceship.Twilight, 1, new Resources { Qic = 3 }, ShipActionEffect.RescoreFederationToken),
			new(Spaceship.Twilight, 2, new Resources { Power = 3, Ores = 2 }, ShipActionEffect.UpgradeTradingStationToResearchLab),
			new(Spaceship.Twilight, 3, new Resources { Knowledge = 1 }, ShipActionEffect.RangeBoost),
			new(Spaceship.Rebellion, 1, new Resources { Qic = 3 }, ShipActionEffect.GainTechnologyTile),
			new(Spaceship.Rebellion, 2, new Resources { Power = 3, Ores = 1 }, ShipActionEffect.UpgradeMineToTradingStation),
			new(Spaceship.Rebellion, 3, new Resources { Knowledge = 2 }, ShipActionEffect.GainCreditsAndQic),
			new(Spaceship.TFMars, 1, new Resources { Qic = 2 }, ShipActionEffect.PointsPerStandardTechTile),
			new(Spaceship.TFMars, 2, new Resources { Power = 2 }, ShipActionEffect.InstantGaiaProject),
			new(Spaceship.TFMars, 3, new Resources { Credits = 3 }, ShipActionEffect.TerraformingStep),
			new(Spaceship.Eclipse, 1, new Resources { Qic = 2 }, ShipActionEffect.PointsPerPlanetType),
			new(Spaceship.Eclipse, 2, new Resources { Power = 3, Knowledge = 2 }, ShipActionEffect.ResearchStep),
			new(Spaceship.Eclipse, 3, new Resources { Credits = 6 }, ShipActionEffect.AsteroidMine),
		};

		/// <summary>
		/// The upgrade an effect owes, at no further cost (LF p.13; the author's call 5: each ship gives the one its picture
		/// shows): a trading station to a research lab on the Twilight, a mine to a trading station on the Rebellion; null for
		/// the other effects.
		/// </summary>
		public static (BuildingType From, BuildingType To)? Upgrade(ShipActionEffect? effect)
		{
			return effect switch
			{
				ShipActionEffect.UpgradeMineToTradingStation => (BuildingType.Mine, BuildingType.TradingStation),
				ShipActionEffect.UpgradeTradingStationToResearchLab => (BuildingType.TradingStation, BuildingType.ResearchLab),
				_ => null,
			};
		}

		/// <summary>Null when the space is not 1, 2 or 3.</summary>
		public static ShipActionSpace Get(Spaceship ship, int space)
		{
			return All.SingleOrDefault(s => s.Ship == ship && s.Space == space);
		}

		/// <summary>
		/// What a space is paid with, as the rulebook names the action: "Q.I.C." (a Q.I.C. cost), "power" (power in its cost),
		/// "knowledge", "credit".
		/// </summary>
		public static string Kind(Spaceship ship, int space)
		{
			var cost = Get(ship, space).Cost;
			if (cost.Qic > 0)
			{
				return "Q.I.C.";
			}
			if (cost.Power > 0)
			{
				return "power";
			}
			return cost.Knowledge > 0 ? "knowledge" : "credit";
		}

		/// <summary>The cost as the website and the refusals show it: "3 Q.I.C.", "3 power and 2 ore", "1 knowledge", "6 credits".</summary>
		public static string Describe(Resources cost)
		{
			var parts = new List<string>();
			if (cost.Qic > 0)
			{
				parts.Add($"{cost.Qic} Q.I.C.");
			}
			if (cost.Power > 0)
			{
				parts.Add($"{cost.Power} power");
			}
			if (cost.Ores > 0)
			{
				parts.Add($"{cost.Ores} ore");
			}
			if (cost.Knowledge > 0)
			{
				parts.Add($"{cost.Knowledge} knowledge");
			}
			if (cost.Credits > 0)
			{
				parts.Add($"{cost.Credits} credits");
			}
			return string.Join(" and ", parts);
		}
	}
}
