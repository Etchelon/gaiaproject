using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.Catalog;
using GaiaProject.Engine.Logic.LostFleet;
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
				?? ValidateMap(setup.Map, seats, options)
				?? ValidateAsteroidMinimum(setup.Map, setup.FinalScoringTiles, seats, options)
				?? ValidateAutomaShip(setup.AutomaShip, options)
				?? ValidateShips(setup.Ships, seats, options)
				?? ValidateEconomyTile(setup.EconomyTile, options)
				?? ValidateExtensionSide(setup.ExtensionSide, seats, options)
				?? ValidateExtraAdvancedTile(setup.ExtraAdvancedTile, setup.AdvancedTiles, options)
				?? ValidateArtifacts(setup.Artifacts, seats, options)
				?? ValidateTerraformingRow(setup.TerraformingRow, options);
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

		private static string ValidateMap(DictatedMap map, int seats, GameOptions options)
		{
			if (map == null)
			{
				return null;
			}
			if (options.Expansion != Expansion.LostFleet)
			{
				return "A dictated map needs a Lost Fleet game.";
			}
			var shapeId = LostFleetShape(options, seats);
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

		/// <summary>
		/// The final scoring tile for the most asteroids needs at least 6 on the board (LF p.4). A legal dictated map is never
		/// turned over to reach them, so one that falls short is refused with that tile.
		/// </summary>
		private static string ValidateAsteroidMinimum(DictatedMap map, FinalScoringTileType[] finalTiles, int seats, GameOptions options)
		{
			if (map == null || finalTiles?.Contains(FinalScoringTileType.Asteroids) != true)
			{
				return null;
			}
			var asteroids = MapService.AsteroidsOf(LostFleetShape(options, seats), map);
			return asteroids < LostFleetMapBuilder.MinimumAsteroids
				? $"The dictated map holds {asteroids} asteroids: the final scoring tile for the most asteroids needs at least {LostFleetMapBuilder.MinimumAsteroids}."
				: null;
		}

		/// <summary>
		/// The board of a Lost Fleet game, one for each count of seats (LF p.4, p.5); the solo board differs from the 2-player
		/// one in its interspace tiles only. The server judges a setup before the engine refuses a count of seats it has no
		/// game for, so such a count gets the nearest board here instead of an exception.
		/// </summary>
		private static MapShape LostFleetShape(GameOptions options, int seats)
		{
			if (options.Automa != null)
			{
				return MapShape.LostFleet1P;
			}
			return seats switch
			{
				3 => MapShape.LostFleet3P,
				>= 4 => MapShape.LostFleet4P,
				_ => MapShape.LostFleet2P,
			};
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

		/// <summary>
		/// The pieces on the ships, dictated whole or not at all as the map is: every ship of the game once, with one of the
		/// new federation tokens, and one kind of the new standard tech tiles on each ship with a place for one (LF p.6).
		/// </summary>
		private static string ValidateShips(DictatedShip[] ships, int seats, GameOptions options)
		{
			if (ships == null)
			{
				return null;
			}
			if (options.Expansion != Expansion.LostFleet)
			{
				return "Dictated ship pieces need a Lost Fleet game.";
			}
			var names = MapService.ShapeDataOf(LostFleetShape(options, seats)).Interspace.Ships;
			var expected = names.Select(Enum.Parse<Spaceship>).OrderBy(s => s);
			if (ships.Any(s => s == null) || !ships.Select(s => s.Ship).OrderBy(s => s).SequenceEqual(expected))
			{
				return $"The dictated ship pieces must name each spaceship of the game once: {string.Join(", ", names)}.";
			}
			var twilight = ships.FirstOrDefault(s => !LostFleetRules.HasATechTilePlace(s.Ship) && s.TechTile.HasValue);
			if (twilight != null)
			{
				return $"The {LostFleetRules.Name(twilight.Ship)} has no place for a standard tech tile.";
			}
			var tiles = GameCatalog.OnShips<StandardTechnologyTileType>(options.Expansion);
			var withoutTile = ships.FirstOrDefault(s => LostFleetRules.HasATechTilePlace(s.Ship) && !(s.TechTile.HasValue && tiles.Contains(s.TechTile.Value)));
			if (withoutTile != null)
			{
				return $"The {LostFleetRules.Name(withoutTile.Ship)} needs one of the spaceships' standard tech tiles.";
			}
			var tileTwice = ships.Where(s => s.TechTile.HasValue).GroupBy(s => s.TechTile.Value).FirstOrDefault(g => g.Count() > 1);
			if (tileTwice != null)
			{
				return $"The dictated ship pieces name {tileTwice.Key} twice.";
			}
			var tokens = GameCatalog.OnShips<FederationTokenType>(options.Expansion);
			var foreign = ships.FirstOrDefault(s => !tokens.Contains(s.FederationToken));
			if (foreign != null)
			{
				return $"{foreign.FederationToken} is not one of the spaceships' federation tokens.";
			}
			var tokenTwice = ships.GroupBy(s => s.FederationToken).FirstOrDefault(g => g.Count() > 1);
			return tokenTwice != null ? $"The dictated ship pieces name {tokenTwice.Key} twice." : null;
		}

		/// <summary>One of the two sides of the adjusted Economy tile, which only a Lost Fleet game has (LF p.6).</summary>
		private static string ValidateEconomyTile(EconomyTileSide? side, GameOptions options)
		{
			if (!side.HasValue)
			{
				return null;
			}
			if (options.Expansion != Expansion.LostFleet)
			{
				return "A dictated Economy tile needs a Lost Fleet game.";
			}
			return Enum.IsDefined(side.Value) ? null : $"{side.Value} is not a side of the Economy tile.";
		}

		/// <summary>
		/// One of the two sides of the scoring board extension, which only a Lost Fleet game has (LF p.5). With 2 players the
		/// extension always shows its 25 VP side, and the solo game uses the 2-player setup (LF p.11), so the Shuttles side
		/// needs 3 or 4 seats.
		/// </summary>
		private static string ValidateExtensionSide(ExtensionSide? side, int seats, GameOptions options)
		{
			if (!side.HasValue)
			{
				return null;
			}
			if (options.Expansion != Expansion.LostFleet)
			{
				return "A dictated extension side needs a Lost Fleet game.";
			}
			if (!Enum.IsDefined(side.Value))
			{
				return $"{side.Value} is not a side of the scoring board extension.";
			}
			return side.Value == ExtensionSide.Shuttles && (options.Automa != null || seats < 3)
				? "The extension shows its 25 VP side with 2 players and in the solo game."
				: null;
		}

		/// <summary>
		/// The advanced tech tile on the scoring board extension, which only a Lost Fleet game has (LF p.5): one of the game's
		/// advanced tiles, and not one of those dictated above the research areas, as the seven are different tiles.
		/// </summary>
		private static string ValidateExtraAdvancedTile(AdvancedTechnologyTileType? tile, AdvancedTechnologyTileType[] advancedTiles, GameOptions options)
		{
			if (!tile.HasValue)
			{
				return null;
			}
			if (options.Expansion != Expansion.LostFleet)
			{
				return "A dictated extension tile needs a Lost Fleet game.";
			}
			if (!GameCatalog.IsInPlay(options.Expansion, tile.Value))
			{
				return $"{tile.Value} is not one of the game's advanced tech tiles.";
			}
			return advancedTiles?.Contains(tile.Value) == true ? $"The dictated advanced tech tiles name {tile.Value} twice." : null;
		}

		/// <summary>
		/// The artifacts on the Twilight (LF p.6): as many as players, each one of the 13 once. The solo game has no Twilight
		/// and no artifacts (LF p.11).
		/// </summary>
		private static string ValidateArtifacts(ArtifactType[] artifacts, int seats, GameOptions options)
		{
			if (artifacts == null)
			{
				return null;
			}
			if (options.Expansion != Expansion.LostFleet)
			{
				return "Dictated artifacts need a Lost Fleet game.";
			}
			if (!MapService.ShapeDataOf(LostFleetShape(options, seats)).Interspace.Ships.Contains(nameof(Spaceship.Twilight)))
			{
				return "This game has no Twilight: its artifacts cannot be dictated.";
			}
			if (artifacts.Length != seats)
			{
				return $"A dictated setup names exactly {seats} artifacts.";
			}
			var all = GameCatalog.OnShips<ArtifactType>(options.Expansion);
			// An undefined value is in no list of the catalog
			foreach (var artifact in artifacts)
			{
				if (!all.Contains(artifact))
				{
					return $"{artifact} is not one of the artifacts.";
				}
			}
			var twice = artifacts.GroupBy(a => a).FirstOrDefault(g => g.Count() > 1);
			return twice != null ? $"The dictated artifacts name {twice.Key} twice." : null;
		}

		/// <summary>The terraforming board's row (LF p.8), which only a Lost Fleet game has: one cube of each standard colour.</summary>
		private static string ValidateTerraformingRow(PlanetType[] row, GameOptions options)
		{
			if (row == null)
			{
				return null;
			}
			if (options.Expansion != Expansion.LostFleet)
			{
				return "A dictated terraforming row needs a Lost Fleet game.";
			}
			var standard = TerraformingBoard.StandardTypes;
			return row.OrderBy(t => t).SequenceEqual(standard.OrderBy(t => t))
				? null
				: "The dictated terraforming row names the seven standard planet types, each once.";
		}

		private static string ValidateMapLength<T>(T[] list, int count, string name)
		{
			return list?.Length == count ? null : $"A dictated map names exactly {count} {name}.";
		}

		/// <summary>
		/// The board's sectors, each once, the first CentreSectorCount of them different candidates for the centre: one with 1
		/// to 3 players (LF p.4), two side by side with 4 (LF p.5), as the map lays them on the positions 0 and 1.
		/// </summary>
		private static string ValidateSectors(string[] sectors, MapService.MapShapeData shape)
		{
			var centres = sectors.Take(shape.CentreSectorCount).ToList();
			var legal = sectors.OrderBy(s => s, StringComparer.Ordinal).SequenceEqual(shape.UsedSectors.OrderBy(s => s, StringComparer.Ordinal))
				&& centres.All(shape.CentreCandidates.Contains)
				&& centres.Distinct().Count() == centres.Count;
			var howMany = shape.CentreSectorCount == 1 ? "one of" : "two of";
			return legal
				? null
				: $"The dictated sectors must be {string.Join(", ", shape.UsedSectors)}, with {howMany} {string.Join(", ", shape.CentreCandidates)} in the centre.";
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

		/// <summary>
		/// The game's set of interspace tiles, every two ships at least the board's distance apart: 5 with 1 and 2 players
		/// (LF p.4), not within 3 spaces with 3 and 4 (LF p.4-5).
		/// </summary>
		private static string ValidateInterspace(string[] tiles, MapService.MapShapeData shape)
		{
			var set = shape.Interspace;
			var expected = set.Ships
				.Concat(Enumerable.Repeat(nameof(PlanetType.Asteroids), set.Asteroids))
				.Concat(Enumerable.Repeat(nameof(PlanetType.Protoplanet), set.Protoplanets))
				.Concat(Enumerable.Repeat(LostFleetMapBuilder.EmptyInterspace, set.Empty))
				.ToList();
			var shipHoles = tiles
				.Select((tile, hole) => (tile, hole))
				.Where(o => set.Ships.Contains(o.tile))
				.Select(o => o.hole)
				.ToList();
			var legal = tiles.OrderBy(t => t, StringComparer.Ordinal).SequenceEqual(expected.OrderBy(t => t, StringComparer.Ordinal))
				&& LostFleetMapBuilder.ShipsAreSpaced(shape, shipHoles);
			return legal
				? null
				: $"The dictated interspace tiles must be {string.Join(", ", expected)}, with every two ships at least {shape.MinimumShipDistance} spaces apart.";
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
