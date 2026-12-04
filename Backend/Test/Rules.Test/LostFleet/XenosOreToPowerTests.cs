using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The Xenos' free action of The Lost Fleet. LF p.11, "10) Free Actions": "As a free action, the Xenos can spend 1 ore to
	/// gain 1 power (in area III)." LF art Races/Exploration/Xenos.webp: 1 ore, an arrow, a power token of area III marked +1.
	/// The games: the Xenos first, the Terrans second, the setup played by SkipSetupWithDefaults.
	/// </summary>
	public class XenosOreToPowerTests
	{
		[Fact]
		[Trait("Rule", "LF-BASE-05")]
		public void OneOreBuysAPowerTokenInAreaThree()
		{
			var g = XenosAgainstTerrans().Edit(Race.Xenos, s =>
			{
				s.Resources.Ores = 4;
				SetPower(s, 2, 4, 0);
			});

			g.Play(Race.Xenos, Exchange(1));
			g.Expect("Xenos ore", 3, g.Player(Race.Xenos).State.Resources.Ores);
			// One token more in all, and it lies in area III
			ExpectPower(g, Race.Xenos, 2, 4, 1);

			g.Play(Race.Xenos, Exchange(2));
			g.Expect("Xenos ore", 1, g.Player(Race.Xenos).State.Resources.Ores);
			ExpectPower(g, Race.Xenos, 2, 4, 3);

			// A free action (LF p.11, RB p.16): the turn's action is still to take, and passing is one
			g.Expect("the active player", Race.Xenos, g.ActiveRace);
			g.Play(Race.Xenos, Pass(FreeBooster(g)));
		}

		[Fact]
		[Trait("Rule", "LF-BASE-05")]
		public void TheNewTokenIsPowerAtOnce()
		{
			// The token comes to area III and can be spent by the same batch of conversions: spent, it goes to area I (RB p.16)
			var g = XenosAgainstTerrans().Edit(Race.Xenos, s =>
			{
				s.Resources.Ores = 2;
				s.Resources.Credits = 0;
				SetPower(s, 0, 0, 0);
			});

			g.Play(Race.Xenos, Conversions(Conversion.XenosOreToPowerTokenInAreaThree, Conversion.PowerToCredit));

			g.Expect("Xenos ore", 1, g.Player(Race.Xenos).State.Resources.Ores);
			g.Expect("Xenos credits", 1, g.Player(Race.Xenos).State.Resources.Credits);
			ExpectPower(g, Race.Xenos, 1, 0, 0);

			// Four tokens made and spent at once for a Q.I.C.
			var four = XenosAgainstTerrans().Edit(Race.Xenos, s =>
			{
				s.Resources.Ores = 4;
				SetPower(s, 0, 0, 0);
			});
			var qic = four.Player(Race.Xenos).State.Resources.Qic;

			four.Play(Race.Xenos, Conversions(
				Conversion.XenosOreToPowerTokenInAreaThree,
				Conversion.XenosOreToPowerTokenInAreaThree,
				Conversion.XenosOreToPowerTokenInAreaThree,
				Conversion.XenosOreToPowerTokenInAreaThree,
				Conversion.PowerToQic));

			four.Expect("Xenos ore", 0, four.Player(Race.Xenos).State.Resources.Ores);
			four.Expect("Xenos Q.I.C. gained", 1, four.Player(Race.Xenos).State.Resources.Qic - qic);
			ExpectPower(four, Race.Xenos, 4, 0, 0);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void WithoutOreTheWholeBatchIsRefused()
		{
			var g = XenosAgainstTerrans().Edit(Race.Xenos, s => s.Resources.Ores = 1);

			// Refuses also makes sure the stored game is unchanged: the first exchange of the batch is not kept either
			var refusal = g.Refuses(Race.Xenos, Exchange(2), "ores");
			Assert.True(refusal.Clean, refusal.Message);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void APowerSpentBeforeTheExchangeMakesItIsRefused()
		{
			// The conversions of a batch are made in their order: the token comes too late for a credit asked before it
			var g = XenosAgainstTerrans().Edit(Race.Xenos, s =>
			{
				s.Resources.Ores = 2;
				SetPower(s, 2, 4, 0);
			});

			// Refuses also makes sure the stored game is unchanged: neither the credit nor the ore spent is kept
			var refusal = g.Refuses(Race.Xenos, Conversions(Conversion.PowerToCredit, Conversion.XenosOreToPowerTokenInAreaThree), "power in bowl 3");
			Assert.True(refusal.Clean, refusal.Message);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void OnlyTheXenosOfALostFleetGameHaveIt()
		{
			var terrans = RuleGame.StartLostFleet(Race.Terrans, Race.Xenos).SkipSetupWithDefaults();
			var ofTheTerrans = terrans.Refuses(Race.Terrans, Exchange(1), "reserved for another race");
			Assert.True(ofTheTerrans.Clean, ofTheTerrans.Message);

			var baseGame = RuleGame.Start(Race.Xenos, Race.Terrans).SkipSetupWithDefaults();
			var inABaseGame = baseGame.Refuses(Race.Xenos, Exchange(1), "Lost Fleet");
			Assert.True(inABaseGame.Clean, inABaseGame.Message);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ARollbackReplaysTheExchange()
		{
			// A rollback replays the stored moves from the game's start without validation, and nothing Edit arranged is in
			// that start: the Xenos exchange what round 1 left them
			var g = XenosAgainstTerrans();
			g.Play(Race.Xenos, Exchange(1));
			var exchange = g.Game.Actions.Last().Id;
			var afterTheExchange = Summary(g.Game.Players.Single(p => p.RaceId == Race.Xenos));
			g.Play(Race.Xenos, Pass(FreeBooster(g)));

			var rolledBack = g.GameAtAction(exchange);
			g.Expect("Xenos ore and power at the exchange", afterTheExchange, Summary(rolledBack.Players.Single(p => p.RaceId == Race.Xenos)));
		}

		private static RuleGame XenosAgainstTerrans()
		{
			return RuleGame.StartLostFleet(Race.Xenos, Race.Terrans).SkipSetupWithDefaults();
		}

		/// <summary>One post of conversions holding the Xenos' exchange n times.</summary>
		private static ConversionsAction Exchange(int times)
		{
			return Conversions(Enumerable.Repeat(Conversion.XenosOreToPowerTokenInAreaThree, times).ToArray());
		}

		private static ConversionsAction Conversions(params Conversion[] conversions)
		{
			return new ConversionsAction { Conversions = new List<Conversion>(conversions) };
		}

		private static string Summary(PlayerInGame xenos)
		{
			var resources = xenos.State.Resources;
			return $"ore {resources.Ores}, power {resources.Power.Bowl1}/{resources.Power.Bowl2}/{resources.Power.Bowl3}";
		}
	}
}
