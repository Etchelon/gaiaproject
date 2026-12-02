using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Entities;
using GaiaProject.Engine.Logic.Entities.Effects.Costs;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Players;
using GaiaProject.Server.Games.Views;
using Xunit;

namespace Server.Test
{
	/// <summary>
	/// The optimistic bound of the view: a cost some real sequence of conversions (the ConversionsActionHandler's) pays is
	/// never judged unpayable, and a few costs no sequence pays are.
	/// </summary>
	public class PayableColonizationTests
	{
		/// <summary>A mine 1 terraforming step away, the step given by the action: 1 ore and 2 credits.</summary>
		private static readonly ResourcesCost Mine = new(new Resources { Ores = 1, Credits = 2 });

		[Fact]
		public void TheBalTaksTurnAGaiaformerIntoQicAndThenOre()
		{
			// BalTaksGaiaformerToQic, then QicToOre
			var player = Player(Race.BalTaks, credits: 2);
			player.State.Gaiaformers.ForEach(gf => (gf.Unlocked, gf.Available) = (false, false));
			player.State.Gaiaformers[0].Unlocked = player.State.Gaiaformers[0].Available = true;

			Assert.True(PayableColonization.MightPay(player, Mine));
		}

		[Theory]
		[InlineData(true, true)]
		[InlineData(false, false)]
		public void TheHadschHallasBuyOreWithCreditsMadeFromKnowledgeOnlyWithTheirPlanetaryInstitute(bool institute, bool payable)
		{
			// KnowledgeToCredit x3, then HadschHallas3CreditsToOre, a conversion of the planetary institute (RB p.20)
			var player = Player(Race.HadschHallas, credits: 2, knowledge: 3);
			player.State.Buildings.PlanetaryInstitute = institute;

			Assert.Equal(payable, PayableColonization.MightPay(player, Mine));
		}

		[Theory]
		[InlineData(true, true)]
		[InlineData(false, false)]
		public void TheNevlasPayTwoPowerForAnOreOnlyWithTheirPlanetaryInstitute(bool institute, bool payable)
		{
			// With the institute an area III token is worth 2 power (RB p.21): 2 tokens make the ore. Without it, 3 power do
			var player = Player(Race.Nevlas, credits: 2, bowl3: 2);
			player.State.Buildings.PlanetaryInstitute = institute;

			Assert.Equal(payable, PayableColonization.MightPay(player, Mine));
		}

		[Theory]
		[InlineData(0, false)]
		[InlineData(1, true)]
		public void TheTaklonsBurnTheBrainstoneOnlyWithAnotherTokenInAreaII(int otherTokens, bool payable)
		{
			// The brainstone alone in area II cannot be burned; with a token beside it, one burn makes 3 power for the ore
			var player = Player(Race.Taklons, credits: 2, bowl2: otherTokens);
			player.State.Resources.Power.Brainstone = PowerPools.BrainstoneLocation.Bowl2;

			Assert.Equal(payable, PayableColonization.MightPay(player, Mine));
		}

		[Theory]
		[InlineData(false, false)]
		[InlineData(true, true)]
		public void TheGleensConvertPowerIntoQicOnlyWithTheirAcademy(bool academy, bool payable)
		{
			var player = Player(Race.Gleens, ores: 1, credits: 2, bowl3: 8);
			player.State.Buildings.AcademyRight = academy;

			Assert.Equal(payable, PayableColonization.MightPay(player, Mine + new ResourcesCost(new Resources { Qic = 1 })));
		}

		[Theory]
		[InlineData(7, true)]
		[InlineData(6, false)]
		public void ThePowerOfTheActionIsSpentBeforeTheConversions(int bowl3, bool payable)
		{
			// The 1-step action takes 3 power; a Q.I.C. for the range takes 4 more
			var player = Player(Race.Terrans, ores: 1, credits: 2, bowl3: bowl3);

			Assert.Equal(payable, PayableColonization.MightPay(player, Mine + new ResourcesCost(new Resources { Qic = 1 }), powerSpentFirst: 3));
		}

		/// <summary>A race's starting state with the resources given and nothing else: no Q.I.C., power only where given.</summary>
		private static PlayerInGame Player(Race race, int ores = 0, int credits = 0, int knowledge = 0, int bowl2 = 0, int bowl3 = 0)
		{
			var state = Factory.InitialPlayerState(race, 1);
			state.Resources.Ores = ores;
			state.Resources.Credits = credits;
			state.Resources.Knowledge = knowledge;
			state.Resources.Qic = 0;
			state.Resources.Power.Bowl1 = 0;
			state.Resources.Power.Bowl2 = bowl2;
			state.Resources.Power.Bowl3 = bowl3;
			state.Resources.Power.Brainstone = null;
			return new PlayerInGame { Id = "P1", RaceId = race, State = state };
		}
	}
}
