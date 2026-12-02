using System;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Entities.Effects.Costs;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Players;

namespace GaiaProject.Server.Games.Views
{
	/// <summary>
	/// Whether a player could pay a cost of Q.I.C., ore and credits once they have made every conversion open to them, which
	/// are free actions (RB p.16). The bound is optimistic: it never says no to a cost some real sequence of conversions can
	/// pay, and may say yes to one that none can (it ignores the caps of the tracks, the order of the conversions and the
	/// Gleens' missing Q.I.C. conversion, and counts the brainstone and the Nevlas' rates generously).
	/// </summary>
	public static class PayableColonization
	{
		private const int BrainstonePowerValue = 3;

		/// <param name="powerSpentFirst">Power tokens the move that comes first spends from area III (a power action).</param>
		public static bool MightPay(PlayerInGame player, ResourcesCost cost, int powerSpentFirst = 0)
		{
			var race = player.RaceId;
			var resources = player.State.Resources;
			var pools = resources.Power;
			// Area III, then every burn (2 tokens of area II make 1 in area III); the brainstone counts 3 wherever it can be used
			var brainstone = race == Race.Taklons
				&& (pools.Brainstone == PowerPools.BrainstoneLocation.Bowl2 || pools.Brainstone == PowerPools.BrainstoneLocation.Bowl3)
				? BrainstonePowerValue
				: 0;
			double power = Math.Max(0, pools.Bowl3 + pools.Bowl2 / 2 + brainstone - powerSpentFirst);

			var needQic = Math.Max(0, cost.Qic - resources.Qic);
			var spareQic = Math.Max(0, resources.Qic - cost.Qic);
			var needOres = Math.Max(0, cost.Ores - resources.Ores);
			var spareOres = Math.Max(0, resources.Ores - cost.Ores);
			var needCredits = Math.Max(0, cost.Credits - resources.Credits);
			var spareCredits = Math.Max(0, resources.Credits - cost.Credits);

			// The Bal T'aks turn gaiaformers into Q.I.C.
			if (race == Race.BalTaks)
			{
				needQic = Math.Max(0, needQic - player.State.Gaiaformers.Count(gf => gf.Unlocked && gf.Available));
			}
			// Spare Q.I.C. become ore, and what is left of it credits (through ore), as spare ore and knowledge do
			var qicToOres = Math.Min(spareQic, needOres);
			needOres -= qicToOres;
			spareQic -= qicToOres;
			needCredits = Math.Max(0, needCredits - spareQic - spareOres - resources.Knowledge);
			// The Hadsch Hallas buy ore and Q.I.C. with credits at the rates of power
			if (race == Race.HadschHallas)
			{
				power += spareCredits;
			}

			// Power per Q.I.C., ore and credit: the Nevlas' own conversions are cheaper
			var (perQic, perOre, perCredit) = race == Race.Nevlas ? (2.0, 1.5, 0.5) : (4.0, 3.0, 1.0);
			return needQic * perQic + needOres * perOre + needCredits * perCredit <= power;
		}
	}
}
