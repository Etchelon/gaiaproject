using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.Logic.Entities.Effects
{
	public class HexColonizedEffect : Effect
	{
		public PlanetType? Type { get; }
		public string Sector { get; }

		public HexColonizedEffect(PlanetType? type, string sector)
		{
			Type = type;
			Sector = sector;
		}

		public override void ApplyTo(GaiaProjectGame game)
		{
			var player = game.GetPlayer(PlayerId);
			if (IsSpaceSector(game) && !player.State.ColonizedSectors.Contains(Sector))
			{
				player.State.ColonizedSectors.Add(Sector);
			}
			if (!Type.HasValue)
			{
				return;
			}
			if (Type == PlanetType.Gaia)
			{
				++player.State.GaiaPlanets;
			}
			if (!player.State.KnownPlanetTypes.Contains(Type.Value))
			{
				player.State.KnownPlanetTypes.Add(Type.Value);
			}
		}

		/// <summary>
		/// The base game's sectors are space sectors only: a deep space or interspace tile adds none (LF p.13; the owner's
		/// ruling for the base game's tiles).
		/// </summary>
		private bool IsSpaceSector(GaiaProjectGame game)
		{
			return !game.BoardState.Map.Hexes.Any(h => h.SectorId == Sector && h.TileKind != TileKind.SpaceSector);
		}
	}
}