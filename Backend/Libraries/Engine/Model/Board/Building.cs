using System.Linq;
using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Board
{
	public class Building
	{
		/// <summary>What a Moweyds' power ring adds to the power value of their structure on its planet (LF p.13).</summary>
		public const int PowerRingValue = 2;

		public string Id { get; set; }
		public BuildingType Type { get; set; }
		public string PlayerId { get; set; }
		public Race RaceId { get; set; }
		public string HexId { get; set; }
		public int PowerValue { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
		public bool ShowFederationMarker { get; set; }

		public int PowerValueInFederation => RaceId == Race.Ivits && Type == BuildingType.IvitsSpaceStation
			? PowerValue + 1
			: PowerValue;

		[JsonConstructor]
		private Building() { }

		public static class Factory
		{
			public static Building Create(BuildingType type, PlayerInGame player, string hexId, PlanetType? planetType)
			{
				return new Building
				{
					Id = $"{hexId}_{player.Id}",
					Type = type,
					PlayerId = player.Id,
					RaceId = player.RaceId!.Value,
					HexId = hexId,
					PowerValue = GetActualPowerValue(type, planetType, player, hexId)
				};
			}

			private static int GetActualPowerValue(BuildingType type, PlanetType? planetType, PlayerInGame player, string hexId)
			{
				int value;
				switch (type)
				{
					default:
					case BuildingType.Gaiaformer:
					case BuildingType.Satellite:
					case BuildingType.IvitsSpaceStation:
						return 0;
					case BuildingType.LostPlanet:
						// Returns before the power ring's 2 is added below. That cannot matter today: the Lost Planet is placed on
						// empty space (RB p.22), never on a ringed hex, and a ring put on it later goes through
						// PowerRingPlacedEffect, which adds to the stored value. A change that creates a Lost Planet on a ringed
						// hex must add the ring here
						return 1;
					case BuildingType.Mine:
						value = 1;
						break;
					case BuildingType.TradingStation:
					case BuildingType.ResearchLab:
						value = 2;
						break;
					case BuildingType.PlanetaryInstitute:
					case BuildingType.AcademyLeft:
					case BuildingType.AcademyRight:
						var hasStandardTile = player.State.StandardTechnologyTiles.Any(st => st.Id == StandardTechnologyTileType.PassiveBigBuildingsWorth4Power && !st.CoveredByAdvancedTile);
						value = hasStandardTile ? 4 : 3;
						break;
				}
				var isBescodsWithPlanetaryInstitute = player.RaceId == Race.Bescods && player.State.Buildings.PlanetaryInstitute;
				value += isBescodsWithPlanetaryInstitute && planetType == PlanetType.Titanium ? 1 : 0;
				// The Moweyds' ring lies on the planet, under the structure (LF p.13), so a structure built on a ringed planet,
				// an upgrade included, is worth 2 more
				return value + (player.State.HasPowerRing(hexId) ? PowerRingValue : 0);
			}
		}

		public Building Clone()
		{
			return new Building
			{
				Id = Id,
				Type = Type,
				PlayerId = PlayerId,
				RaceId = RaceId,
				HexId = HexId,
				PowerValue = PowerValue,
				ShowFederationMarker = ShowFederationMarker
			};
		}
	}
}
