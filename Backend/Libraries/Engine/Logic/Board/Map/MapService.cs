using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using GaiaProject.Common.Extensions;
using GaiaProject.Common.Utils;
using GaiaProject.Engine.Commands;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;

namespace GaiaProject.Engine.Logic.Board.Map
{
	public class MapService
	{
		#region Data Model

		public class ElementPosition
		{
			public int Row { get; set; }
			public int Column { get; set; }
		}

		public class SectorData
		{
			public class PlanetInSector
			{
				public short HexIndex { get; set; }
				public PlanetType PlanetType { get; set; }
			}

			public string Id { get; set; }
			public List<PlanetInSector> Planets { get; set; }
		}

		/// <summary>The tiles that fill the holes round the centre sector of a Lost Fleet board.</summary>
		public class InterspaceData
		{
			/// <summary>Names of Spaceship members: the file's reader does not turn names into enums.</summary>
			public List<string> Ships { get; set; }
			public int Asteroids { get; set; }
			public int Protoplanets { get; set; }
			public int Empty { get; set; }
		}

		public class MapShapeData
		{
			public MapShape ShapeId { get; set; }
			public List<string> UsedSectors { get; set; }
			public List<ElementPosition> SectorPositions { get; set; }
			/// <summary>The number of the sector in the middle of the board, where the Automa measures from.</summary>
			public int? CentreSector { get; set; }
			/// <summary>The sectors that may lie in the centre; null when any may.</summary>
			public List<string> CentreCandidates { get; set; }
			/// <summary>How many of the CentreCandidates lie in the centre, on the positions 0 and 1 (2 with 4 players, LF p.5).</summary>
			public int CentreSectorCount { get; set; } = 1;
			/// <summary>One interspace space each, clockwise round the board from the top.</summary>
			public List<ElementPosition> Holes { get; set; }
			/// <summary>Three spaces each, in clockwise order, clockwise round the outer edge from the top.</summary>
			public List<List<ElementPosition>> Notches { get; set; }
			public List<string> DeepSpaceTiles { get; set; }
			public InterspaceData Interspace { get; set; }
			/// <summary>The smallest distance between two spaceship tiles: 5 with 1 or 2 players (LF p.4), 4 with 3 or 4 ("not within 3 spaces", LF p.4-5).</summary>
			public int MinimumShipDistance { get; set; }
		}

		public class MapData
		{
			public List<ElementPosition> HexPositions { get; set; }
			public List<SectorData> Sectors { get; set; }
			public List<MapShapeData> MapShapes { get; set; }
			/// <summary>Each side of a deep space tile ("11a"), its planets by tile hex.</summary>
			public List<SectorData> DeepSpaceFaces { get; set; }
		}

		#endregion

		public const int RangeBoostFromQic = 2;
		public const int MaxRotationSteps = 6;
		public const short RowsInSector = 9;
		public const short ColumnsInSector = 5;
		private readonly Dictionary<int, List<int>> _rotationOffsetsHalfSequences = new Dictionary<int, List<int>>{
			{ 0, new List<int> { 0, 0, 0, 0, 0, 0, 0, 0, 0 } },
			{ 1, new List<int> { 5, 1, 8, -3, 3, 10, -2, 5, -7 } },
			{ 2, new List<int> { 15, 9, 15, 2, 8, 13, 1, 7, -6 } },
			{ 3, new List<int> { 18, 16, 14, 12, 10, 8, 6, 4, 2 } },
			{ 4, new List<int> { 13, 15, 6, 15, 7, -2, 8, -1, 9 } },
			{ 5, new List<int> { 3, 7, -1, 10, 2, -5, 5, -3, 8 } }
		};

		private readonly int _nPlayers;
		private readonly bool _isIntroductoryGame;
		private readonly MapShapeData _mapShapeData;
		private static readonly JsonSerializerOptions MapDataJson = new() { PropertyNameCaseInsensitive = true };
		private readonly MapData _mapData;
		public Model.Board.Map Map { get; private set; }

		private MapService()
		{
			_mapData = LoadMapData();
		}

		private static MapData LoadMapData()
		{
			var executablePath = Common.Filesystem.Utils.GetExecutingDirectoryName();
			var path = Path.Combine(executablePath, "Logic/Board/Map/MapData.json");
			var mapDataFile = File.ReadAllText(path, Encoding.UTF8);
			return JsonSerializer.Deserialize<MapData>(mapDataFile, MapDataJson);
		}

		/// <summary>The SectorNumber of the sector in the middle of a board of this shape.</summary>
		public static int CentreSectorOf(MapShape shape)
		{
			var shapeData = LoadMapData().MapShapes.FirstOrDefault(s => s.ShapeId == shape);
			return shapeData?.CentreSector ?? throw new InvalidOperationException($"The map shape {shape} has no centre sector.");
		}

		/// <summary>A new map: the dictated one when there is one, otherwise drawn at random.</summary>
		/// <param name="atLeastSixAsteroids">The final scoring tile for the most asteroids is in play: a drawn Lost Fleet board
		/// holds at least 6 asteroids (LF p.4). A dictated map is laid as named.</param>
		public MapService(int nPlayers, MapShape mapShape, DictatedMap dictatedMap = null, bool atLeastSixAsteroids = false) : this(mapShape)
		{
			_nPlayers = nPlayers;
			_isIntroductoryGame = mapShape == MapShape.IntroductoryGame2P || mapShape == MapShape.IntroductoryGame34P;
			if (dictatedMap != null)
			{
				CreateDictatedMap(dictatedMap);
			}
			else
			{
				CreateMap(atLeastSixAsteroids);
			}
		}

		private MapService(MapShape mapShape) : this()
		{
			_mapShapeData = _mapData.MapShapes.First(s => s.ShapeId == mapShape);
		}

		/// <summary>
		/// The standard planet type that the sectors of a dictated map put on two neighbouring spaces, null when they put
		/// none: a dictated map is never repaired, so the setup's validator refuses it beforehand.
		/// </summary>
		public static PlanetType? FindTwinPlanets(MapShape mapShape, DictatedMap dictatedMap)
		{
			var service = new MapService(mapShape);
			service.AssembleDictatedSectors(dictatedMap);
			return service.FirstTwinPlanets();
		}

		/// <summary>The asteroids a dictated map lays: those of its deep space faces and of its interspace tiles.</summary>
		public static int AsteroidsOf(MapShape mapShape, DictatedMap dictatedMap)
		{
			var service = new MapService(mapShape);
			return LostFleetMapBuilder.AsteroidsOf(service._mapData.DeepSpaceFaces, dictatedMap);
		}

		/// <summary>The pieces of a board of this shape, as MapData.json holds them.</summary>
		public static MapShapeData ShapeDataOf(MapShape shape)
		{
			return LoadMapData().MapShapes.First(s => s.ShapeId == shape);
		}

		public MapService(Model.Board.Map map, bool clone = false) : this()
		{
			var nPlayers = map.ActualPlayerCount;
			var mapShape = map.Shape;
			_nPlayers = nPlayers;
			_isIntroductoryGame = mapShape == MapShape.IntroductoryGame2P || mapShape == MapShape.IntroductoryGame34P;
			_mapShapeData = _mapData.MapShapes.First(s => s.ShapeId == mapShape);
			Map = clone ? map.Clone() : map;
		}

		private void CreateMap(bool atLeastSixAsteroids)
		{
			//var sectorData = _mapData.Sectors.Where(s => _mapShapeData.UsedSectors.Contains(s.Id)).ToList();
			var sectorData = _mapShapeData.UsedSectors
				.Select(SectorById)
				.ToList();
		CREATION:
			if (!_isIntroductoryGame)
			{
				sectorData.Shuffle();
				PutACandidateInTheCentre(sectorData);
			}
			AssembleSectors(sectorData, _ => _isIntroductoryGame ? 0 : null);
			var (isValid, invalidHexIds) = FindInvalidHexes();
			var count = 0;
			while (!isValid)
			{
				if (count++ > 10)
				{
					goto CREATION;
				}
				Console.WriteLine($"Map is invalid! Found some adjacent hexes with the same planet. Attempt to fix no. {count}");
				FixInvalidHexes(invalidHexIds);
				(isValid, invalidHexIds) = FindInvalidHexes();
			}
			if (_mapShapeData.Notches != null)
			{
				Map.Hexes.AddRange(LostFleetMapBuilder.CreateHexes(_mapShapeData, _mapData.DeepSpaceFaces, atLeastSixAsteroids: atLeastSixAsteroids));
			}
		}

		/// <summary>The sectors, deep space and interspace tiles as the map names them.</summary>
		private void CreateDictatedMap(DictatedMap dictatedMap)
		{
			AssembleDictatedSectors(dictatedMap);
			var twins = FirstTwinPlanets();
			if (twins.HasValue)
			{
				throw new InvalidOperationException(DictatedSetupValidator.TwinPlanetsReason(twins.Value));
			}
			Map.Hexes.AddRange(LostFleetMapBuilder.CreateHexes(_mapShapeData, _mapData.DeepSpaceFaces, dictatedMap));
		}

		private void AssembleDictatedSectors(DictatedMap dictatedMap)
		{
			AssembleSectors(dictatedMap.Sectors.Select(SectorById).ToList(), sectorNumber => dictatedMap.SectorRotations[sectorNumber]);
		}

		/// <summary>The map of the space sectors, one on each position in order; a null rotation is drawn at random.</summary>
		private void AssembleSectors(List<SectorData> sectorData, Func<int, int?> rotationOf)
		{
			var hexes = sectorData
				.Zip(_mapShapeData.SectorPositions, (sector, position) => (Sector: sector, Position: position))
				.SelectMany((o, sectorNumber) => CreateHexes(o.Sector, o.Position, sectorNumber, rotationOf(sectorNumber)))
				.ToList();
			Map = new Model.Board.Map
			{
				Shape = _mapShapeData.ShapeId,
				ActualPlayerCount = _nPlayers,
				Hexes = hexes
			};
		}

		private SectorData SectorById(string sectorId)
		{
			return _mapData.Sectors.First(s => s.Id == sectorId);
		}

		private PlanetType? FirstTwinPlanets()
		{
			var (isValid, invalidHexIds) = FindInvalidHexes();
			return isValid ? null : GetHex(invalidHexIds[0]).PlanetType;
		}

		/// <summary>
		/// LF p.4: one of the candidates, drawn at random, lies in the centre; LF p.5: with 4 players two of them, side by
		/// side on the positions 0 and 1. The list is shuffled already, so its first candidates are a random choice in a
		/// random order, and the other sectors stay in random order.
		/// </summary>
		private void PutACandidateInTheCentre(List<SectorData> sectorData)
		{
			if (_mapShapeData.CentreCandidates == null)
			{
				return;
			}
			var centres = sectorData.Where(s => _mapShapeData.CentreCandidates.Contains(s.Id)).Take(_mapShapeData.CentreSectorCount).ToList();
			sectorData.RemoveAll(centres.Contains);
			sectorData.InsertRange(0, centres);
		}

		/// <summary>
		/// Two neighbouring planets of the same standard type, on space sectors only: the planets of deep space and
		/// interspace tiles are not standard, and those tiles are never turned to repair the map.
		/// </summary>
		public (bool isValid, List<string> invalidHexIds) FindInvalidHexes()
		{
			foreach (var hex in Map.Hexes.Where(h => h.TileKind == TileKind.SpaceSector))
			{
				var adjacentHexes = FindHexesWithin1(hex.Row, hex.Column);
				if (!hex.PlanetType.HasValue || hex.PlanetType == PlanetType.Gaia || hex.PlanetType == PlanetType.Transdim)
				{
					continue;
				}
				var withSameBasePlanet = adjacentHexes
					.Where(h => h.TileKind == TileKind.SpaceSector && h.PlanetType.HasValue && h.PlanetType == hex.PlanetType)
					.Select(h => h.Id)
					.ToList();
				if (withSameBasePlanet.Any())
				{
					return (false, new List<string> { hex.Id }.Concat(withSameBasePlanet).ToList());
				}
			}
			return (true, null);
		}

		private void FixInvalidHexes(IEnumerable<string> invalidHexIds)
		{
			var sectorsWithRotation = invalidHexIds
				.Select(hexId => Map.Hexes.First(h => h.Id == hexId))
				.Select(hex => new { hex.SectorId, hex.SectorRotation })
				.DistinctBy(hex => hex.SectorId)
				.ToList();
			Debug.Assert(1 < sectorsWithRotation.Count && sectorsWithRotation.Count <= 3, "Conflicting sectors must be 2 or 3!");
			bool clockwise = true;
			foreach (var sector in sectorsWithRotation.Skip(1))
			{
				RotateSector(sector.SectorId, 1, clockwise);
				clockwise = !clockwise;
			}
		}

		public void RotateSector(string sectorId, int steps, bool clockwise)
		{
			var firstHexInSector = Map.Hexes
				.Where(h => h.SectorId == sectorId)
				.MinBy(h => h.Index);
			if (firstHexInSector.TileKind != TileKind.SpaceSector)
			{
				throw new InvalidOperationException("Only space sectors can be rotated.");
			}
			var sectorNumber = firstHexInSector.SectorNumber;
			var currentRotation = firstHexInSector.SectorRotation;
			var newRotationTmp = (currentRotation + (clockwise ? -1 : 1) * steps) % MaxRotationSteps;
			var newRotation = newRotationTmp >= 0 ? newRotationTmp : MaxRotationSteps + newRotationTmp;
			var sectorData = _mapData.Sectors.First(s => s.Id == sectorId);
			var sectorPosition = _mapShapeData.SectorPositions[sectorNumber];
			var newHexes = CreateHexes(sectorData, sectorPosition, sectorNumber, newRotation);
			Map.Hexes = Map.Hexes.Where(h => h.SectorId != sectorId).Concat(newHexes).OrderBy(h => h.SectorId).ToList();
		}

		/// <summary>
		/// This method returns a list of all hexes that, together with the specified one,
		/// form a cluster of constructions of the same player. This is only needed when expanding federations
		/// so, if the player is Ivits, the cluster shall include space stations
		/// </summary>
		/// <param name="hex"></param>
		/// <param name="playerId"></param>
		/// <returns></returns>
		/// <param name="excludedHexIds">Hexes the cluster does not enter, nor go beyond</param>
		public List<Hex> GetBuildingCluster(Hex hex, string playerId, ISet<string> excludedHexIds = null)
		{
			if (!hex.Buildings.Any(b => b.PlayerId == playerId))
			{
				return new List<Hex>();
			}
			var cluster = new List<Hex> { hex };
			var adjacentBuildings = GetAdjacentHexes(hex)
				.WithPlayer(playerId)
				.WithFederatableBuildings()
				.Where(h => excludedHexIds?.Contains(h.Id) != true)
				.ToArray();
			while (adjacentBuildings.Any())
			{
				cluster.AddRange(adjacentBuildings);
				adjacentBuildings = adjacentBuildings
					.SelectMany(h => GetAdjacentHexes(h))
					.Where(h => cluster.All(hc => hc.Id != h.Id) && excludedHexIds?.Contains(h.Id) != true)
					.WithPlayer(playerId)
					.WithFederatableBuildings()
					.DistinctBy(h => h.Id)
					.ToArray();
			}
			return cluster;
		}

		public List<Hex> GetBuildingCluster(string hexId, string playerId)
		{
			var hex = GetHex(hexId);
			return GetBuildingCluster(hex, playerId);
		}

		public List<Hex> GetAdjacentHexes(string hexId)
		{
			var hex = GetHex(hexId);
			return FindHexesWithin1(hex.Row, hex.Column);
		}

		public List<Hex> GetAdjacentHexes(Hex hex)
		{
			return FindHexesWithin1(hex.Row, hex.Column);
		}

		public Hex GetHex(string id)
		{
			return Map.Hexes.Single(h => h.Id == id);
		}

		public Building[] GetBuildingsWithinDistance(Hex targetHex, int distance)
		{
			var surroundingHexes = FindHexesWithinDistance(targetHex, distance);
			return surroundingHexes
				.Concat(new List<Hex> { targetHex })
				.Where(h => h.PlanetType.HasValue)
				.SelectMany(h => h.Buildings)
				.ToArray();
		}

		public List<Hex> GetColonizableHexesOfType(PlanetType type)
		{
			return Map.Hexes
				.OfType(type)
				.Colonizable()
				.ToList();
		}

		public List<Hex> GetPlayersHexes(string playerId, bool includeWithGaiaformer = false, bool includeWithLantidsMine = true)
		{
			var ret = Map.Hexes.WithPlayer(playerId);
			if (!includeWithGaiaformer)
			{
				ret = ret.Except(Map.Hexes.WithPlayer(playerId).WithGaiaformer());
			}
			if (!includeWithLantidsMine)
			{
				ret = ret.Except(Map.Hexes.WithPlayer(playerId).WithLantidsMine());
			}
			return ret.ToList();
		}

		public List<(Hex hex, int requiredQics)> GetHexesColonizableBy(PlayerInGame player)
		{
			var availableQics = player.State.Resources.Qic;
			var isLantids = player.RaceId == Race.Lantids;
			var playersRange = player.State.NavigationRange;
			var allPlayerHexes = GetPlayersHexes(player.Id, true);
			var playerHexesWithNewGaiaformer = allPlayerHexes.WithGaiaformer().Gaiaformed(false).ToArray();
			var playerHexesWithGaiaformer = allPlayerHexes.WithGaiaformer().Gaiaformed(true).ToArray();
			var playerHexesWithStructure = allPlayerHexes
				.Except(playerHexesWithNewGaiaformer)
				.Except(playerHexesWithGaiaformer)
				// RB p.11, p.20: an own satellite is no starting point for range, a space station is even beside satellites
				.Where(h => h.Buildings.Any(b => b.PlayerId == player.Id && b.Type != BuildingType.Satellite))
				.ToArray();
			var hexesInRangeWithoutBoost = playerHexesWithStructure
				.SelectMany(h => FindHexesWithinDistance(h, playersRange))
				.Colonizable(isLantids)
				.ExceptBy(playerHexesWithStructure.Select(h => h.Id), h => h.Id)
				.Concat(playerHexesWithGaiaformer)
				.DistinctBy(h => h.Id)
				.ToList();

			var ret = hexesInRangeWithoutBoost.Select(hex => (hex, 0)).ToList();
			var rangeBoost = 0;
			while (availableQics > 0)
			{
				rangeBoost += RangeBoostFromQic;
				var actualRange = playersRange + rangeBoost;
				--availableQics;
				var additionalHexes = playerHexesWithStructure
					.SelectMany(h => FindHexesWithinDistance(h, actualRange))
					.Colonizable(isLantids)
					.ExceptBy(playerHexesWithStructure.Select(h => h.Id), h => h.Id)
					.DistinctBy(h => h.Id)
					.ToList();
				ret.AddRange(
					additionalHexes
						.Where(h => !ret.Exists(o => o.hex.Id == h.Id))
						.Select(h => (h, rangeBoost / RangeBoostFromQic))
				);
			}
			return ret;
		}

		public List<(Hex hex, int requiredQics)> GetHexesReachableBy(PlayerInGame player)
		{
			var availableQics = player.State.Resources.Qic;
			var playerHexes = GetPlayersHexes(player.Id);
			// RB p.11: range is counted from the player's planets; a satellite, standing in empty space, is no starting point.
			// A space station is one (RB p.20), even on a space holding satellites
			var startingHexes = playerHexes
				.Where(h => h.Buildings.Any(b => b.PlayerId == player.Id && b.Type != BuildingType.Satellite))
				.ToList();
			var playersRange = player.State.NavigationRange;
			var hexesReachableWithoutBoost = startingHexes
				.SelectMany(h => FindHexesWithinDistance(h, playersRange))
				.ExceptBy(playerHexes.Select(h => h.Id), h => h.Id)
				.DistinctBy(h => h.Id)
				.ToList();

			var ret = hexesReachableWithoutBoost.Select(h => (h, 0)).ToList();
			var rangeBoost = 0;
			while (availableQics > 0)
			{
				rangeBoost += RangeBoostFromQic;
				var actualRange = playersRange + rangeBoost;
				--availableQics;
				var additionalHexes = startingHexes
					.SelectMany(h => FindHexesWithinDistance(h, actualRange))
					.ExceptBy(playerHexes.Select(h => h.Id), h => h.Id)
					.DistinctBy(h => h.Id)
					.ToList();
				ret.AddRange(
					additionalHexes
						.Where(h => !ret.Exists(o => o.h.Id == h.Id))
						.Select(h => (h, rangeBoost / RangeBoostFromQic))
				);
			}
			return ret;
		}

		/// <summary>The number of spaces from one space to another, as range counts them: 1 for neighbours.</summary>
		public static int Distance(Hex a, Hex b)
		{
			return Distance(a.Row, a.Column, b.Row, b.Column);
		}

		/// <summary>The number of spaces between two places of the grid, as range counts them: 1 for neighbours.</summary>
		public static int Distance(int rowA, int columnA, int rowB, int columnB)
		{
			// The measure FindHexesWithinDistance bounds: a column apart is one space, two rows apart in one column too
			var dColumn = Math.Abs(columnA - columnB);
			var dRow = Math.Abs(rowA - rowB);
			return Math.Max(dColumn, (dRow + dColumn) / 2);
		}

		public List<Hex> FindHexesWithinDistance(Hex hex, int distance, bool skipSelf = true)
		{
			if (distance < 0)
			{
				throw new ArgumentOutOfRangeException("Distance cannot be negative.");
			}
			if (distance == 0)
			{
				return new List<Hex>();
			}

			return Map.Hexes
				.Where(h => (!skipSelf || h.Id != hex.Id)
					&& Math.Abs(h.Column - hex.Column) <= distance
					&& Math.Abs(h.Row - hex.Row) + Math.Abs(h.Column - hex.Column) <= 2 * distance
				)
				.ToList();
		}

		public List<Hex> FindHexesWithinDistance(int row, int column, int distance)
		{
			return FindHexesWithinDistance(GetHexAt(row, column), distance);
		}

		private List<Hex> FindHexesWithin1(int row, int column)
		{
			return FindHexesWithinDistance(row, column, 1);
		}

		public Hex GetHexAt(int row, int column)
		{
			return Map.Hexes.SingleOrDefault(h => h.Row == row && h.Column == column);
		}

		private Hex[] CreateHexes(SectorData sector, ElementPosition sectorPosition, int sectorNumber, int? rotation = null)
		{
			var hexPositions = _mapData.HexPositions;
			var sectorRotation = rotation ?? ThreadSafeRandom.ThisThreadsRandom.Next(0, MaxRotationSteps);
			var rotatedIndexes = GetRotatedHexIndexes(sectorRotation);
			short hexIndex = 0;
			var ret = hexPositions.Select(hp =>
			{
				// e.g.: At hex #0, we must place the planet which usually is in the hex that, when rotated, goes to 0
				var reverseRotatedIndex = rotatedIndexes[hexIndex];
				//var reverseRotatedIndex = rotatedIndexes.IndexOf(hexIndex);
				var planetData = sector.Planets.FirstOrDefault(p => p.HexIndex == reverseRotatedIndex);
				var planetType = planetData?.PlanetType;
				return Hex.Create(
					sector.Id, sectorNumber, sectorRotation,
					hexIndex++,
					(sectorPosition.Row + hp.Row),
					(sectorPosition.Column + hp.Column),
					planetType
				);
			})
			.ToArray();
			return ret;
		}

		/** Get the indexes of hexes given a certain rotation.
			Such indexes describe which hex ends up in each location (from top left to bottom right).
			Rotation is measured counter-clockwise and in n. of 60° steps,
			so e.g. 2 means 120° counter-clockwise
		*/
		private List<int> GetRotatedHexIndexes(int rotationSteps)
		{
			var actualSequence = _rotationOffsetsHalfSequences[rotationSteps % MaxRotationSteps];
			const int halfSequenceLength = 9;   // Middle point
			const int wholeSequenceLength = 19; // A sector has 19 hexes
			var rotatedIndexes = new List<int>();
			for (var i = 0; i < wholeSequenceLength; ++i)
			{
				if (i < halfSequenceLength)
				{
					rotatedIndexes.Add(i + actualSequence[i]);
					continue;
				}
				else if (i == halfSequenceLength)
				{
					rotatedIndexes.Add(halfSequenceLength);
				}
				else
				{
					var reverseI = 2 * halfSequenceLength - i;
					rotatedIndexes.Add(i - actualSequence[reverseI]);
				}
			}
			return rotatedIndexes;
		}

		public bool IsInRangeOfOtherPlayers(Hex hex, string playerId, int range)
		{
			var hexesWithOtherPlayersBuildings = FindHexesWithinDistance(hex, range, false).WithPlayersOtherThan(playerId);
			return hexesWithOtherPlayersBuildings
				.Except(hexesWithOtherPlayersBuildings.WithBuildingType(BuildingType.IvitsSpaceStation))
				.Except(hexesWithOtherPlayersBuildings.WithBuildingType(BuildingType.Satellite))
				.Any();
		}
	}
}
