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
	/// pay, and may say yes to one that none can (it ignores the caps of the resources and the order of the conversions).
	/// </summary>
	public static class PayableColonization
	{
		private const int BrainstonePowerValue = 3;

		/// <summary>More Q.I.C. are never looked at for the range: 10 more Q.I.C. add 20 to it, past every map.</summary>
		private const int MostExtraQicForRange = 10;

		/// <param name="powerSpentFirst">Power tokens the move that comes first spends from area III (a power action).</param>
		/// <param name="retiresAGaiaformer">A mine on asteroids, which retires one of the available Gaiaformers.</param>
		/// <param name="creditsSpentFirst">Credits the move that comes first spends (a spaceship's action).</param>
		/// <param name="knowledgeSpentFirst">Knowledge the move that comes first spends (a spaceship's action).</param>
		public static bool MightPay(PlayerInGame player, ResourcesCost cost, int powerSpentFirst = 0, bool retiresAGaiaformer = false,
			int creditsSpentFirst = 0, int knowledgeSpentFirst = 0)
		{
			var race = player.RaceId;
			var resources = player.State.Resources;
			double power = Math.Max(0, PowerAfterBurning(player) - powerSpentFirst);
			var credits = Math.Max(0, resources.Credits - creditsSpentFirst);
			var knowledge = Math.Max(0, resources.Knowledge - knowledgeSpentFirst);

			// The Bal T'aks turn gaiaformers into Q.I.C., all but the one the asteroids retire
			var qic = resources.Qic + (race == Race.BalTaks ? Math.Max(0, AvailableGaiaformers(player) - (retiresAGaiaformer ? 1 : 0)) : 0);
			var needQic = Math.Max(0, cost.Qic - qic);
			var spareQic = Math.Max(0, qic - cost.Qic);
			var needOres = Math.Max(0, cost.Ores - resources.Ores);
			var spareOres = Math.Max(0, resources.Ores - cost.Ores);
			var needCredits = Math.Max(0, cost.Credits - credits);
			var spareCredits = Math.Max(0, credits - cost.Credits);

			// Spare Q.I.C. become ore; what is left of them (through ore), spare ore and knowledge become credits
			var qicToOres = Math.Min(spareQic, needOres);
			needOres -= qicToOres;
			spareQic -= qicToOres;
			var toCredits = spareQic + spareOres + knowledge;
			var madeCredits = Math.Min(toCredits, needCredits);
			needCredits -= madeCredits;
			// With their planetary institute the Hadsch Hallas buy ore and Q.I.C. with credits at the rates of power: their
			// spare credits, and those they can make, count as power
			var hasInstitute = player.State.Buildings.PlanetaryInstitute;
			if (race == Race.HadschHallas && hasInstitute)
			{
				power += spareCredits + toCredits - madeCredits;
			}

			// The Gleens convert no power into Q.I.C. without their Q.I.C. academy
			var isGleensWithoutQicAcademy = race == Race.Gleens && !player.State.Buildings.AcademyRight;
			if (isGleensWithoutQicAcademy && needQic > 0)
			{
				return false;
			}
			// Power per Q.I.C., ore and credit: the Nevlas' own conversions, with their planetary institute, are cheaper
			var (perQic, perOre, perCredit) = race == Race.Nevlas && hasInstitute ? (2.0, 1.5, 0.5) : (4.0, 3.0, 1.0);
			return needQic * perQic + needOres * perOre + needCredits * perCredit <= power;
		}

		/// <summary>
		/// The player as the range sees them once they have every Q.I.C. their conversions could give: the planets it reaches
		/// are the most a colonize move could reach. Their cost, the Q.I.C. for the range included, is judged by MightPay.
		/// </summary>
		public static PlayerInGame WithEveryQicForRange(PlayerInGame player)
		{
			var resources = player.State.Resources;
			var qicByConversion = AvailableGaiaformers(player)
				+ (int)Math.Ceiling((PowerAfterBurning(player) + resources.Credits + resources.Ores + resources.Knowledge) / 2.0);
			var reach = player.Clone();
			reach.State.Resources.Qic += Math.Min(qicByConversion, MostExtraQicForRange);
			return reach;
		}

		/// <summary>
		/// The most power area III can hold after burning: its tokens, then 1 for every 2 tokens of area II. The Taklons'
		/// brainstone counts 3 in area III, and in area II when another token there lets it be burned.
		/// </summary>
		private static int PowerAfterBurning(PlayerInGame player)
		{
			var pools = player.State.Resources.Power;
			var isTaklons = player.RaceId == Race.Taklons;
			var power = pools.Bowl3 + (isTaklons && pools.Brainstone == PowerPools.BrainstoneLocation.Bowl3 ? BrainstonePowerValue : 0);
			if (isTaklons && pools.Brainstone == PowerPools.BrainstoneLocation.Bowl2)
			{
				return power + (pools.Bowl2 >= 1 ? BrainstonePowerValue + (pools.Bowl2 - 1) / 2 : 0);
			}
			return power + pools.Bowl2 / 2;
		}

		private static int AvailableGaiaformers(PlayerInGame player)
		{
			return player.RaceId == Race.BalTaks ? player.State.Gaiaformers.Count(gf => gf.Unlocked && gf.Available) : 0;
		}
	}
}
