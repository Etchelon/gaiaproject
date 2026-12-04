using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;

namespace GaiaProject.Engine.Logic.LostFleet
{
	/// <summary>What the Lost Fleet's spaceship boards and Exploration Shuttles ask of the state (LF p.8, p.9, p.11).</summary>
	public static class LostFleetRules
	{
		public const int ShuttleSpaces = 4;
		/// <summary>LF p.2: 4 of each kind of the new standard tech tiles.</summary>
		public const int TechTilesOfAStack = 4;

		/// <summary>LF p.5, p.10: what the extension's side of victory points asks in place of the research level.</summary>
		public const int PointsForTheExtensionsTile = 25;
		/// <summary>LF p.5, p.10: what the extension's side of Exploration Shuttles asks in place of the research level.</summary>
		public const int ShipsForTheExtensionsTile = 3;

		private const int ShuttlesOfAPlayer = 3;
		private const int ShuttlesOfAPlayerWithTwoPlayers = 2;

		/// <summary>
		/// 3; a person has 2 in a game of 2 players, the Automa counted (the solo game uses the 2-player setup); the Automa has 3.
		/// 0 when the board has no LostFleet (a base game, and a Lost Fleet game stored before the ships existed).
		/// </summary>
		public static int Shuttles(GaiaProjectGame game, PlayerInGame player)
		{
			if (game.BoardState.LostFleet == null)
			{
				return 0;
			}
			return !player.IsAutoma && game.Players.Count == 2 ? ShuttlesOfAPlayerWithTwoPlayers : ShuttlesOfAPlayer;
		}

		/// <summary>Shuttles minus those on ships.</summary>
		public static int ShuttlesLeft(GaiaProjectGame game, PlayerInGame player)
		{
			var onShips = game.BoardState.LostFleet?.Ships.Sum(s => s.Shuttles.Count(sh => sh.PlayerId == player.Id)) ?? 0;
			return Shuttles(game, player) - onShips;
		}

		/// <summary>Null when the ship is not in play.</summary>
		public static ShipState Ship(GaiaProjectGame game, Spaceship ship)
		{
			return game.BoardState.LostFleet?.Ships.SingleOrDefault(s => s.Id == ship);
		}

		/// <summary>Every ship but the Twilight has a place for a stack of standard tech tiles (LF p.6; LF art Boards/Ships).</summary>
		public static bool HasATechTilePlace(Spaceship ship)
		{
			return ship != Spaceship.Twilight;
		}

		/// <summary>The ship whose stack is of this kind; null when no ship of the game holds one (a base game, a board without pieces, a tile of the research board).</summary>
		public static ShipState ShipWithTechTile(GaiaProjectGame game, StandardTechnologyTileType tile)
		{
			return game.BoardState.LostFleet?.Ships.FirstOrDefault(s => s.TechTiles != null && s.TechTiles.Type == tile);
		}

		public static bool HasShuttleOn(ShipState ship, string playerId)
		{
			return ship.Shuttles.Any(s => s.PlayerId == playerId);
		}

		/// <summary>
		/// The kinds of the stacks that still hold a tile on the ships the player has a shuttle on, in the ships' order: what
		/// LF p.10 adds to a player's choice of a standard tech tile. Empty without ships. Tiles the player owns are not left out.
		/// </summary>
		public static IReadOnlyList<StandardTechnologyTileType> TechTilesInReach(GaiaProjectGame game, PlayerInGame player)
		{
			var ships = game.BoardState.LostFleet?.Ships ?? new List<ShipState>();
			return ships
				.Where(s => s.TechTiles is { Remaining: > 0 } && HasShuttleOn(s, player.Id))
				.Select(s => s.TechTiles.Type)
				.ToList();
		}

		/// <summary>The ship that holds this token; null when none does (a base game, a token of the supply, a token already taken).</summary>
		public static ShipState ShipWithFederationToken(GaiaProjectGame game, FederationTokenType token)
		{
			return game.BoardState.LostFleet?.Ships.FirstOrDefault(s => s.FederationToken == token);
		}

		/// <summary>
		/// The tokens still on the ships the player has a shuttle on, in the ships' order: what LF p.10 adds to the choice of a
		/// player who forms a federation. Empty without ships.
		/// </summary>
		public static IReadOnlyList<FederationTokenType> FederationTokensInReach(GaiaProjectGame game, PlayerInGame player)
		{
			var ships = game.BoardState.LostFleet?.Ships ?? new List<ShipState>();
			return ships
				.Where(s => s.FederationToken.HasValue && HasShuttleOn(s, player.Id))
				.Select(s => s.FederationToken.Value)
				.ToList();
		}

		/// <summary>
		/// The extension, when this advanced tile lies on it and no research area offers the same tile; null otherwise: a base
		/// game, a game stored before the extension, the tile already taken, a tile of the research board. A research area
		/// offers a tile when its AdvancedTileType is that tile and its IsAdvancedTileAvailable is true.
		/// </summary>
		public static ScoringBoardExtension ExtensionHolding(GaiaProjectGame game, AdvancedTechnologyTileType tile)
		{
			var extension = game.BoardState.LostFleet?.Extension;
			if (extension == null || !extension.IsAdvancedTileAvailable || extension.AdvancedTile != tile)
			{
				return null;
			}
			// A research area's tile keeps its own condition, the level (LF p.10): the extension never claims it
			var offeredByAnArea = game.BoardState.ResearchBoard.Tracks.Any(t => t.AdvancedTileType == tile && t.IsAdvancedTileAvailable);
			return offeredByAnArea ? null : extension;
		}

		/// <summary>The spaceships that hold one of the player's Exploration Shuttles.</summary>
		public static int ShipsExploredBy(GaiaProjectGame game, string playerId)
		{
			return game.BoardState.LostFleet?.Ships.Count(s => HasShuttleOn(s, playerId)) ?? 0;
		}

		/// <summary>The number of DeepSpaceSectorsOf. 0 on a map without deep space tiles.</summary>
		public static int DeepSpaceSectorsColonizedBy(GaiaProjectGame game, string playerId)
		{
			return DeepSpaceSectorsOf(game, playerId).Count;
		}

		/// <summary>
		/// The deep space sector tiles (their sector ids) on which the player has colonized a planet: a structure of theirs on a
		/// planet, or their Lost Planet; a Gaiaformer, a satellite or a space station colonizes nothing. Empty on a map without
		/// deep space tiles.
		/// </summary>
		public static IReadOnlyCollection<string> DeepSpaceSectorsOf(GaiaProjectGame game, string playerId)
		{
			return game.BoardState.Map.Hexes
				.Where(h => h.TileKind == TileKind.DeepSpace && h.Buildings.Any(b => b.PlayerId == playerId && Colonizes(b.Type)))
				.Select(h => h.SectorId)
				.Distinct()
				.ToList();
		}

		/// <summary>
		/// Whether a mine in this sector is the player's first there (LF p.14): a space sector not among their colonized sectors,
		/// or a deep space sector tile not among DeepSpaceSectorsOf; never an interspace tile, which is no sector. Read before the
		/// mine is on the board.
		/// </summary>
		public static bool IsANewSectorFor(GaiaProjectGame game, PlayerInGame player, string sectorId)
		{
			// Every space of a tile is of the tile's kind; a map stored before the kinds existed holds space sectors only
			var kind = game.BoardState.Map.Hexes.FirstOrDefault(h => h.SectorId == sectorId)?.TileKind;
			return kind switch
			{
				TileKind.SpaceSector => !player.State.ColonizedSectors.Contains(sectorId),
				TileKind.DeepSpace => !DeepSpaceSectorsOf(game, player.Id).Contains(sectorId),
				_ => false,
			};
		}

		/// <summary>
		/// The asteroids a player has colonized (LF p.15): the asteroid spaces holding a structure of theirs, the Lantids' mine
		/// beside another player's left out, and one more for the asteroid artifact.
		/// </summary>
		public static int AsteroidsColonizedBy(GaiaProjectGame game, PlayerInGame player)
		{
			// The Lantids' mine beside another player's adds no planet type: no asteroid colonized either (the author's call 3)
			var onTheBoard = game.BoardState.Map.Hexes.Count(h =>
				h.PlanetType == PlanetType.Asteroids
				&& h.Buildings.Any(b => b.PlayerId == player.Id && Colonizes(b.Type))
				&& !BuildingUtils.IsLantidsMineOnAnotherPlayersPlanet(player, h));
			var artifacts = player.State.Artifacts?.Count(a => ArtifactRules.PlanetOf(a) == PlanetType.Asteroids) ?? 0;
			return onTheBoard + artifacts;
		}

		/// <summary>
		/// The spaces from the player's planetary institute to the farther of their academies (LF p.15); 0 without the institute
		/// or without an academy.
		/// </summary>
		public static int InstituteToAcademyDistance(GaiaProjectGame game, string playerId)
		{
			var hexes = game.BoardState.Map.Hexes;
			var institute = hexes.FirstOrDefault(h => h.Buildings.Any(b => b.PlayerId == playerId && b.Type == BuildingType.PlanetaryInstitute));
			var academies = hexes
				.Where(h => h.Buildings.Any(b => b.PlayerId == playerId && b.Type is BuildingType.AcademyLeft or BuildingType.AcademyRight))
				.ToList();
			if (institute == null || academies.Count == 0)
			{
				return 0;
			}
			return academies.Max(a => MapService.Distance(institute, a));
		}

		private static bool Colonizes(BuildingType type)
		{
			return type is not (BuildingType.Gaiaformer or BuildingType.Satellite or BuildingType.IvitsSpaceStation);
		}

		/// <summary>
		/// Null when the player meets what the extension's side asks in place of the research level (LF p.10): at least 25 VP,
		/// or a shuttle on 3 different spaceships; otherwise the refusal's text.
		/// </summary>
		public static string WhyNotTheExtensionsTile(ScoringBoardExtension extension, GaiaProjectGame game, PlayerInGame player)
		{
			if (extension.Side == ExtensionSide.Shuttles)
			{
				var ships = ShipsExploredBy(game, player.Id);
				return ships >= ShipsForTheExtensionsTile
					? null
					: $"You need an Exploration Shuttle on {ShipsForTheExtensionsTile} different spaceships to take the advanced tile of the scoring board extension: you have {ships}.";
			}
			// The VP are a threshold, not a cost: none are spent (the author's call 1)
			var points = player.State.Points;
			return points >= PointsForTheExtensionsTile
				? null
				: $"You need at least {PointsForTheExtensionsTile} VP to take the advanced tile of the scoring board extension: you have {points}.";
		}

		/// <summary>The ship's name in a sentence, as the rulebook writes it: "Twilight", "Rebellion", "T F Mars", "Eclipse".</summary>
		public static string Name(Spaceship ship)
		{
			return ship == Spaceship.TFMars ? "T F Mars" : ship.ToString();
		}

		/// <summary>The free shuttle space with the lowest number, where the next shuttle goes (LF p.9); 0 when the ship is full.</summary>
		public static int LowestFreeSpace(ShipState ship)
		{
			return Enumerable.Range(1, ShuttleSpaces).FirstOrDefault(space => ship.Shuttles.All(s => s.Space != space));
		}

		/// <summary>
		/// What a faction's Exploration board asks for a shuttle (LF p.9): 5 VP; the Bal T'aks 7 VP; the Taklons 5 VP and
		/// their brainstone to the Gaia area; the Nevlas and the Itars 5 VP and 1 power token.
		/// </summary>
		public static ExplorationCost ExplorationCost(Race race)
		{
			return race switch
			{
				Race.BalTaks => new ExplorationCost(7, false, 0),
				Race.Taklons => new ExplorationCost(5, true, 0),
				Race.Nevlas or Race.Itars => new ExplorationCost(5, false, 1),
				_ => new ExplorationCost(5, false, 0),
			};
		}

		/// <summary>The cost as the website shows it: "5 VP", "7 VP", "5 VP and the brainstone to the Gaia area", "5 VP and 1 power token".</summary>
		public static string Describe(ExplorationCost cost)
		{
			var points = $"{cost.Points} VP";
			if (cost.BrainstoneToGaiaArea)
			{
				return $"{points} and the brainstone to the Gaia area";
			}
			return cost.PowerTokensDiscarded > 0 ? $"{points} and {cost.PowerTokensDiscarded} power token" : points;
		}

		/// <summary>The power charged by a shuttle arriving on a space: 0, 2, 2, 3 for the spaces 1 to 4 (the same on every ship).</summary>
		public static int PowerOfSpace(int space)
		{
			return space switch
			{
				1 => 0,
				2 => 2,
				3 => 2,
				4 => 3,
				_ => throw new System.ArgumentOutOfRangeException(nameof(space), space, "A ship has the shuttle spaces 1 to 4"),
			};
		}
	}

	/// <summary>The cost of an Exploration Shuttle on a faction's Exploration board (LF p.9).</summary>
	public record ExplorationCost(int Points, bool BrainstoneToGaiaArea, int PowerTokensDiscarded);
}
