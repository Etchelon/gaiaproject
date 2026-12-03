using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Entities;
using GaiaProject.Engine.Logic.Entities.Effects.Costs;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;

namespace GaiaProject.Engine.Logic.Utils
{
	/// <summary>What a mine on a planet costs: the Q.I.C. for the range, the terraforming and the mine itself.</summary>
	public static class ColonizationUtils
	{
		/// <summary>A Transdim planet turned into a Gaia planet by the player's gaiaformer: no terraforming is paid.</summary>
		public static bool IsGaiaformedTransdim(PlayerInGame player, Hex hex)
		{
			// RB p.11: only the owner of the Gaiaformer on a Gaia planet can build a mine there
			return hex.PlanetType == PlanetType.Transdim && (hex.WasGaiaformed ?? false)
				&& hex.Buildings.Any(b => b.Type == BuildingType.Gaiaformer && b.PlayerId == player.Id);
		}

		/// <summary>A Lantids mine on a planet another player colonized: no terraforming is paid.</summary>
		public static bool IsLantidsParasiteMine(PlayerInGame player, Hex hex)
		{
			// An opponent's Gaiaformer is no colonized planet the Lantids can share
			return player.RaceId == Race.Lantids
				&& hex.Buildings.Where(b => b.Type != BuildingType.Gaiaformer).Any(b => b.PlayerId != player.Id);
		}

		/// <summary>
		/// The player owes the mine of the Eclipse's credit action (LF p.14): on asteroids, free, and with no Gaiaformer.
		/// </summary>
		public static bool OwesTheEclipsesMine(PlayerInGame player)
		{
			return player.State?.PendingShipEffect == ShipActionEffect.AsteroidMine;
		}

		/// <summary>
		/// The mine a spaceship's piece gave is free wherever it goes (LF p.15). A mine on asteroids costs nothing but the Q.I.C.
		/// for its range (LF p.10), except the Lantids' mine on asteroids another player colonized, which is the base game's mine
		/// beside another player's; the Eclipse's mine is free even then (LF p.14; the author's call 3).
		/// </summary>
		public static bool IsAFreeMine(PlayerInGame player, Hex hex)
		{
			return GrantedMines.IsDue(player)
				|| hex.PlanetType == PlanetType.Asteroids && (!IsLantidsParasiteMine(player, hex) || OwesTheEclipsesMine(player));
		}

		/// <summary>
		/// A mine on asteroids uses up an available Gaiaformer (LF p.10), except the Lantids' mine beside another player's, which
		/// is the base game's mine, and the Eclipse's, which needs none (LF p.14). Whether the mine is free does not matter: the
		/// given mine of limitless range retires one too (the author's call 3).
		/// </summary>
		public static bool RetiresAGaiaformer(PlayerInGame player, Hex hex)
		{
			return hex.PlanetType == PlanetType.Asteroids && !IsLantidsParasiteMine(player, hex) && !OwesTheEclipsesMine(player);
		}

		/// <summary>The terraforming the player pays for a mine on the hex, net of their temporary steps.</summary>
		public static ResourcesCost GetTerraformationCost(PlayerInGame player, Hex hex, out int nSteps)
		{
			nSteps = 0;
			return IsGaiaformedTransdim(player, hex) || IsLantidsParasiteMine(player, hex)
				? new ResourcesCost(new Resources())
				: TerraformationUtils.GetActualTerraformationCost(player, hex.PlanetType!.Value, out nSteps);
		}

		/// <summary>
		/// The whole cost of a mine on the hex: terraforming, the mine and the Q.I.C. that bring it in range. A mine on asteroids
		/// costs only the Q.I.C. (LF p.10).
		/// </summary>
		public static ResourcesCost GetColonizationCost(PlayerInGame player, Hex hex, int requiredQics, out int nSteps)
		{
			var ret = GetTerraformationCost(player, hex, out nSteps) + MineCost(player, hex);
			if (requiredQics > 0)
			{
				ret += new ResourcesCost(new Resources { Qic = requiredQics });
			}
			return ret;
		}

		/// <summary>
		/// Whether the player of the context can pay, as their resources stand, the Q.I.C. for the range and the
		/// terraforming, and then the mine; on asteroids, whether they have the Gaiaformer to retire.
		/// </summary>
		public static bool CanPayColonizationCost(ActionContext ctx, Hex hex, int requiredQics, out string reason)
		{
			var player = ctx.Player;
			if (RetiresAGaiaformer(player, hex) && !GaiaformingUtils.HasAvailableGaiaformer(player.State))
			{
				reason = "You need an available Gaiaformer to build a mine on asteroids.";
				return false;
			}
			var rangeBoostCost = new ResourcesCost(new Resources { Qic = requiredQics });
			var colonizationCost = GetTerraformationCost(player, hex, out _);
			var effectiveCost = rangeBoostCost + colonizationCost;
			if (!ResourceUtils.CanPayCost(effectiveCost, ctx, out reason))
			{
				return false;
			}
			var tempCtx = ctx.Clone();
			var stateAfterTerraformation = ResourceUtils.ApplyCost(colonizationCost, tempCtx);
			tempCtx.SetPlayerState(stateAfterTerraformation);
			var buildMineCost = MineCost(player, hex);
			if (!ResourceUtils.CanPayCost(buildMineCost, tempCtx, out reason))
			{
				return false;
			}
			return true;
		}

		/// <summary>The mine's own 1 ore and 2 credits, which a mine on asteroids does not pay (LF p.10).</summary>
		private static ResourcesCost MineCost(PlayerInGame player, Hex hex)
		{
			return IsAFreeMine(player, hex) ? new ResourcesCost(new Resources()) : ResourcesCost.BuildingCost(BuildingType.Mine);
		}
	}
}
