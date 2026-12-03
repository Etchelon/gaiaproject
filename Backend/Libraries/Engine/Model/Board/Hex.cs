using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Board
{
	public class Hex
	{
		public string Id => $"{SectorId}-{Index}";
		public string SectorId { get; set; }
		public int SectorNumber { get; set; }
		public int SectorRotation { get; set; }
		public short Index { get; set; }
		public int Row { get; set; }
		public int Column { get; set; }
		public PlanetType? PlanetType { get; set; }
		public bool? WasGaiaformed { get; set; }
		public List<Building> Buildings { get; set; }

		/// <summary>Not written for a space sector, so that a base game is stored as before the Lost Fleet.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
		public TileKind TileKind { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public Spaceship? Spaceship { get; set; }

		/// <summary>Empty space: no planet and no ship. Computed, never stored.</summary>
		[JsonIgnore]
		public bool IsSpace => !PlanetType.HasValue && Spaceship == null;

		public PlanetType? ActualPlanetType => PlanetType == Enums.PlanetType.Gaia ||
											   PlanetType == Enums.PlanetType.Transdim && (WasGaiaformed ?? false)
			? Enums.PlanetType.Gaia
			: PlanetType;

		/// <summary>
		/// The tile of this hex as a log line names it: a space sector by its place on the board, as before the Lost Fleet;
		/// a deep space tile by the number printed on it, without the side; an interspace tile by its kind alone.
		/// </summary>
		public string TileWords() => TileKind switch
		{
			TileKind.DeepSpace => $"deep space sector {SectorId[..^1]}",
			TileKind.Interspace => "an interspace tile",
			_ => $"sector {SectorNumber + 1}",
		};

		public static Hex Create(string sectorId, int sectorNumber, int sectorRotation, short index, int row, int column, PlanetType? planetType, TileKind tileKind = TileKind.SpaceSector, Spaceship? spaceship = null)
		{
			return new Hex
			{
				SectorId = sectorId,
				SectorNumber = sectorNumber,
				SectorRotation = sectorRotation,
				Index = index,
				Row = row,
				Column = column,
				PlanetType = planetType,
				TileKind = tileKind,
				Spaceship = spaceship,
				Buildings = new List<Building>()
			};
		}

		public Hex Clone()
		{
			return new Hex
			{
				SectorId = SectorId,
				SectorNumber = SectorNumber,
				SectorRotation = SectorRotation,
				Index = Index,
				Row = Row,
				Column = Column,
				PlanetType = PlanetType,
				WasGaiaformed = WasGaiaformed,
				TileKind = TileKind,
				Spaceship = Spaceship,
				Buildings = Buildings.Select(b => b.Clone()).ToList()
			};
		}
	}
}
