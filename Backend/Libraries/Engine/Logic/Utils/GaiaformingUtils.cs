using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.Entities.Effects.Costs;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Players;

namespace GaiaProject.Engine.Logic.Utils
{
	public static class GaiaformingUtils
	{
		public static PowerTokensCost GetActualCostForGaiaProject(PlayerInGame player)
		{
			var unlockedGaiaformers = player.State.Gaiaformers.Count(gf => gf.Unlocked);
			var powerTokensToMoveToGaiaArea = unlockedGaiaformers switch
			{
				1 => 6,
				2 => 4,
				3 => 3,
				_ => throw new ArgumentOutOfRangeException(nameof(unlockedGaiaformers))
			};
			return PowerTokensCost.ToGaiaArea(powerTokensToMoveToGaiaArea, player);
		}

		public static bool CanStartGaiaProject(PlayerInGame player, GaiaProjectGame game)
		{
			var cost = GetActualCostForGaiaProject(player);
			return ResourceUtils.CanPayCost(cost, new ActionContext(new NullAction { PlayerId = player.Id }, game), out _);
		}

		public static PlayerState UnlockGaiaformer(PlayerInGame player)
		{
			var playerState = player.State.Clone();
			var gaiaformerToUnlock = playerState.Gaiaformers.OrderBy(gf => gf.Id).FirstOrDefault(gf => !gf.Unlocked);
			if (gaiaformerToUnlock == null)
			{
				throw new Exception($"There are no further gaiaformers to unlock");
			}
			gaiaformerToUnlock.Unlocked = true;
			gaiaformerToUnlock.Available = true;
			gaiaformerToUnlock.OnHexId = null;
			gaiaformerToUnlock.SpentInGaiaArea = false;
			return playerState;
		}

		/// <summary>
		/// The Gaiaformers a player has gained and not used up on asteroids (LF p.14): on the faction board, on a planet, or in the
		/// Gaia area (the Bal T'aks).
		/// </summary>
		public static int GaiaformersOf(PlayerState state)
		{
			return state.Gaiaformers.Count(gf => gf.Unlocked && !gf.Retired);
		}

		/// <summary>Unlocked, available and not retired: one a Gaia project can send.</summary>
		public static bool HasAvailableGaiaformer(PlayerState state)
		{
			return state.Gaiaformers.Any(gf => gf.Unlocked && gf.Available && !gf.Retired);
		}

		/// <summary>
		/// The Transdim planets a Gaia project can start on, with the Q.I.C. their range needs: in reach with the player's Q.I.C.,
		/// not turned into Gaia planets yet, with no building (StartGaiaProjectActionHandler's checks of the planet).
		/// </summary>
		public static List<(Hex hex, int requiredQics)> TransdimPlanetsInReach(GaiaProjectGame game, PlayerInGame player)
		{
			return new MapService(game.BoardState.Map).GetHexesReachableBy(player)
				.Where(o => o.hex.PlanetType == PlanetType.Transdim && !(o.hex.WasGaiaformed ?? false) && !o.hex.Buildings.Any())
				.ToList();
		}

		/// <summary>
		/// Whether the player can start a Gaia project that needs no power token (a ship's space, the Gaia project booster): an
		/// available Gaiaformer and a Transdim planet in reach. The one check of the handlers that refuse it and of the server's offer.
		/// </summary>
		public static bool CanStartInstantGaiaProject(GaiaProjectGame game, PlayerInGame player)
		{
			return HasAvailableGaiaformer(player.State) && TransdimPlanetsInReach(game, player).Any();
		}

		/// <summary>
		/// Retires the Gaiaformer a Gaia project would send next (the available one with the highest id): it stays
		/// unlocked, is no longer available, stands on no hex, and never comes back.
		/// </summary>
		public static PlayerState RetireGaiaformer(PlayerInGame player)
		{
			var playerState = player.State.Clone();
			// The handler checked that one is available, as SendGaiaformerToHex relies on
			var gaiaformerToRetire = playerState.Gaiaformers
				.Where(gf => gf.Unlocked && gf.Available && !gf.Retired)
				.OrderByDescending(gf => gf.Id)
				.First();
			gaiaformerToRetire.Retired = true;
			gaiaformerToRetire.Available = false;
			gaiaformerToRetire.OnHexId = null;
			gaiaformerToRetire.SpentInGaiaArea = false;
			return playerState;
		}

		public static PlayerState ReturnGaiaformerFromHex(PlayerInGame player, string hexId)
		{
			var playerState = player.State.Clone();
			var gaiaformerToMakeAvailable = playerState.Gaiaformers.Single(gf => gf.OnHexId == hexId);
			gaiaformerToMakeAvailable.Available = true;
			gaiaformerToMakeAvailable.OnHexId = null;
			return playerState;
		}

		public static PlayerState SendGaiaformerToHex(PlayerInGame player, string hexId)
		{
			var playerState = player.State.Clone();
			var firstAvailableGf = playerState.Gaiaformers.OrderByDescending(gf => gf.Id).First(gf => gf.Available);
			firstAvailableGf.Available = false;
			firstAvailableGf.OnHexId = hexId;
			return playerState;
		}
	}
}