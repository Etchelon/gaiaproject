using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Entities;
using GaiaProject.Engine.Logic.Entities.Effects.Costs;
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

		/// <summary>The terraforming the player pays for a mine on the hex, net of their temporary steps.</summary>
		public static ResourcesCost GetTerraformationCost(PlayerInGame player, Hex hex, out int nSteps)
		{
			nSteps = 0;
			return IsGaiaformedTransdim(player, hex) || IsLantidsParasiteMine(player, hex)
				? new ResourcesCost(new Resources())
				: TerraformationUtils.GetActualTerraformationCost(player, hex.PlanetType!.Value, out nSteps);
		}

		/// <summary>The whole cost of a mine on the hex: terraforming, the mine and the Q.I.C. that bring it in range.</summary>
		public static ResourcesCost GetColonizationCost(PlayerInGame player, Hex hex, int requiredQics, out int nSteps)
		{
			var ret = GetTerraformationCost(player, hex, out nSteps) + ResourcesCost.BuildingCost(BuildingType.Mine);
			if (requiredQics > 0)
			{
				ret += new ResourcesCost(new Resources { Qic = requiredQics });
			}
			return ret;
		}

		/// <summary>
		/// Whether the player of the context can pay, as their resources stand, the Q.I.C. for the range and the
		/// terraforming, and then the mine.
		/// </summary>
		public static bool CanPayColonizationCost(ActionContext ctx, Hex hex, int requiredQics, out string reason)
		{
			var player = ctx.Player;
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
			var buildMineCost = ResourcesCost.BuildingCost(BuildingType.Mine);
			if (!ResourceUtils.CanPayCost(buildMineCost, tempCtx, out reason))
			{
				return false;
			}
			return true;
		}
	}
}
