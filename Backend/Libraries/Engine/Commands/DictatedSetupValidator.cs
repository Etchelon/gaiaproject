using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.Catalog;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.Commands
{
	public static class DictatedSetupValidator
	{
		private const int RoundScoringTiles = 6;
		private const int FinalScoringTiles = 2;
		private const int StandardTiles = 9;
		private const int AdvancedTiles = 6;

		/// <summary>Null when the command has no setup or a legal one, otherwise the first reason it is not legal.</summary>
		public static string Validate(CreateGameCommand command)
		{
			var setup = command.Setup;
			if (setup == null)
			{
				return null;
			}
			var options = command.Options ?? new GameOptions();
			var expansion = options.Expansion;
			// The server judges a setup before the engine checks the expansion, and the catalog knows no unknown one
			if (!Enum.IsDefined(expansion))
			{
				return "Unknown expansion.";
			}
			var seats = 1 + (command.PlayerIds?.Length ?? 0);
			// The Automa takes a round booster like any player
			var players = seats + (options.Automa != null ? 1 : 0);
			return ValidateList(setup.RoundScoringTiles, RoundScoringTiles, "round scoring tiles", expansion)
				?? ValidateList(setup.FinalScoringTiles, FinalScoringTiles, "final scoring tiles", expansion)
				?? ValidateList(setup.RoundBoosters, players + 3, "round boosters", expansion)
				?? ValidateList(setup.StandardTiles, StandardTiles, "standard tech tiles", expansion)
				?? ValidateList(setup.AdvancedTiles, AdvancedTiles, "advanced tech tiles", expansion)
				?? ValidateFactions(setup.Factions, seats, options)
				?? ValidateMap(setup.Map, options)
				?? ValidateAutomaShip(setup.AutomaShip, options);
		}

		/// <summary>The reason a dictated map that puts two planets of a standard type side by side is refused.</summary>
		internal static string TwinPlanetsReason(PlanetType type) => $"The dictated map puts two {type} planets side by side.";

		private static string ValidateList<T>(T[] dictated, int count, string name, Expansion expansion) where T : struct, Enum
		{
			if (dictated == null)
			{
				return null;
			}
			if (dictated.Length != count)
			{
				return $"A dictated setup names exactly {count} {name}.";
			}
			foreach (var member in dictated)
			{
				if (!GameCatalog.IsInPlay(expansion, member))
				{
					return $"{member} is not one of the game's {name}.";
				}
			}
			var seen = new HashSet<T>();
			foreach (var member in dictated)
			{
				if (!seen.Add(member))
				{
					return $"The dictated {name} name {member} twice.";
				}
			}
			return null;
		}

		private static string ValidateMap(DictatedMap map, GameOptions options)
		{
			if (map == null)
			{
				return null;
			}
			if (options.Expansion != Expansion.LostFleet)
			{
				return "A dictated map needs a Lost Fleet game.";
			}
			// The engine refuses a Lost Fleet game of 3 or 4 seats itself; the solo board differs from the 2-player one in
			// its interspace tiles only
			var shapeId = options.Automa != null ? MapShape.LostFleet1P : MapShape.LostFleet2P;
			var shape = MapService.ShapeDataOf(shapeId);
			return ValidateMapLength(map.Sectors, shape.UsedSectors.Count, "sectors")
				?? ValidateMapLength(map.SectorRotations, shape.UsedSectors.Count, "sector rotations")
				?? ValidateMapLength(map.DeepSpace, shape.Notches.Count, "deep space tiles")
				?? ValidateMapLength(map.DeepSpaceTurns, shape.Notches.Count, "deep space turns")
				?? ValidateMapLength(map.Interspace, shape.Holes.Count, "interspace tiles")
				?? ValidateSectors(map.Sectors, shape)
				?? ValidateRange(map.SectorRotations, MapService.MaxRotationSteps, "a rotation of a sector")
				?? ValidateDeepSpace(map.DeepSpace, shape)
				?? ValidateRange(map.DeepSpaceTurns, LostFleetMapBuilder.DeepSpaceTurns, "a turn of a deep space tile")
				?? ValidateInterspace(map.Interspace, shape)
				?? ValidateNeighbours(map, shapeId);
		}

		/// <summary>One of the solo board's ships (LF p.11): the Automa's shuttle stands on it from the start.</summary>
		private static string ValidateAutomaShip(Spaceship? ship, GameOptions options)
		{
			if (!ship.HasValue)
			{
				return null;
			}
			if (options.Expansion != Expansion.LostFleet || options.Automa == null)
			{
				return "A dictated Automa ship needs a solo Lost Fleet game.";
			}
			// The shape lists its ships by name, so an undefined value, whose name is a number, is in no list
			var ships = MapService.ShapeDataOf(MapShape.LostFleet1P).Interspace.Ships;
			return ships.Contains(ship.Value.ToString()) ? null : $"{ship.Value} is not a spaceship of the solo game.";
		}

		private static string ValidateMapLength<T>(T[] list, int count, string name)
		{
			return list?.Length == count ? null : $"A dictated map names exactly {count} {name}.";
		}

		private static string ValidateSectors(string[] sectors, MapService.MapShapeData shape)
		{
			var centre = sectors[shape.CentreSector!.Value];
			var legal = sectors.OrderBy(s => s, StringComparer.Ordinal).SequenceEqual(shape.UsedSectors.OrderBy(s => s, StringComparer.Ordinal))
				&& shape.CentreCandidates.Contains(centre);
			return legal
				? null
				: $"The dictated sectors must be {string.Join(", ", shape.UsedSectors)}, with one of {string.Join(", ", shape.CentreCandidates)} in the centre.";
		}

		private static string ValidateRange(int[] values, int count, string what)
		{
			foreach (var value in values)
			{
				if (value < 0 || value >= count)
				{
					return $"{value} is not {what} (0 to {count - 1}).";
				}
			}
			return null;
		}

		/// <summary>Each tile once, on either side: a face is the tile's number followed by its side.</summary>
		private static string ValidateDeepSpace(string[] faces, MapService.MapShapeData shape)
		{
			var tiles = shape.DeepSpaceTiles;
			var legal = faces.All(f => f != null && f.Length > 1 && tiles.Contains(f[..^1]) && LostFleetMapBuilder.Sides.Contains(f[^1..]))
				&& faces.Select(f => f[..^1]).Distinct().Count() == faces.Length;
			return legal
				? null
				: $"The dictated deep space tiles must be the tiles {tiles.First()} to {tiles.Last()}, each once, with side a or b.";
		}

		/// <summary>The game's set of interspace tiles, its ships alternating with the other tiles round the ring (LF p.4).</summary>
		private static string ValidateInterspace(string[] tiles, MapService.MapShapeData shape)
		{
			var set = shape.Interspace;
			var expected = set.Ships
				.Concat(Enumerable.Repeat(nameof(PlanetType.Asteroids), set.Asteroids))
				.Concat(Enumerable.Repeat(nameof(PlanetType.Protoplanet), set.Protoplanets))
				.Concat(Enumerable.Repeat(LostFleetMapBuilder.EmptyInterspace, set.Empty))
				.ToList();
			var shipParities = tiles
				.Select((tile, hole) => (tile, hole))
				.Where(o => set.Ships.Contains(o.tile))
				.Select(o => o.hole % 2)
				.Distinct();
			var legal = tiles.OrderBy(t => t, StringComparer.Ordinal).SequenceEqual(expected.OrderBy(t => t, StringComparer.Ordinal))
				&& shipParities.Count() == 1;
			return legal
				? null
				: $"The dictated interspace tiles must be {string.Join(", ", expected)}, with a ship on every second hole.";
		}

		private static string ValidateNeighbours(DictatedMap map, MapShape shape)
		{
			var twins = MapService.FindTwinPlanets(shape, map);
			return twins.HasValue ? TwinPlanetsReason(twins.Value) : null;
		}

		private static string ValidateFactions(Race[] factions, int seats, GameOptions options)
		{
			if (factions == null)
			{
				return null;
			}
			if (factions.Length != seats)
			{
				return $"A dictated setup names one faction per seat: {seats}.";
			}
			var inPlay = GameCatalog.Factions(options.Expansion);
			foreach (var faction in factions)
			{
				if (!inPlay.Contains(faction))
				{
					return $"{faction} is not one of the game's factions.";
				}
			}
			// The factions of a colour share a faction board, so no two players can have them
			for (var i = 0; i < factions.Length; i++)
			{
				for (var j = i + 1; j < factions.Length; j++)
				{
					if (RaceUtils.GetColor(factions[i]) == RaceUtils.GetColor(factions[j]))
					{
						return $"Two dictated factions share a faction board: {factions[i]} and {factions[j]}.";
					}
				}
			}
			if (options.FactionSelectionMode != RaceSelectionMode.Random)
			{
				return "Factions can only be dictated when they are dealt at random.";
			}
			if (options.Auction && options.Automa == null)
			{
				return "Factions cannot be dictated in an auction.";
			}
			var automaFaction = options.Automa?.Faction;
			if (automaFaction.HasValue && RaceUtils.GetColor(automaFaction.Value) == RaceUtils.GetColor(factions[0]))
			{
				return "The dictated faction has the colour of the Automa.";
			}
			return null;
		}
	}
}
