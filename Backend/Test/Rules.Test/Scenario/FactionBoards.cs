using System.Collections.Generic;
using GaiaProject.Engine.Enums;

namespace Rules.Test.Scenario
{
	/// <summary>
	/// The home planet type of each faction (RB p.20-21). The two factions of a double-sided faction board (RB p.2) share
	/// its colour and so its home planet type: the type names the board. The new factions of The Lost Fleet have no home
	/// planet, only a starting planet type (StartingPlanet).
	/// </summary>
	public static class FactionBoards
	{
		private static readonly Dictionary<Race, PlanetType> Homes = new()
		{
			[Race.Terrans] = PlanetType.Terra,
			[Race.Lantids] = PlanetType.Terra,
			[Race.Xenos] = PlanetType.Desert,
			[Race.Gleens] = PlanetType.Desert,
			[Race.Taklons] = PlanetType.Swamp,
			[Race.Ambas] = PlanetType.Swamp,
			[Race.HadschHallas] = PlanetType.Oxide,
			[Race.Ivits] = PlanetType.Oxide,
			[Race.Geodens] = PlanetType.Volcanic,
			[Race.BalTaks] = PlanetType.Volcanic,
			[Race.Firaks] = PlanetType.Titanium,
			[Race.Bescods] = PlanetType.Titanium,
			[Race.Nevlas] = PlanetType.Ice,
			[Race.Itars] = PlanetType.Ice,
		};

		public static PlanetType HomePlanet(Race race) => Homes[race];

		/// <summary>
		/// The planet type a faction places its starting structures on: its home planet, or for the new factions, which have no
		/// home planet (LF p.7), asteroids for the Darkanians and the Tinkeroids and a protoplanet for the Moweyds and the Space
		/// Giants (LF p.13).
		/// </summary>
		public static PlanetType StartingPlanet(Race race) => race switch
		{
			Race.Darkanians or Race.Tinkeroids => PlanetType.Asteroids,
			Race.Moweyds or Race.SpaceGiants => PlanetType.Protoplanet,
			_ => HomePlanet(race),
		};
	}
}
