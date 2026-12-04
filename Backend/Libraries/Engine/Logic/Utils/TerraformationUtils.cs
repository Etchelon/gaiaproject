using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Entities.Effects.Costs;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.Logic.Utils
{
	public static class TerraformationUtils
	{
		private static readonly Dictionary<Race, Dictionary<PlanetType, TerraformationCost>> TerraformingCostsByRace = new Dictionary<Race, Dictionary<PlanetType, TerraformationCost>>
		{
			{
				Race.Terrans,
				new Dictionary<PlanetType, TerraformationCost>
				{
					{ PlanetType.Terra, TerraformationCost.ZeroSteps },
					{ PlanetType.Ice, TerraformationCost.OneStep },
					{ PlanetType.Oxide, TerraformationCost.OneStep },
					{ PlanetType.Titanium, TerraformationCost.TwoSteps },
					{ PlanetType.Volcanic, TerraformationCost.TwoSteps },
					{ PlanetType.Desert, TerraformationCost.ThreeSteps },
					{ PlanetType.Swamp, TerraformationCost.ThreeSteps},
				}
			},
			{
				Race.Lantids,
				new Dictionary<PlanetType, TerraformationCost>
				{
					{ PlanetType.Terra, TerraformationCost.ZeroSteps },
					{ PlanetType.Ice, TerraformationCost.OneStep },
					{ PlanetType.Oxide, TerraformationCost.OneStep },
					{ PlanetType.Titanium, TerraformationCost.TwoSteps },
					{ PlanetType.Volcanic, TerraformationCost.TwoSteps },
					{ PlanetType.Desert, TerraformationCost.ThreeSteps },
					{ PlanetType.Swamp, TerraformationCost.ThreeSteps},
				}
			},
			{
				Race.Ambas,
				new Dictionary<PlanetType, TerraformationCost>
				{
					{ PlanetType.Swamp, TerraformationCost.ZeroSteps },
					{ PlanetType.Desert, TerraformationCost.OneStep },
					{ PlanetType.Titanium, TerraformationCost.OneStep },
					{ PlanetType.Ice, TerraformationCost.TwoSteps },
					{ PlanetType.Volcanic, TerraformationCost.TwoSteps },
					{ PlanetType.Terra, TerraformationCost.ThreeSteps },
					{ PlanetType.Oxide, TerraformationCost.ThreeSteps },
				}
			},
			{
				Race.Taklons,
				new Dictionary<PlanetType, TerraformationCost>
				{
					{ PlanetType.Swamp, TerraformationCost.ZeroSteps },
					{ PlanetType.Desert, TerraformationCost.OneStep },
					{ PlanetType.Titanium, TerraformationCost.OneStep },
					{ PlanetType.Ice, TerraformationCost.TwoSteps },
					{ PlanetType.Volcanic, TerraformationCost.TwoSteps },
					{ PlanetType.Terra, TerraformationCost.ThreeSteps },
					{ PlanetType.Oxide, TerraformationCost.ThreeSteps },
				}
			},
			{
				Race.Bescods,
				new Dictionary<PlanetType, TerraformationCost>
				{
					{ PlanetType.Titanium, TerraformationCost.ZeroSteps },
					{ PlanetType.Swamp, TerraformationCost.OneStep },
					{ PlanetType.Ice, TerraformationCost.OneStep },
					{ PlanetType.Desert, TerraformationCost.TwoSteps },
					{ PlanetType.Terra, TerraformationCost.TwoSteps },
					{ PlanetType.Oxide, TerraformationCost.ThreeSteps },
					{ PlanetType.Volcanic, TerraformationCost.ThreeSteps },
				}
			},
			{
				Race.Firaks,
				new Dictionary<PlanetType, TerraformationCost>
				{
					{ PlanetType.Titanium, TerraformationCost.ZeroSteps },
					{ PlanetType.Swamp, TerraformationCost.OneStep },
					{ PlanetType.Ice, TerraformationCost.OneStep },
					{ PlanetType.Desert, TerraformationCost.TwoSteps },
					{ PlanetType.Terra, TerraformationCost.TwoSteps },
					{ PlanetType.Oxide, TerraformationCost.ThreeSteps },
					{ PlanetType.Volcanic, TerraformationCost.ThreeSteps },
				}
			},
			{
				Race.Itars,
				new Dictionary<PlanetType, TerraformationCost>
				{
					{ PlanetType.Ice, TerraformationCost.ZeroSteps },
					{ PlanetType.Terra, TerraformationCost.OneStep },
					{ PlanetType.Titanium, TerraformationCost.OneStep },
					{ PlanetType.Oxide, TerraformationCost.TwoSteps },
					{ PlanetType.Swamp, TerraformationCost.TwoSteps },
					{ PlanetType.Desert, TerraformationCost.ThreeSteps },
					{ PlanetType.Volcanic, TerraformationCost.ThreeSteps },
				}
			},
			{
				Race.Nevlas,
				new Dictionary<PlanetType, TerraformationCost>
				{
					{ PlanetType.Ice, TerraformationCost.ZeroSteps },
					{ PlanetType.Terra, TerraformationCost.OneStep },
					{ PlanetType.Titanium, TerraformationCost.OneStep },
					{ PlanetType.Oxide, TerraformationCost.TwoSteps },
					{ PlanetType.Swamp, TerraformationCost.TwoSteps },
					{ PlanetType.Desert, TerraformationCost.ThreeSteps },
					{ PlanetType.Volcanic, TerraformationCost.ThreeSteps },
				}
			},
			{
				Race.HadschHallas,
				new Dictionary<PlanetType, TerraformationCost>
				{
					{ PlanetType.Oxide, TerraformationCost.ZeroSteps },
					{ PlanetType.Terra, TerraformationCost.OneStep },
					{ PlanetType.Volcanic, TerraformationCost.OneStep },
					{ PlanetType.Desert, TerraformationCost.TwoSteps },
					{ PlanetType.Ice, TerraformationCost.TwoSteps },
					{ PlanetType.Titanium, TerraformationCost.ThreeSteps },
					{ PlanetType.Swamp, TerraformationCost.ThreeSteps },
				}
			},
			{
				Race.Ivits,
				new Dictionary<PlanetType, TerraformationCost>
				{
					{ PlanetType.Oxide, TerraformationCost.ZeroSteps },
					{ PlanetType.Terra, TerraformationCost.OneStep },
					{ PlanetType.Volcanic, TerraformationCost.OneStep },
					{ PlanetType.Desert, TerraformationCost.TwoSteps },
					{ PlanetType.Ice, TerraformationCost.TwoSteps },
					{ PlanetType.Titanium, TerraformationCost.ThreeSteps },
					{ PlanetType.Swamp, TerraformationCost.ThreeSteps },
				}
			},
			{
				Race.BalTaks,
				new Dictionary<PlanetType, TerraformationCost>
				{
					{ PlanetType.Volcanic, TerraformationCost.ZeroSteps },
					{ PlanetType.Desert, TerraformationCost.OneStep },
					{ PlanetType.Oxide, TerraformationCost.OneStep },
					{ PlanetType.Swamp, TerraformationCost.TwoSteps },
					{ PlanetType.Terra, TerraformationCost.TwoSteps },
					{ PlanetType.Ice, TerraformationCost.ThreeSteps },
					{ PlanetType.Titanium, TerraformationCost.ThreeSteps },
				}
			},
			{
				Race.Geodens,
				new Dictionary<PlanetType, TerraformationCost>
				{
					{ PlanetType.Volcanic, TerraformationCost.ZeroSteps },
					{ PlanetType.Desert, TerraformationCost.OneStep },
					{ PlanetType.Oxide, TerraformationCost.OneStep },
					{ PlanetType.Swamp, TerraformationCost.TwoSteps },
					{ PlanetType.Terra, TerraformationCost.TwoSteps },
					{ PlanetType.Ice, TerraformationCost.ThreeSteps },
					{ PlanetType.Titanium, TerraformationCost.ThreeSteps },
				}
			},
			{
				Race.Gleens,
				new Dictionary<PlanetType, TerraformationCost>
				{
					{ PlanetType.Desert, TerraformationCost.ZeroSteps },
					{ PlanetType.Swamp, TerraformationCost.OneStep },
					{ PlanetType.Volcanic, TerraformationCost.OneStep },
					{ PlanetType.Oxide, TerraformationCost.TwoSteps },
					{ PlanetType.Titanium, TerraformationCost.TwoSteps },
					{ PlanetType.Ice, TerraformationCost.ThreeSteps },
					{ PlanetType.Terra, TerraformationCost.ThreeSteps },
				}
			},
			{
				Race.Xenos,
				new Dictionary<PlanetType, TerraformationCost>
				{
					{ PlanetType.Desert, TerraformationCost.ZeroSteps },
					{ PlanetType.Swamp, TerraformationCost.OneStep },
					{ PlanetType.Volcanic, TerraformationCost.OneStep },
					{ PlanetType.Oxide, TerraformationCost.TwoSteps },
					{ PlanetType.Titanium, TerraformationCost.TwoSteps },
					{ PlanetType.Ice, TerraformationCost.ThreeSteps },
					{ PlanetType.Terra, TerraformationCost.ThreeSteps },
				}
			},
		};

		/// <summary>The home planet type of a base faction. A new faction has no home planet (LF p.7): ask StartingPlacement.StartingPlanetType.</summary>
		public static PlanetType GetRaceNativePlanetType(Race race)
		{
			var raceData = TerraformingCostsByRace[race];
			return raceData.First(kvp => kvp.Value == TerraformationCost.ZeroSteps).Key;
		}

		public static TerraformationCost GetBaseTerraformingCost(Race race, PlanetType targetPlanetType)
		{
			return targetPlanetType switch
			{
				PlanetType.Gaia => TerraformationCost.OneQic,
				// LF p.10: the same for every faction, so the faction's own table is not read
				PlanetType.Protoplanet => TerraformationCost.ThreeSteps,
				PlanetType.Asteroids => TerraformationCost.ZeroSteps,
				_ => TerraformingCostsByRace[race][targetPlanetType]
			};
		}

		/// <summary>The steps (or Q.I.C.) a player's faction needs for a planet type: a new faction's own for a standard type.</summary>
		public static TerraformationCost GetBaseTerraformingCost(PlayerInGame player, PlanetType targetPlanetType)
		{
			var race = player.RaceId.Value;
			// LF p.7: asteroids and protoplanets cost a new faction what they cost any faction. A Gaia planet keeps the Q.I.C.
			// arm, whose count comes from NewFactions.GaiaPlanetQic (LF p.13)
			return NewFactions.IsNew(race) && TerraformingBoard.StandardTypes.Contains(targetPlanetType)
				? NewFactions.StepsToStandardPlanet(player, targetPlanetType)
				: GetBaseTerraformingCost(race, targetPlanetType);
		}

		public static ResourcesCost GetActualTerraformationCost(PlayerInGame player, PlanetType targetPlanetType, out int nSteps)
		{
			var race = player.RaceId.Value;
			var baseCost = GetBaseTerraformingCost(player, targetPlanetType);
			switch (baseCost)
			{
				case TerraformationCost.OneQic:
					var isGleenWithoutQicAcademy = race == Race.Gleens && !player.State.Buildings.AcademyRight;
					nSteps = 0;
					return isGleenWithoutQicAcademy ? ResourcesCost.TerraformationCost(1) : ResourcesCost.TerraformationOfGaiaPlanetCost(NewFactions.GaiaPlanetQic(race));
				case TerraformationCost.ZeroSteps:
					nSteps = 0;
					return ResourcesCost.TerraformationCost(0);
				case TerraformationCost.OneStep:
				case TerraformationCost.TwoSteps:
				case TerraformationCost.ThreeSteps:
					var oresPerStep = player.State.TerraformingCost;
					var tempSteps = player.State.TempTerraformationSteps ?? 0;
					var actualSteps = Math.Max((int)baseCost - tempSteps, 0);
					var requiredOres = oresPerStep * actualSteps;
					nSteps = (int)baseCost;
					return ResourcesCost.TerraformationCost(requiredOres);
				default:
					throw new Exception($"Base terraformation cost {baseCost} not handled.");
			}
		}
	}
}