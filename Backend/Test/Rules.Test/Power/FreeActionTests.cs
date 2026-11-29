using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Decisions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using Xunit;

namespace Rules.Test.Power
{
	/// <summary>
	/// Free actions (RB p.16). A 2-player game, the Terrans first, the Geodens second; the Terrans' Geodens neighbour on 1-17
	/// is 2 spaces from the Terrans' starting mine on 1-7. Areas are written I/II/III.
	/// </summary>
	public class FreeActionTests
	{
		[Fact]
		[Trait("Rule", "FREE-01")]
		public void FreeActionsCanBeRepeatedBeforeAndAfterTheTurnsAction()
		{
			// RB p.16: any number of free actions, before or after the action, each as often as affordable; RB p.15: a research
			// step costs 4 knowledge. Before: 3 ore to 3 credits in two moves; after: 2 knowledge to 2 credits
			var g = Start(state =>
			{
				state.Resources.Ores = 10;
				state.Resources.Knowledge = 8;
				state.Resources.Credits = 10;
			});

			g.Play(Race.Terrans, Convert(Conversion.OreToCredit, Conversion.OreToCredit));
			g.Play(Race.Terrans, Convert(Conversion.OreToCredit));
			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.ArtificialIntelligence });
			g.Play(Race.Terrans, Convert(Conversion.KnowledgeToCredit, Conversion.KnowledgeToCredit));

			var resources = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans ore", 7, resources.Ores);
			g.Expect("Terrans knowledge", 2, resources.Knowledge);
			g.Expect("Terrans credits", 15, resources.Credits);
		}

		[Fact]
		[Trait("Rule", "FREE-02")]
		public void FreeActionsCanBeTakenBeforePassingButNotAfter()
		{
			// RB p.16: free actions before passing, never after (passing is an action)
			var g = Start(state => state.Resources.Ores = 5);
			g.Play(Race.Terrans, Convert(Conversion.OreToCredit));
			g.Play(Race.Terrans, new PassAction { SelectedRoundBooster = RoundBoosterType.GainCreditsGainQic });

			g.RefusesOutOfTurn(Race.Terrans, Convert(Conversion.OreToCredit));
		}

		[Fact]
		[Trait("Rule", "FREE-03")]
		public void FreeActionsCannotBeTakenDuringAnotherPlayersTurn()
		{
			// RB p.16: no free action when it is not one's turn
			var g = Start(_ => { });

			g.RefusesOutOfTurn(Race.Geodens, Convert(Conversion.OreToCredit));
		}

		[Fact]
		[Trait("Rule", "FREE-03")]
		[Trait("Status", "KnownBug")]
		public void FreeActionsCannotBeTakenWhileAnsweringAPowerOffer()
		{
			// RB p.16: charging power is a passive action, in which free actions are not allowed. The Geodens upgrade their
			// mine on 1-17, 2 spaces from a Terrans trading station on 1-7 (RB p.17)
			var g = Start(state => state.Resources.Knowledge = 4)
				.PlaceBuilding(Race.Terrans, "1-7", BuildingType.TradingStation)
				.Edit(Race.Geodens, state =>
				{
					state.Resources.Credits = 20;
					state.Resources.Ores = 15;
				});
			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.ArtificialIntelligence });
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Geodens, new UpgradeExistingStructureAction { TargetHexId = "1-17", TargetBuildingType = BuildingType.TradingStation });
			g.Expect("Terrans decision", PendingDecisionType.ChargePower, g.Player(Race.Terrans).Actions.PendingDecision?.Type);

			g.Refuses(Race.Terrans, Convert(Conversion.OreToCredit));
		}

		[Fact]
		[Trait("Rule", "FREE-03")]
		[Trait("Status", "KnownBug")]
		public void FreeActionsCannotBeTakenInTheIncomePhase()
		{
			// RB p.16: no free actions in another phase. In round 2's income the Terrans order a power charge (tech tile, RB
			// p.24) and 2 tokens (RB p.23 booster 3)
			var g = RuleGame.Start(Race.Terrans, Race.Geodens)
				.SkipSetup(
					new Dictionary<Race, string[]> { [Race.Terrans] = new[] { "1-7", "3-16" }, [Race.Geodens] = new[] { "1-17", "5outlined-16" } },
					new Dictionary<Race, RoundBoosterType> { [Race.Terrans] = RoundBoosterType.GainCreditsGainQic, [Race.Geodens] = RoundBoosterType.GainOreGainKnowledge })
				.GiveTechnologyTile(Race.Terrans, (int)StandardTechnologyTileType.Income1Ore1Power, advanced: false)
				.Edit(Race.Terrans, state => state.Resources.Ores = 5);
			g.Play(Race.Terrans, new PassAction { SelectedRoundBooster = RoundBoosterType.GainPowerTokensGainOre });
			g.Play(Race.Geodens, new PassAction { SelectedRoundBooster = RoundBoosterType.TerraformActionGainCredits });
			g.Expect("phase", RoundSubPhase.IncomeDecisions, g.Game.Rounds.SubPhase);
			g.Expect("Terrans decision", PendingDecisionType.SortIncomes, g.Player(Race.Terrans).Actions.PendingDecision?.Type);

			g.Refuses(Race.Terrans, Convert(Conversion.OreToCredit));
		}

		[Fact]
		[Trait("Rule", "FREE-04")]
		public void BurningDiscardsATokenOfAreaIIToMoveAnotherToAreaIII()
		{
			// RB p.16: discard one token from area II to move one from II to III. 0/4/0: 0/2/1
			var g = Start(state => SetPower(state, 0, 4, 0));

			g.Play(Race.Terrans, Convert(Conversion.BurnPower));

			ExpectPower(g, Race.Terrans, 0, 2, 1);
		}

		[Fact]
		[Trait("Rule", "FREE-05")]
		public void BurningIsAllowedWithTokensStillInAreaI()
		{
			// RB p.16: power can be burned even with tokens in area I. 3/2/0: 3/0/1
			var g = Start(state => SetPower(state, 3, 2, 0));

			g.Play(Race.Terrans, Convert(Conversion.BurnPower));

			ExpectPower(g, Race.Terrans, 3, 0, 1);
		}

		[Fact]
		[Trait("Rule", "FREE-06")]
		public void BurningNeedsTwoTokensInAreaII()
		{
			// RB p.16: burning discards one token of area II and moves another, so one token is not enough
			var g = Start(state => SetPower(state, 4, 1, 0));

			g.Refuses(Race.Terrans, Convert(Conversion.BurnPower));
		}

		[Fact]
		[Trait("Rule", "FREE-07")]
		public void FourPowerBuyOneQic()
		{
			// RB p.16: spend 4 power to gain 1 Q.I.C.
			var (spent, gained) = ConvertOnce(Conversion.PowerToQic, state => SetPower(state, 0, 0, 4), r => r.Qic);

			Assert.Equal((4, 1), (spent.Power, gained));
		}

		[Fact]
		[Trait("Rule", "FREE-08")]
		public void ThreePowerBuyOneOre()
		{
			// RB p.16: spend 3 power to gain 1 ore
			var (spent, gained) = ConvertOnce(Conversion.PowerToOre, state => SetPower(state, 0, 0, 3), r => r.Ores);

			Assert.Equal((3, 1), (spent.Power, gained));
		}

		[Fact]
		[Trait("Rule", "FREE-09")]
		public void OneQicBuysOneOre()
		{
			// RB p.16: spend 1 Q.I.C. to gain 1 ore
			var (spent, gained) = ConvertOnce(Conversion.QicToOre, state => state.Resources.Qic = 1, r => r.Ores);

			Assert.Equal((1, 1), (spent.Qic, gained));
		}

		[Fact]
		[Trait("Rule", "FREE-10")]
		public void FourPowerBuyOneKnowledge()
		{
			// RB p.16: spend 4 power to gain 1 knowledge
			var (spent, gained) = ConvertOnce(Conversion.PowerToKnowledge, state => SetPower(state, 0, 0, 4), r => r.Knowledge);

			Assert.Equal((4, 1), (spent.Power, gained));
		}

		[Fact]
		[Trait("Rule", "FREE-11")]
		public void OnePowerBuysOneCredit()
		{
			// RB p.16: spend 1 power to gain 1 credit
			var (spent, gained) = ConvertOnce(Conversion.PowerToCredit, state => SetPower(state, 0, 0, 1), r => r.Credits);

			Assert.Equal((1, 1), (spent.Power, gained));
		}

		[Fact]
		[Trait("Rule", "FREE-12")]
		public void OneKnowledgeBuysOneCredit()
		{
			// RB p.16: spend 1 knowledge to gain 1 credit
			var (spent, gained) = ConvertOnce(Conversion.KnowledgeToCredit, state => state.Resources.Knowledge = 1, r => r.Credits);

			Assert.Equal((1, 1), (spent.Knowledge, gained));
		}

		[Fact]
		[Trait("Rule", "FREE-13")]
		public void OneOreBuysOneCredit()
		{
			// RB p.16: spend 1 ore to gain 1 credit
			var (spent, gained) = ConvertOnce(Conversion.OreToCredit, state => state.Resources.Ores = 1, r => r.Credits);

			Assert.Equal((1, 1), (spent.Ores, gained));
		}

		[Fact]
		[Trait("Rule", "FREE-14")]
		public void OneOreBuysOnePowerTokenInAreaI()
		{
			// RB p.16: spend 1 ore to gain 1 power token in area I. 2/3/1: 3/3/1
			var g = Start(state =>
			{
				state.Resources.Ores = 1;
				SetPower(state, 2, 3, 1);
			});

			g.Play(Race.Terrans, Convert(Conversion.OreToPowerToken));

			g.Expect("Terrans ore", 0, g.Player(Race.Terrans).State.Resources.Ores);
			ExpectPower(g, Race.Terrans, 3, 3, 1);
		}

		[Fact]
		[Trait("Rule", "FREE-15")]
		public void PowerSpentOnAConversionMovesFromAreaIIIToAreaI()
		{
			// RB p.9, p.16: conversions spend power of area III, which moves to area I. 0/1/5, 2 credits bought: 2/1/3. With
			// no token in area III and too few in II to burn, 1 power cannot be spent
			var g = Start(state => SetPower(state, 0, 1, 5));

			g.Play(Race.Terrans, Convert(Conversion.PowerToCredit, Conversion.PowerToCredit));

			ExpectPower(g, Race.Terrans, 2, 1, 3);
			g.Edit(Race.Terrans, state => SetPower(state, 5, 1, 0));
			g.Refuses(Race.Terrans, Convert(Conversion.PowerToCredit));
		}

		[Theory]
		[Trait("Rule", "FREE-16")]
		[InlineData(Conversion.OreToCredit, "ores")]
		[InlineData(Conversion.KnowledgeToCredit, "knowledge")]
		[InlineData(Conversion.QicToOre, "qic")]
		public void AFreeActionSpendingWhatThePlayerLacksIsRefused(Conversion conversion, string spent)
		{
			// RB p.16: a free action is taken as many times as the player can afford it. With no ore, knowledge and Q.I.C., the
			// exchanges that spend one of them are refused
			var g = Start(state =>
			{
				state.Resources.Ores = 0;
				state.Resources.Knowledge = 0;
				state.Resources.Qic = 0;
			});

			g.Refuses(Race.Terrans, Convert(conversion), spent);
		}

		[Fact]
		[Trait("Rule", "FREE-17")]
		public void AFactionsOwnFreeActionIsRefusedToTheOthers()
		{
			// RB p.21: the Nevlas' exchanges with their planetary institute are theirs (each area III token worth 2 power); the
			// Terrans, with power in area III, cannot use the one that turns 1 token into 2 credits
			var g = Start(state => SetPower(state, 0, 0, 4));

			g.Refuses(Race.Terrans, Convert(Conversion.NevlasPowerTo2Credits), "reserved");
		}

		[Theory]
		[Trait("Rule", "INCOME-10")]
		[InlineData(Conversion.OreToCredit)]
		[InlineData(Conversion.QicToOre)]
		[InlineData(Conversion.PowerToKnowledge)]
		public void AnExchangeBeyondTheLimitLosesWhatIsAboveIt(Conversion conversion)
		{
			// RB p.10: credits never go above 30, ore and knowledge above 15, and anything gained beyond is lost; RB p.16: the
			// exchange is paid in full. At 30 credits, 15 ore or 15 knowledge, an ore, a Q.I.C. or 4 power is spent for nothing
			var g = Start(state =>
			{
				state.Resources.Credits = 30;
				state.Resources.Ores = 15;
				state.Resources.Knowledge = 15;
				state.Resources.Qic = 1;
				SetPower(state, 0, 0, 4);
			});

			g.Play(Race.Terrans, Convert(conversion));

			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans credits", 30, after.Credits);
			g.Expect("Terrans ore", conversion == Conversion.OreToCredit ? 14 : 15, after.Ores);
			g.Expect("Terrans knowledge", 15, after.Knowledge);
			g.Expect("Terrans Q.I.C.", conversion == Conversion.QicToOre ? 0 : 1, after.Qic);
			g.Expect("Terrans tokens in area III", conversion == Conversion.PowerToKnowledge ? 0 : 4, after.Power.Bowl3);
		}

		private static RuleGame Start(System.Action<PlayerState> terrans)
		{
			return RuleGame.Start(Race.Terrans, Race.Geodens).SkipSetupWithDefaults()
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Credits = 10;
					terrans(state);
				});
		}

		/// <summary>One conversion: what it spent (power from area III) and what it gained of the resource read.</summary>
		private static (PlayerResourcesSpent Spent, int Gained) ConvertOnce(Conversion conversion, System.Action<PlayerState> arrange, System.Func<PlayerResources, int> gainedResource)
		{
			var g = Start(arrange);
			var before = g.Player(Race.Terrans).State.Resources;

			g.Play(Race.Terrans, Convert(conversion));

			var after = g.Player(Race.Terrans).State.Resources;
			var spent = new PlayerResourcesSpent(
				before.Power.Bowl3 - after.Power.Bowl3,
				before.Qic - after.Qic,
				before.Knowledge - after.Knowledge,
				before.Ores - after.Ores);
			return (spent, gainedResource(after) - gainedResource(before));
		}

		private record PlayerResourcesSpent(int Power, int Qic, int Knowledge, int Ores);

		private static ConversionsAction Convert(params Conversion[] conversions) => new() { Conversions = conversions.ToList() };
	}
}
