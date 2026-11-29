using System.Collections.Generic;
using GaiaProject.Engine.Enums;

namespace Rules.Test.Scenario
{
	/// <summary>
	/// The home planet type of each faction (RB p.20-21). The two factions of a double-sided faction board (RB p.2) share
	/// its colour and so its home planet type: the type names the board.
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
	}
}
