using GaiaProject.Core.Model;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;
using GaiaProject.ViewModels.Board;

namespace GaiaProject.Server.Games.Views;

public static partial class GameViews
{
	private static BoardStateViewModel BoardState(BoardState board, GaiaProjectGame game, IReadOnlyDictionary<string, User?> users)
	{
		return new BoardStateViewModel
		{
			Map = board.Map is { } map ? Map(map, game, users) : null,
			ScoringBoard = board.ScoringBoard is { } scoringBoard ? ScoringBoard(scoringBoard, game, users) : null,
			ResearchBoard = board.ResearchBoard is { } researchBoard ? ResearchBoard(researchBoard, game) : null,
			AvailableRoundBoosters = Caught(() => board.RoundBoosters.AvailableRoundBooster.Where(b => !b.IsTaken))
				?.Select(b => RoundBoosterTile(b, game, users))
				.ToList() ?? [],
			AvailableFederations = (board.Federations?.Tokens ?? [])
				.Select(t => new FederationTokenStackViewModel { Type = t.Type, InitialQuantity = t.InitialQuantity, Remaining = t.Remaining })
				.ToList(),
			Ships = board.LostFleet?.Ships
				.Select(ship => new ShipViewModel
				{
					Id = ship.Id,
					Shuttles = ship.Shuttles.Select(s => new ShuttleViewModel { PlayerId = s.PlayerId, Space = s.Space }).ToList(),
					UsedActions = ship.UsedActions is { Count: > 0 } used ? used.OrderBy(space => space).ToList() : null,
					// A ship of a game set up before the pieces holds none: its view stays as it was
					TechTiles = ship.TechTiles is { } pile ? TechnologyTilePile(pile) : null,
					FederationToken = ship.FederationToken,
					// The Twilight's places with their empty ones; none on the other ships and on a Twilight set up before the artifacts
					Artifacts = ship.Artifacts?.ToList(),
				})
				.ToList(),
			// A game set up before the extension has none: its view stays as it was
			Extension = board.LostFleet?.Extension is { } extension
				? new ScoringBoardExtensionViewModel
				{
					Side = extension.Side,
					AdvancedTile = extension.IsAdvancedTileAvailable ? extension.AdvancedTile : null,
				}
				: null,
			// Shown to every viewer: players choose their factions with the board in view (LF p.8). A game stored before
			// the row was laid has none, and its view stays as it was
			TerraformingRow = board.LostFleet?.TerraformingRow?.ToList(),
		};
	}

	/// <summary>Used is never set: always false.</summary>
	private static RoundBoosterTileViewModel RoundBoosterTile(RoundBoosters.RoundBoosterTile tile, GaiaProjectGame game, IReadOnlyDictionary<string, User?> users)
	{
		return new RoundBoosterTileViewModel
		{
			Id = tile.Id,
			IsTaken = tile.IsTaken,
			Player = tile.PlayerId != null ? PlayerInfo(game.Players.Single(p => p.Id == tile.PlayerId), game.ActivePlayerId, users) : null,
		};
	}

	private static MapViewModel Map(Map map, GaiaProjectGame game, IReadOnlyDictionary<string, User?> users)
	{
		return new MapViewModel
		{
			PlayerCount = map.ActualPlayerCount,
			Rows = Caught(() => map.Hexes.Select(hex => hex.Row).Max()),
			Columns = Caught(() => map.Hexes.Select(hex => hex.Column).Max()),
			Shape = map.Shape,
			Sectors = map.Hexes
				.GroupBy(hex => hex.SectorId)
				.Select(g =>
				{
					var firstHex = g.First();
					return new SectorViewModel
					{
						Id = g.Key,
						Number = firstHex.SectorNumber,
						Rotation = firstHex.SectorRotation,
						Row = g.Select(hex => hex.Row).Min(),
						Column = g.Select(hex => hex.Column).Min(),
						Hexes = g.Select(hex => Hex(hex, game, users)).ToList(),
						TileKind = firstHex.TileKind == TileKind.SpaceSector ? null : firstHex.TileKind,
					};
				})
				.ToList(),
		};
	}

	/// <summary>PlanetType is the stored one, not ActualPlanetType.</summary>
	private static HexViewModel Hex(Hex hex, GaiaProjectGame game, IReadOnlyDictionary<string, User?> users)
	{
		return new HexViewModel
		{
			Id = hex.Id,
			Index = hex.Index,
			Row = hex.Row,
			Column = hex.Column,
			PlanetType = hex.PlanetType,
			WasGaiaformed = hex.WasGaiaformed ?? false,
			Building = MainBuilding(hex, game, users),
			LantidsParasiteBuilding = LantidsParasiteBuilding(hex, game, users),
			IvitsSpaceStation = IvitsSpaceStation(hex, game, users),
			Satellites = Satellites(hex, game, users),
			Spaceship = hex.Spaceship,
		};
	}

	private static BuildingViewModel? MainBuilding(Hex hex, GaiaProjectGame game, IReadOnlyDictionary<string, User?> users)
	{
		var buildings = hex.Buildings;
		if (!buildings.Any())
		{
			return null;
		}

		Building? InnerGet()
		{
			switch (hex.ActualPlanetType)
			{
				// Empty space: there could be an ivits Space Station (together with other satellites)
				// Lost Planet: get the satellite
				case null:
					return null;
				case PlanetType.LostPlanet:
					return buildings.Single(b => b.Type == BuildingType.LostPlanet);
				// Transdim planet: get the Gaiaformer, if any
				case PlanetType.Transdim:
					return buildings.SingleOrDefault(b => b.Type == BuildingType.Gaiaformer);
				// Colonizable planet:
				default:
					var constructions = buildings.Where(b => b.Type <= BuildingType.Gaiaformer).ToArray();
					if (!constructions.Any())
					{
						return null;
					}

					if (constructions.Length == 2)
					{
						return constructions.First(b => b.RaceId != Race.Lantids);
					}

					return constructions.First();
			}
		}

		return InnerGet() is { } building ? Building(building, hex, game, users) : null;
	}

	private static BuildingViewModel? LantidsParasiteBuilding(Hex hex, GaiaProjectGame game, IReadOnlyDictionary<string, User?> users)
	{
		var constructions = hex.Buildings.Where(b => b.Type <= BuildingType.AcademyRight).ToArray();
		var parasite = constructions.Length == 2 ? constructions.FirstOrDefault(b => b.RaceId == Race.Lantids) : null;
		return parasite != null ? Building(parasite, hex, game, users) : null;
	}

	private static BuildingViewModel? IvitsSpaceStation(Hex hex, GaiaProjectGame game, IReadOnlyDictionary<string, User?> users)
	{
		if (hex.PlanetType.HasValue || !hex.Buildings.Any())
		{
			return null;
		}
		var spaceStation = hex.Buildings.FirstOrDefault(b => b.Type == BuildingType.IvitsSpaceStation);
		return spaceStation != null ? Building(spaceStation, hex, game, users) : null;
	}

	private static List<BuildingViewModel> Satellites(Hex hex, GaiaProjectGame game, IReadOnlyDictionary<string, User?> users)
	{
		if (hex.PlanetType.HasValue || !hex.Buildings.Any())
		{
			return [];
		}
		return hex.Buildings
			.Where(b => b.Type == BuildingType.Satellite)
			.Select(b => Building(b, hex, game, users))
			.ToList();
	}

	/// <summary>
	/// The username comes from the profile (null without one), not from the name stored in the game; the Automa, which has
	/// no profile, is "Automa".
	/// </summary>
	private static BuildingViewModel Building(Building building, Hex hex, GaiaProjectGame game, IReadOnlyDictionary<string, User?> users)
	{
		var player = game.GetPlayer(building.PlayerId);
		return new BuildingViewModel
		{
			Username = player.IsAutoma ? GaiaProject.Engine.Model.PlayerInGame.AutomaId : Profile(users, building.PlayerId)?.Username,
			RaceId = building.RaceId,
			Type = building.Type,
			PowerValue = building.PowerValue,
			PowerValueInFederation = building.PowerValueInFederation,
			FederationId = player.State.Federations.SingleOrDefault(fed => fed.HexIds.Contains(hex.Id))?.Id,
			ShowFederationMarker = building.ShowFederationMarker,
			PowerRing = NewFactions.HasPowerRing(player, hex.Id),
		};
	}
}
