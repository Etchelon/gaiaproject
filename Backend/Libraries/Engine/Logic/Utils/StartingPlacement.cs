using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.Logic.Utils
{
	/// <summary>The structures of the setup and the order they are placed in (RB p.19; LF p.8).</summary>
	public static class StartingPlacement
	{
		/// <summary>The planet type a faction places its starting structures on: its home type, or a new faction's starting type.</summary>
		public static PlanetType StartingPlanetType(Race race)
		{
			return NewFactions.IsNew(race)
				? NewFactions.StartingPlanetType(race)
				: TerraformationUtils.GetRaceNativePlanetType(race);
		}

		/// <summary>The planetary institute for the Ivits (RB p.19) and the Tinkeroids (LF p.13), a mine for every other faction.</summary>
		public static BuildingType StartingStructure(Race race)
		{
			if (NewFactions.IsNew(race))
			{
				return NewFactions.StartingStructure(race);
			}
			return race == Race.Ivits ? BuildingType.PlanetaryInstitute : BuildingType.Mine;
		}

		/// <summary>
		/// One player id per structure, in the order they are placed (LF p.8). Stage 1: the base factions but the Ivits, a mine
		/// each in turn order, a second in reverse turn order, then the Xenos' third. Stage 2: the new factions, one structure
		/// each in turn order from the first player. Stage 3: the Ivits' planetary institute.
		/// </summary>
		public static IReadOnlyList<string> Order(IEnumerable<SeatedFaction> players)
		{
			var inTurnOrder = players.OrderBy(p => p.TurnOrder).ToList();
			var baseFactions = inTurnOrder.Where(p => !NewFactions.IsNew(p.Race) && p.Race != Race.Ivits).ToList();
			var newFactions = inTurnOrder.Where(p => NewFactions.IsNew(p.Race));
			var ivits = inTurnOrder.Where(p => p.Race == Race.Ivits);
			// RB p.19: the Xenos place a third mine once everyone else has placed both of theirs
			var xenos = baseFactions.Where(p => p.Race == Race.Xenos);
			return baseFactions
				.Concat(Enumerable.Reverse(baseFactions))
				.Concat(xenos)
				.Concat(newFactions)
				.Concat(ivits)
				.Select(p => p.PlayerId)
				.ToList();
		}

		public static string First(IEnumerable<SeatedFaction> players)
		{
			return Order(players)[0];
		}

		/// <summary>The player who places after the structure being placed now, whose effect is not applied yet; null after the last.</summary>
		public static string Next(GaiaProjectGame game)
		{
			var order = Order(game.Players.Select(p => new SeatedFaction(p.Id, p.RaceId!.Value, p.TurnOrder)));
			// Every starting structure is a mine or a planetary institute; the Automa's state counts its mines like a person's
			var placed = game.Players.Sum(p => p.State.Buildings.Mines + (p.State.Buildings.PlanetaryInstitute ? 1 : 0))
				// The structure being placed now is not counted yet
				+ 1;
			return placed < order.Count ? order[placed] : null;
		}
	}
}
