using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Common.Extensions;
using GaiaProject.Common.Utils;
using GaiaProject.Engine.Commands;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Board;

namespace GaiaProject.Engine.Logic.Board.Map
{
	/// <summary>
	/// The tiles the Lost Fleet lays round the space sectors (LF p.4, p.11): a deep space tile in each notch of the outer
	/// edge and an interspace tile in each hole round the centre sector.
	/// </summary>
	internal static class LostFleetMapBuilder
	{
		internal const int DeepSpaceTurns = 3;
		internal static readonly string[] Sides = { "a", "b" };
		/// <summary>The name a dictated map gives a hole with no ship and no planet.</summary>
		internal const string EmptyInterspace = "Empty";
		/// <summary>The asteroids a board needs when the final scoring tile for the most asteroids is in play (LF p.4).</summary>
		internal const int MinimumAsteroids = 6;
		/// <summary>The deep space tile turned over when a board holds fewer asteroids than that (LF p.4).</summary>
		internal const string TileTurnedForAsteroids = "16";

		/// <summary>The tiles of a dictated map as it names them, or drawn at random without one.</summary>
		/// <param name="atLeastSixAsteroids">The final scoring tile for the most asteroids is in play (LF p.4): a drawn board
		/// with fewer than 6 asteroids has its tile 16 turned to its other side, in its place and its turn. A dictated map is
		/// never turned.</param>
		public static List<Hex> CreateHexes(MapService.MapShapeData shape, IReadOnlyCollection<MapService.SectorData> faces, DictatedMap dictated = null, bool atLeastSixAsteroids = false)
		{
			List<(string Face, int Turn)> deepSpace = dictated != null
				? dictated.DeepSpace.Zip(dictated.DeepSpaceTurns, (face, turn) => (face, turn)).ToList()
				: DrawDeepSpace(shape);
			EnsureTheSetFillsTheHoles(shape);
			var interspace = dictated != null
				? dictated.Interspace.Select(InterspaceTile).ToList()
				: DrawInterspace(shape);
			if (dictated == null && atLeastSixAsteroids && Asteroids(faces, deepSpace.Select(t => t.Face), interspace.Select(t => t.Planet)) < MinimumAsteroids)
			{
				deepSpace = deepSpace.Select(t => t.Face[..^1] == TileTurnedForAsteroids ? (OtherSide(t.Face), t.Turn) : t).ToList();
			}
			return DeepSpaceHexes(shape, faces, deepSpace).Concat(InterspaceHexes(shape, interspace)).ToList();
		}

		/// <summary>The asteroids a dictated map lays: those of its deep space faces and of its interspace tiles.</summary>
		internal static int AsteroidsOf(IReadOnlyCollection<MapService.SectorData> faces, DictatedMap dictated)
		{
			return Asteroids(faces, dictated.DeepSpace, dictated.Interspace.Select(name => InterspaceTile(name).Planet));
		}

		private static int Asteroids(IReadOnlyCollection<MapService.SectorData> faces, IEnumerable<string> deepSpace, IEnumerable<PlanetType?> interspace)
		{
			var onDeepSpace = deepSpace.Sum(id => faces.Single(f => f.Id == id).Planets.Count(p => p.PlanetType == PlanetType.Asteroids));
			return onDeepSpace + interspace.Count(p => p == PlanetType.Asteroids);
		}

		/// <summary>The face on the other side of a deep space tile: "16a" for "16b" and the other way round.</summary>
		private static string OtherSide(string face)
		{
			return face[..^1] + Sides.Single(s => s != face[^1..]);
		}

		/// <summary>
		/// The number of the tile in notch n (from 1): space sectors are numbered from 0, the deep space tiles follow them.
		/// </summary>
		private static int DeepSpaceNumber(MapService.MapShapeData shape, int notch) => shape.SectorPositions.Count - 1 + notch;

		/// <summary>The number of the tile in hole h (from 1): the interspace tiles follow the deep space tiles.</summary>
		private static int InterspaceNumber(MapService.MapShapeData shape, int hole) => shape.SectorPositions.Count - 1 + shape.Notches.Count + hole;

		/// <summary>
		/// A shape whose interspace set does not fill its holes would leave a hole bare or a tile without a hole. The number
		/// of ships is not checked: the 3- and 4-player sets place ships differently.
		/// </summary>
		private static void EnsureTheSetFillsTheHoles(MapService.MapShapeData shape)
		{
			var set = shape.Interspace;
			var tiles = set.Ships.Count + set.Asteroids + set.Protoplanets + set.Empty;
			if (tiles != shape.Holes.Count)
			{
				throw new InvalidOperationException($"The interspace set of the map shape {shape.ShapeId} holds {tiles} tiles for {shape.Holes.Count} holes.");
			}
		}

		/// <summary>One tile per notch at random, each on a random side and in a random turn.</summary>
		private static List<(string Face, int Turn)> DrawDeepSpace(MapService.MapShapeData shape)
		{
			var random = ThreadSafeRandom.ThisThreadsRandom;
			var tiles = shape.DeepSpaceTiles.ToList();
			tiles.Shuffle();
			return tiles
				.Take(shape.Notches.Count)
				.Select(tile => (tile + Sides[random.Next(Sides.Length)], random.Next(DeepSpaceTurns)))
				.ToList();
		}

		/// <summary>
		/// The ships on every second hole (the odd ones or the even ones, at random) in a random order, the other tiles at
		/// random on the holes between them: LF p.4 has ships and other tiles alternate round the ring.
		/// </summary>
		private static List<(Spaceship? Ship, PlanetType? Planet)> DrawInterspace(MapService.MapShapeData shape)
		{
			var random = ThreadSafeRandom.ThisThreadsRandom;
			var interspace = shape.Interspace;
			var ships = interspace.Ships.Select(Enum.Parse<Spaceship>).ToList();
			ships.Shuffle();
			var others = Enumerable.Repeat<PlanetType?>(PlanetType.Asteroids, interspace.Asteroids)
				.Concat(Enumerable.Repeat<PlanetType?>(PlanetType.Protoplanet, interspace.Protoplanets))
				.Concat(Enumerable.Repeat<PlanetType?>(null, interspace.Empty))
				.ToList();
			others.Shuffle();
			var shipQueue = new Queue<Spaceship>(ships);
			var otherQueue = new Queue<PlanetType?>(others);
			var shipParity = random.Next(2);
			return shape.Holes
				.Select((_, h) => h % 2 == shipParity
					? ((Spaceship?)shipQueue.Dequeue(), (PlanetType?)null)
					: (null, otherQueue.Dequeue()))
				.ToList();
		}

		/// <summary>A dictated interspace tile by its name: a ship, a planet or, for "Empty", nothing.</summary>
		private static (Spaceship? Ship, PlanetType? Planet) InterspaceTile(string name)
		{
			if (name == EmptyInterspace)
			{
				return (null, null);
			}
			return Enum.TryParse<Spaceship>(name, out var ship)
				? (ship, null)
				: (null, Enum.Parse<PlanetType>(name));
		}

		private static List<Hex> DeepSpaceHexes(MapService.MapShapeData shape, IReadOnlyCollection<MapService.SectorData> faces, List<(string Face, int Turn)> tiles)
		{
			var hexes = new List<Hex>();
			for (var n = 0; n < shape.Notches.Count; n++)
			{
				var (faceId, turn) = tiles[n];
				var face = faces.Single(f => f.Id == faceId);
				var notch = shape.Notches[n];
				for (short index = 0; index < notch.Count; index++)
				{
					// Tile hex i lies on the notch's hex (i + turn) mod 3, so this hex shows tile hex (index - turn) mod 3
					var tileHex = (index - turn + DeepSpaceTurns) % DeepSpaceTurns;
					var planet = face.Planets.FirstOrDefault(p => p.HexIndex == tileHex)?.PlanetType;
					hexes.Add(Hex.Create(face.Id, DeepSpaceNumber(shape, n + 1), turn, index, notch[index].Row, notch[index].Column, planet, TileKind.DeepSpace));
				}
			}
			return hexes;
		}

		private static List<Hex> InterspaceHexes(MapService.MapShapeData shape, List<(Spaceship? Ship, PlanetType? Planet)> tiles)
		{
			return shape.Holes
				.Select((hole, h) =>
				{
					var number = h + 1;
					return Hex.Create($"I{number}", InterspaceNumber(shape, number), 0, 0, hole.Row, hole.Column, tiles[h].Planet, TileKind.Interspace, tiles[h].Ship);
				})
				.ToList();
		}
	}
}
