using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using Xunit;

namespace Rules.Test.Research
{
	/// <summary>Research progress, the action (RB p.15, FAQ "Errata, p.15"). The game of ResearchSteps.</summary>
	public class ResearchActionTests
	{
		private static readonly ResearchTrackType[] Tracks =
		{
			ResearchTrackType.Terraformation,
			ResearchTrackType.Navigation,
			ResearchTrackType.ArtificialIntelligence,
			ResearchTrackType.Gaiaformation,
			ResearchTrackType.Economy,
			ResearchTrackType.Science,
		};

		[Theory]
		[Trait("Rule", "ACT-RESEARCH-01")]
		[InlineData(ResearchTrackType.Terraformation)]
		[InlineData(ResearchTrackType.Navigation)]
		[InlineData(ResearchTrackType.ArtificialIntelligence)]
		[InlineData(ResearchTrackType.Gaiaformation)]
		[InlineData(ResearchTrackType.Economy)]
		[InlineData(ResearchTrackType.Science)]
		public void FourKnowledgeAdvanceOneLevelInTheAreaOfThePlayersChoice(ResearchTrackType chosen)
		{
			// RB p.15: 4 knowledge buy one level in the area chosen; the other areas stay where they are. No level 1 or 2 bonus
			// gives knowledge (RB p.22), so 6 knowledge leave 2
			var g = ResearchSteps.Start().Edit(Race.Terrans, state => state.Resources.Knowledge = 6);
			var before = Tracks.ToDictionary(t => t, t => ResearchLevel(g, Race.Terrans, t));

			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = chosen });

			g.Expect("Terrans knowledge left", 2, g.Player(Race.Terrans).State.Resources.Knowledge);
			foreach (var track in Tracks)
			{
				g.Expect($"Terrans level in {track}", before[track] + (track == chosen ? 1 : 0), ResearchLevel(g, Race.Terrans, track));
			}
		}

		[Fact]
		[Trait("Rule", "ACT-RESEARCH-02")]
		public void ResearchWithThreeKnowledgeIsRefused()
		{
			// RB p.15: a level costs 4 knowledge
			var g = ResearchSteps.Start().Edit(Race.Terrans, state => state.Resources.Knowledge = 3);

			g.Refuses(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Science }, "necessary resources");
		}

		[Fact]
		[Trait("Rule", "ACT-RESEARCH-03")]
		public void NoAreaGoesBeyondLevelFive()
		{
			// RB p.15, p.22: the areas end at level 5. The Terrans reach it in Science, then try again with 4 knowledge and a
			// second federation token green side up
			var g = ResearchTo(ResearchSteps.Start(), Race.Terrans, ResearchTrackType.Science, 0, 5)
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Knowledge = 4;
					state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Ores));
				});

			g.Refuses(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Science }, "cannot advance any further");
			g.Expect("Terrans level in Science", 5, ResearchLevel(g, Race.Terrans, ResearchTrackType.Science));
		}

		[Fact]
		[Trait("Rule", "ACT-RESEARCH-04")]
		public void AOneTimeBonusIsGainedAtOnce()
		{
			// RB p.15 (the Xenos' example), p.22: level 1 of Terraforming gives 2 ore at once, within the move
			var g = ResearchSteps.Start();

			var before = ResearchSteps.StepTo(g, ResearchTrackType.Terraformation, 1);

			g.Expect("Terrans ore gained", 2, g.Player(Race.Terrans).State.Resources.Ores - before.Resources.Ores);
		}

		[Fact]
		[Trait("Rule", "ACT-RESEARCH-05")]
		public void OnlyTheLevelTheTokenStandsOnCounts()
		{
			// RB p.15, p.22: level 2 of Economy gives 1 ore, 2 credits and charges 2 power each income; level 1's 2 credits and
			// 1 power do not come on top of it
			var (g, income) = ResearchSteps.IncomeAddedByLevel(ResearchTrackType.Economy, 2);

			g.Expect("income of Economy level 2", new IncomeGained(1, 2, 0, 0, 2), income);
		}

		[Fact]
		[Trait("Rule", "ACT-RESEARCH-06")]
		public void LevelFiveFlipsAFederationTokenToItsGraySide()
		{
			// RB p.15: advancing to level 5 also takes flipping a federation token from green to gray. The Terrans stand at level
			// 4 of Science with one token green side up
			var g = ResearchSteps.Start().Edit(Race.Terrans, state =>
			{
				state.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Science).Steps = 4;
				state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits));
				state.Resources.Knowledge = 4;
			});

			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Science });

			var token = g.Player(Race.Terrans).State.FederationTokens.Single();
			g.Expect("Terrans level in Science", 5, ResearchLevel(g, Race.Terrans, ResearchTrackType.Science));
			g.Expect("Terrans federation token gray side up", true, token.UsedForTechOrAdvancedTile);
		}

		[Fact]
		[Trait("Rule", "ACT-RESEARCH-07")]
		public void LevelFiveIsRefusedWithNoFederationTokenGreenSideUp()
		{
			// RB p.15: without a token to flip there is no level 5. The Terrans' only token is gray side up already
			var g = ResearchSteps.Start().Edit(Race.Terrans, state =>
			{
				state.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Science).Steps = 4;
				state.FederationTokens.Add(new FederationToken { Type = FederationTokenType.Credits, UsedForTechOrAdvancedTile = true });
				state.Resources.Knowledge = 4;
			});

			g.Refuses(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Science }, "no federation tokens");
		}

		[Fact]
		[Trait("Rule", "ACT-RESEARCH-08")]
		public void LevelFiveIsRefusedWhenAnotherPlayerHoldsIt()
		{
			// RB p.15: one player only reaches level 5 of each area. The Taklons stand there in Science; the Terrans, at level
			// 4 with a green token and 4 knowledge, are refused
			var g = ResearchSteps.Start()
				.Edit(Race.Taklons, state => state.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Science).Steps = 5)
				.Edit(Race.Terrans, state =>
				{
					state.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Science).Steps = 4;
					state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits));
					state.Resources.Knowledge = 4;
				});

			g.Refuses(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Science }, "already taken");
		}

		[Fact]
		[Trait("Rule", "ACT-RESEARCH-09")]
		public void AdvancingFromLevelTwoToThreeChargesThreePower()
		{
			// FAQ "Errata, p.15": the step from level 2 to 3 charges 3 power. Areas 2/4/2: 2 tokens go from I to II (0/6/2), the
			// third charge moves one from II to III (0/5/3), RB p.17
			var g = ResearchSteps.Start().Edit(Race.Terrans, state =>
			{
				state.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Science).Steps = 2;
				state.Resources.Knowledge = 4;
				SetPower(state, 2, 4, 2);
			});

			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Science });

			ExpectPower(g, Race.Terrans, 0, 5, 3);
		}

		[Fact]
		[Trait("Rule", "ACT-RESEARCH-09")]
		public void AdvancingFromLevelTwoToThreeByATechTileChargesThreePowerToo()
		{
			// FAQ "Errata, p.15": the charge applies however the step was taken, a tech tile included. The standard tile below
			// Science advances the Terrans from 2 to 3 (RB p.13); the Q.I.C. action pays for the tile (RB p.23)
			var g = ResearchSteps.Start().Edit(Race.Terrans, state =>
			{
				state.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Science).Steps = 2;
				state.Resources.Qic = 4;
				SetPower(state, 2, 4, 2);
			});
			g.Play(Race.Terrans, new QicAction { ActionId = QicActionType.GainTechnologyTile });

			ChooseTileBelow(g, Race.Terrans, ResearchTrackType.Science);

			g.Expect("Terrans level in Science", 3, ResearchLevel(g, Race.Terrans, ResearchTrackType.Science));
			ExpectPower(g, Race.Terrans, 0, 5, 3);
		}
	}
}
