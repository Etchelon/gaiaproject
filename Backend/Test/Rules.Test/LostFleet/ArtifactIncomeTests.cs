using System;
using System.Linq;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.ActionHandlers.Rounds;
using GaiaProject.Engine.Logic.Catalog;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The two artifacts with an income (LF p.15; LF art Boards/Artifacts). Game(a, b) is a 2-player Lost Fleet game in
	/// round 1, the Terrans first and the Xenos second, with the artifacts a and b on the Twilight, the round boosters and
	/// round tiles of EconomyTileTests (so that two games pass alike and no research step scores), an Exploration Shuttle of
	/// the Terrans on the Twilight (put there by editing the stored game) and their power 6, 4, 0. An income is measured as
	/// EconomyTileTests measures one: Pair(artifact) makes two such games alike but for the artifact the Terrans take (in the
	/// second the filler, Immediate3PointsPerScienceLevel, which gives nothing at Science level 0), so that both paid the 6
	/// tokens and ended the turn; each is then played through the next round's income with RuleSteps.IncomeOfNextRound, and
	/// the difference of the two is what the artifact adds. That helper sets the power to 12, 0, 0 before it measures, so one
	/// call measures one income phase and nothing adds up across calls; Income also empties the Terrans' credits, ore,
	/// knowledge and Q.I.C. first, so that no income meets the limit of 15 ore or knowledge of the player board.
	/// </summary>
	public class ArtifactIncomeTests
	{
		private const ArtifactType Filler = ArtifactType.Immediate3PointsPerScienceLevel;
		private const RoundBoosterType TerransBooster = RoundBoosterType.TerraformActionGainCredits;

		[Fact]
		[Trait("Rule", "LF-SHIP-73")]
		public void OneKnowledgeAndOneOreInEachIncomePhase()
		{
			// LF art Boards/Artifacts/1k1o.webp: the hand under the resources is an income; nothing is gained at once
			var (taken, filler) = Pair(ArtifactType.Income1Knowledge1Ore);
			ExpectSameResources(taken, filler);

			var first = Income(taken, TerransBooster).Minus(Income(filler, TerransBooster));
			Assert.Equal(new IncomeGained(1, 0, 1, 0, 0), first);

			var booster = FreeInBoth(taken, filler);
			var second = Income(taken, booster).Minus(Income(filler, booster));
			Assert.Equal(new IncomeGained(1, 0, 1, 0, 0), second);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-74")]
		public void TwoPowerTokensInAreaThreeInEachIncomePhase()
		{
			// LF p.15: "Gain 2 power as income. Place them in Area III"; LF art Boards/Artifacts/pwt.webp
			var (taken, filler) = Pair(ArtifactType.IncomePowerTokensInAreaThree);
			ExpectSameResources(taken, filler);

			Income(taken, TerransBooster);
			Income(filler, TerransBooster);
			Assert.Equal((0, 0, 2), Difference(taken, filler));

			// Not 4: the helper sets the areas anew before each income phase
			var booster = FreeInBoth(taken, filler);
			Income(taken, booster);
			Income(filler, booster);
			Assert.Equal((0, 0, 2), Difference(taken, filler));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheTokensArriveOnceAlsoWhenThePowerIncomesAreSorted()
		{
			// A planetary institute gives the Terrans 4 power and 1 power token of income (RB p.10, p.18), whose order they
			// decide. The artifact's tokens are not part of that order: they arrive once, in area III
			var (taken, filler) = Pair(ArtifactType.IncomePowerTokensInAreaThree);
			taken.PlaceBuilding(Race.Terrans, "3-16", BuildingType.PlanetaryInstitute);
			filler.PlaceBuilding(Race.Terrans, "3-16", BuildingType.PlanetaryInstitute);

			var (takenAtTheChoice, takenAtRoundTwo) = AreaThreeOfTheIncomePhase(taken);
			var (fillerAtTheChoice, fillerAtRoundTwo) = AreaThreeOfTheIncomePhase(filler);

			Assert.Equal(2, takenAtTheChoice - fillerAtTheChoice);
			Assert.Equal(2, takenAtRoundTwo - fillerAtRoundTwo);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheIncomesAreStoredCopiedAndLeftOutOfABaseGame()
		{
			var (tokens, _) = Pair(ArtifactType.IncomePowerTokensInAreaThree);
			var stored = GameDocumentSerializer.FromJson<GaiaProjectGame>(GameDocumentSerializer.ToJson(tokens.Game));
			var state = stored.Players.Single(p => p.RaceId == Race.Terrans).State;
			var income = Assert.Single(state.Incomes.OfType<AreaThreePowerTokenIncome>());
			Assert.Equal(2, income.PowerTokens);
			Assert.Equal(IncomeSource.Artifact, income.SourceType);
			Assert.Equal(nameof(ArtifactType.IncomePowerTokensInAreaThree), income.SourceId);

			var copy = Assert.Single(state.Clone().Incomes.OfType<AreaThreePowerTokenIncome>());
			Assert.NotSame(income, copy);
			Assert.Equal(2, copy.PowerTokens);
			Assert.Equal(IncomeSource.Artifact, copy.SourceType);
			Assert.Equal(nameof(ArtifactType.IncomePowerTokensInAreaThree), copy.SourceId);

			var (resources, _) = Pair(ArtifactType.Income1Knowledge1Ore);
			var fromArtifact = Assert.Single(resources.Player(Race.Terrans).State.Incomes, inc => inc.SourceType == IncomeSource.Artifact);
			var resourceIncome = Assert.IsType<ResourceIncome>(fromArtifact);
			Assert.Equal((0, 1, 1, 0), (resourceIncome.Credits, resourceIncome.Ores, resourceIncome.Knowledge, resourceIncome.Qic));
			Assert.Equal(nameof(ArtifactType.Income1Knowledge1Ore), resourceIncome.SourceId);

			// A base game never holds the new kind of income
			var baseGame = RuleGame.Start(Race.Terrans, Race.Taklons).SkipSetupWithDefaults().SkipToRound(2);
			Assert.DoesNotContain(nameof(AreaThreePowerTokenIncome), GameDocumentSerializer.ToJson(baseGame.Game));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void AnArtifactWithoutAnIncomeAddsNoneBesideOneWithAnIncome()
		{
			// The incomes of the artifacts a player holds are made anew when one is taken: the one without an income is skipped
			var g = Game(Filler, ArtifactType.Income1Knowledge1Ore).Edit(Race.Terrans, state => SetPower(state, 12, 0, 0));
			g.Play(Race.Terrans, Examine(Filler));
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Xenos, new PassTurnAction());
			g.Play(Race.Terrans, Examine(ArtifactType.Income1Knowledge1Ore));
			var income = Assert.Single(g.Player(Race.Terrans).State.Incomes, inc => inc.SourceType == IncomeSource.Artifact);
			Assert.Equal(nameof(ArtifactType.Income1Knowledge1Ore), income.SourceId);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void EveryArtifactIsNowAvailable()
		{
			foreach (var artifact in Enum.GetValues<ArtifactType>())
			{
				var g = Game(artifact, artifact == Filler ? ArtifactType.Immediate3Credits3Ores : Filler)
					.Edit(Race.Terrans, state => state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits)));
				g.Expect($"{artifact} offered", true, ExamineArtifactActionHandler.ExaminableArtifacts(g.Game, g.Player(Race.Terrans)).Contains(artifact));
				g.Play(Race.Terrans, Examine(artifact));
				g.Expect($"{artifact} is the Terrans'", true, g.Player(Race.Terrans).State.Artifacts?.Contains(artifact) == true);
			}
		}

		/// <summary>
		/// Two games alike: in the first the Terrans take the artifact, in the second the filler; in both they end the turn.
		/// </summary>
		private static (RuleGame Taken, RuleGame Filler) Pair(ArtifactType artifact)
		{
			var taken = Game(artifact, Filler);
			taken.Play(Race.Terrans, Examine(artifact));
			taken.Play(Race.Terrans, new PassTurnAction());
			var filler = Game(artifact, Filler);
			filler.Play(Race.Terrans, Examine(Filler));
			filler.Play(Race.Terrans, new PassTurnAction());
			return (taken, filler);
		}

		private static RuleGame Game(ArtifactType a, ArtifactType b)
		{
			var g = RuleGame.StartLostFleet(s =>
				{
					s.Artifacts = new[] { a, b };
					s.RoundBoosters = GameCatalog.InPlay<RoundBoosterType>(Expansion.None).Take(5).ToArray();
					s.RoundScoringTiles = new[]
					{
						RoundScoringTileType.PointsPerMine2,
						RoundScoringTileType.PointsPerTradingStation3,
						RoundScoringTileType.PointsPerTradingStation4,
						RoundScoringTileType.PointsPerGaiaPlanet3,
						RoundScoringTileType.PointsPerGaiaPlanet4,
						RoundScoringTileType.PointsPerBigBuilding5,
					};
				},
				Race.Terrans,
				Race.Xenos)
				.SkipSetupWithDefaults()
				.Edit(Race.Terrans, state => SetPower(state, 6, 4, 0));
			var playerId = g.Player(Race.Terrans).Id;
			return g.EditGame(game =>
			{
				var twilight = game.BoardState.LostFleet.Ships.Single(s => s.Id == Spaceship.Twilight);
				twilight.Shuttles.Add(new ShuttleOnShip { PlayerId = playerId, Space = LostFleetRules.LowestFreeSpace(twilight) });
			});
		}

		/// <summary>
		/// The Terrans' next round's income, measured by RuleSteps.IncomeOfNextRound with their credits, ore, knowledge and
		/// Q.I.C. emptied first (a shortcut): two incomes in a row would otherwise reach the limit of 15 ore of the player board.
		/// </summary>
		private static IncomeGained Income(RuleGame g, RoundBoosterType booster)
		{
			g.Edit(Race.Terrans, state =>
			{
				state.Resources.Credits = 0;
				state.Resources.Ores = 0;
				state.Resources.Knowledge = 0;
				state.Resources.Qic = 0;
			});
			return IncomeOfNextRound(g, Race.Terrans, booster);
		}

		/// <summary>The two games' resources and power areas are the same: the artifact gave nothing at once.</summary>
		private static void ExpectSameResources(RuleGame taken, RuleGame filler)
		{
			var a = taken.Player(Race.Terrans).State.Resources;
			var b = filler.Player(Race.Terrans).State.Resources;
			Assert.Equal((b.Credits, b.Ores, b.Knowledge, b.Qic), (a.Credits, a.Ores, a.Knowledge, a.Qic));
			Assert.Equal((0, 0, 0), Difference(taken, filler));
			Assert.Equal(filler.Player(Race.Terrans).State.Points, taken.Player(Race.Terrans).State.Points);
		}

		/// <summary>The Terrans' power tokens in the areas I, II and III of the first game, less those of the second.</summary>
		private static (int, int, int) Difference(RuleGame taken, RuleGame filler)
		{
			var a = taken.Player(Race.Terrans).State.Resources.Power;
			var b = filler.Player(Race.Terrans).State.Resources.Power;
			return (a.Bowl1 - b.Bowl1, a.Bowl2 - b.Bowl2, a.Bowl3 - b.Bowl3);
		}

		/// <summary>A booster nobody holds in either game: the two were played alike, so the first game's is the second's.</summary>
		private static RoundBoosterType FreeInBoth(RuleGame taken, RuleGame filler)
		{
			var booster = FreeBooster(taken);
			Assert.False(filler.Game.BoardState.RoundBoosters.AvailableRoundBooster.Single(b => b.Id == booster).IsTaken);
			return booster;
		}

		/// <summary>
		/// The Terrans' power goes to 12, 0, 0; everybody passes, the Terrans with their booster, and round 2's income phase
		/// asks the Terrans for the order of their power incomes; SkipToRound then answers it. Returns the Terrans' tokens in
		/// area III at that question and at round 2's actions.
		/// </summary>
		private static (int AtTheChoice, int AtRoundTwo) AreaThreeOfTheIncomePhase(RuleGame g)
		{
			g.Edit(Race.Terrans, state => SetPower(state, 12, 0, 0));
			while (g.Game.Rounds.CurrentRound == 1)
			{
				var race = g.ActiveRace;
				var booster = race == Race.Terrans
					? TerransBooster
					: g.Game.BoardState.RoundBoosters.AvailableRoundBooster.First(b => !b.IsTaken && b.Id != TerransBooster).Id;
				g.Play(race, Pass(booster));
			}
			g.Expect("Terrans decision at round 2's income", PendingDecisionType.SortIncomes, g.Player(Race.Terrans).Actions.PendingDecision?.Type);
			var atTheChoice = g.Player(Race.Terrans).State.Resources.Power.Bowl3;
			g.SkipToRound(2);
			return (atTheChoice, g.Player(Race.Terrans).State.Resources.Power.Bowl3);
		}

		private static ExamineArtifactAction Examine(ArtifactType artifact) => new() { Artifact = artifact };
	}
}
