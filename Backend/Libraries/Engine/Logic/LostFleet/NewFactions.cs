using System;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.Logic.LostFleet
{
	/// <summary>
	/// What sets The Lost Fleet's four factions apart from the base game's (LF p.7, p.13; LF art Races/Boards_original):
	/// which factions are new, the planet they start on, the structure and the shuttle they start with, and what their
	/// terraforming and Gaia planets cost. The numbers of their boards sit beside every other faction's, in RaceUtils and
	/// IncomeUtils, and their terraforming row in TerraformingBoard.
	/// </summary>
	public static class NewFactions
	{
		public static bool IsNew(Race race)
		{
			return race is Race.Darkanians or Race.Tinkeroids or Race.Moweyds or Race.SpaceGiants;
		}

		/// <summary>LF p.7, p.13: the Tinkeroids start with their planetary institute, the other three with one mine.</summary>
		public static BuildingType StartingStructure(Race race)
		{
			return race switch
			{
				Race.Tinkeroids => BuildingType.PlanetaryInstitute,
				Race.Darkanians or Race.Moweyds or Race.SpaceGiants => BuildingType.Mine,
				_ => throw new ArgumentOutOfRangeException(nameof(race), race, "Only the new factions have their own starting structure"),
			};
		}

		/// <summary>
		/// The ship a faction starts with a shuttle on, or null: the Moweyds start with one on the T F Mars (LF p.13). It is
		/// placed, not explored: no VP, no power.
		/// </summary>
		public static Spaceship? StartsWithShuttleOn(Race race)
		{
			return race == Race.Moweyds ? Spaceship.TFMars : null;
		}

		/// <summary>LF p.13: asteroids for the Darkanians and the Tinkeroids, a protoplanet for the Moweyds and the Space Giants. They have no home planet (LF p.7).</summary>
		public static PlanetType StartingPlanetType(Race race)
		{
			return race switch
			{
				Race.Darkanians or Race.Tinkeroids => PlanetType.Asteroids,
				Race.Moweyds or Race.SpaceGiants => PlanetType.Protoplanet,
				_ => throw new ArgumentOutOfRangeException(nameof(race), race, "Only the new factions have a starting planet type; a base faction starts on its home planet"),
			};
		}

		/// <summary>
		/// The steps from any other standard planet type (LF p.13): the Darkanians 1, the Space Giants 2; the Moweyds and the
		/// Tinkeroids 3 for the three types of their terraforming board and 1 for the other four.
		/// </summary>
		public static TerraformationCost StepsToStandardPlanet(PlayerInGame player, PlanetType type)
		{
			return player.RaceId switch
			{
				Race.Darkanians => TerraformationCost.OneStep,
				Race.SpaceGiants => TerraformationCost.TwoSteps,
				// Their types are null until TerraformingBoard.Assign has seen every faction
				Race.Moweyds or Race.Tinkeroids => player.State.ThreeStepPlanetTypes?.Contains(type) == true ? TerraformationCost.ThreeSteps : TerraformationCost.OneStep,
				_ => throw new ArgumentOutOfRangeException(nameof(player), player.RaceId, "Only the new factions have their own steps; a base faction reads its colour wheel"),
			};
		}

		/// <summary>The Q.I.C. a Gaia planet costs (LF p.13; LF art Races/Boards_original): 2 for the Darkanians, the Tinkeroids and the Space Giants, 1 for every other faction.</summary>
		public static int GaiaPlanetQic(Race race)
		{
			return race is Race.Darkanians or Race.Tinkeroids or Race.SpaceGiants ? 2 : 1;
		}
	}
}
