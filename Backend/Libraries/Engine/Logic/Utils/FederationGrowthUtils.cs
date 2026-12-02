using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;

namespace GaiaProject.Engine.Logic.Utils
{
	public static class FederationGrowthUtils
	{
		/// <summary>
		/// The growth of a federation when the player colonizes a planet (a mine or the Lost Planet) on the given hex, read from
		/// the state before the planet is colonized. RB p.14: a planet colonized next to one own federation joins it, and the
		/// player's structures connected to that planet that are in no federation join with it (owner ruling 2026-12-02).
		/// A planet next to two or more own federations has no effect on them (RB p.14): they stay apart and the planet, with
		/// the structures connected to it, joins none, since joining one of them would be an arbitrary choice the rulebook does
		/// not make. Null when no federation grows.
		/// </summary>
		public static EnlargeFederationEffect GetFederationGrowth(Hex newPlanetHex, PlayerInGame player, MapService mapService)
		{
			var federations = player.State.Federations;
			var adjacentHexes = mapService.GetAdjacentHexes(newPlanetHex);
			var touchedFederationIds = adjacentHexes
				.Select(h => federations.FirstOrDefault(fed => fed.HexIds.Contains(h.Id))?.Id)
				.Where(id => id != null)
				.Distinct()
				.ToList();
			if (touchedFederationIds.Count != 1)
			{
				return null;
			}

			var federatedHexIds = federations.SelectMany(fed => fed.HexIds).ToHashSet();
			var joiningHexes = adjacentHexes
				.Where(h => !federatedHexIds.Contains(h.Id))
				.WithPlayer(player.Id)
				.WithFederatableBuildings()
				.SelectMany(h => mapService.GetBuildingCluster(h, player.Id, federatedHexIds))
				.DistinctBy(h => h.Id)
				.ToList();
			return new EnlargeFederationEffect(
				touchedFederationIds.Single(),
				newPlanetHex.Id,
				joiningHexes.Any() ? new List<List<Hex>> { joiningHexes } : new List<List<Hex>>()
			);
		}
	}
}
