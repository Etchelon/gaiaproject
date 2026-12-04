using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.Logic.LostFleet
{
	/// <summary>
	/// The Tinkeroids' tinkering tiles (LF p.2, p.13; LF art Races/Tinkering): three for rounds 1-3 and three for rounds 4-6,
	/// one chosen at the start of each round, each used once. Only a player whose TinkeringTiles is set has them: a Tinkeroids
	/// state stored before the tiles has none and plays without them.
	/// </summary>
	public static class TinkeringTiles
	{
		/// <summary>The six tiles, in TinkeringTileType order (LF p.2).</summary>
		public static IReadOnlyList<TinkeringTileType> All { get; } = new[]
		{
			TinkeringTileType.MineWithOneFreeStep,
			TinkeringTileType.ChargeFourPower,
			TinkeringTileType.OneQic,
			TinkeringTileType.MineWithThreeFreeSteps,
			TinkeringTileType.ThreeKnowledge,
			TinkeringTileType.TwoQic,
		};

		/// <summary>Whether the tile belongs to the round (LF art: the lit dots, rounds 1-3 or 4-6).</summary>
		public static bool IsForRound(TinkeringTileType tile, int round)
		{
			var ofTheFirstRounds = tile is TinkeringTileType.MineWithOneFreeStep or TinkeringTileType.ChargeFourPower or TinkeringTileType.OneQic;
			return ofTheFirstRounds ? round is >= 1 and <= 3 : round is >= 4 and <= 6;
		}

		/// <summary>
		/// The tiles the player may choose at the start of the round: those left of the round's group, in order; empty without
		/// tiles (the gate), or when a tile is already current.
		/// </summary>
		public static List<TinkeringTileType> Choosable(PlayerInGame player, int round)
		{
			var state = player.State;
			if (state?.TinkeringTiles == null || state.CurrentTinkeringTile != null)
			{
				return new List<TinkeringTileType>();
			}
			return state.TinkeringTiles.Where(tile => IsForRound(tile, round)).OrderBy(tile => tile).ToList();
		}

		/// <summary>The tile's name on the page and in the logs.</summary>
		public static string Name(TinkeringTileType tile)
		{
			return tile switch
			{
				TinkeringTileType.MineWithOneFreeStep => "Mine with 1 free step",
				TinkeringTileType.ChargeFourPower => "Charge 4 power",
				TinkeringTileType.OneQic => "1 Q.I.C.",
				TinkeringTileType.MineWithThreeFreeSteps => "Mine with 3 free steps",
				TinkeringTileType.ThreeKnowledge => "3 knowledge",
				TinkeringTileType.TwoQic => "2 Q.I.C.",
				_ => tile.ToString(),
			};
		}

		/// <summary>The free terraforming steps of a mine tile (1 or 3), else null.</summary>
		public static int? FreeSteps(TinkeringTileType tile)
		{
			return tile switch
			{
				TinkeringTileType.MineWithOneFreeStep => 1,
				TinkeringTileType.MineWithThreeFreeSteps => 3,
				_ => null,
			};
		}

		/// <summary>
		/// Why the Tinkeroids may not use their tinkering tile now, or null when they may (LF p.13; RB p.16). The checks, in order:
		/// the Tinkeroids; their institute; the institute's action unused this round; a tile in play (null before the round's
		/// choice and in a state without tiles); for a mine tile, a mine left to build. The handler's Validate returns the
		/// message, and the server's offer and the institute's action space read it: one function, so they cannot drift apart.
		/// Whether the owed mine can be paid is the server's guard (SomePlanetMightBePaid), as for the Space Giants.
		/// </summary>
		public static string ActionRefusal(PlayerInGame player)
		{
			if (player.RaceId != Race.Tinkeroids)
			{
				return "Only the Tinkeroids use a tinkering tile";
			}
			if (!player.State.Buildings.PlanetaryInstitute)
			{
				return "You need your planetary institute to use your tinkering tile";
			}
			if (player.Actions.HasUsedPlanetaryInstitute)
			{
				return "You have already used your tinkering tile in this round";
			}
			if (player.State.CurrentTinkeringTile is not { } tile)
			{
				return "You have no tinkering tile in play";
			}
			// The mine would be owed and could never be built: the player would be stuck
			if (FreeSteps(tile) != null && !BuildingUtils.HasSpareBuildingsOfType(BuildingType.Mine, player))
			{
				return "You have no mines left to build";
			}
			return null;
		}
	}
}
