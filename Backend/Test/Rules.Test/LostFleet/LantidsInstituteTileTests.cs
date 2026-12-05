using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Entities.Effects.Gains;
using GaiaProject.Engine.Logic.LostFleet;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Races.RaceSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The Lantids' adjustment tile of The Lost Fleet. LF p.8: "If the Lantids faction has been chosen and there are fewer
	/// than 4 players, take the corresponding adjustment tile and use it to cover their Planetary Institute ability. (The
	/// solo/2-player side of the tile gives the Lantids 2 knowledge both when adding a mine to a colonized planet and when
	/// they build a mine on their home planet type, even if they do not use their faction ability. The 3-player side of the
	/// tile allows them to charge 1 additional power when adding a mine to a colonized planet.)" LF art
	/// Boards/Overlays/LantidsInstitute2P.webp and LantidsInstitute3P.webp.
	///
	/// The side is tested as a function of the number of players and in created games: the solo/2-player side solo and with
	/// 2 players, the 3-player side with 3, no tile with 4. What a mine gives is tested as a function of the side and of what
	/// the mine is, and on the solo/2-player side also in played games.
	///
	/// The games: Boards.LostFleet(2), the Lantids first on 1-7 and 3-16, the Xenos on 1-8, 2-10 and 3-18. The Terra planet
	/// 4-15 is 5 spaces from 3-16, the Desert planet 3-18 1 space, the Titanium planet 4-0 1 space (BaseFactionStartTests).
	/// </summary>
	public class LantidsInstituteTileTests
	{
		private const string TerraFiveAway = "4-15";
		private const string XenosMineNextDoor = "3-18";
		private const string TitaniumNextDoor = "4-0";

		[Theory]
		[Trait("Rule", "LF-BASE-08")]
		[InlineData(Expansion.LostFleet, 2, LantidsInstituteSide.SoloAndTwoPlayers)]
		[InlineData(Expansion.LostFleet, 3, LantidsInstituteSide.ThreePlayers)]
		[InlineData(Expansion.LostFleet, 4, null)]
		[InlineData(Expansion.None, 2, null)]
		[InlineData(Expansion.None, 3, null)]
		[InlineData(Expansion.None, 4, null)]
		public void TheSideByTheNumberOfPlayers(Expansion expansion, int players, LantidsInstituteSide? side)
		{
			Assert.Equal(side, BaseFactionChanges.LantidsInstituteTile(expansion, players));
		}

		[Fact]
		[Trait("Rule", "LF-BASE-08")]
		public void TheSoloGameUsesTheSoloSide()
		{
			// The author's call 5: the Automa is one of the players, as the tile's name says
			var solo = RuleGame.StartLostFleetSolo(Race.Lantids, Race.Itars).Game;
			Assert.Equal(2, solo.Players.Count);
			Assert.Equal(LantidsInstituteSide.SoloAndTwoPlayers, BaseFactionChanges.LantidsInstituteTile(solo));

			Assert.Equal(LantidsInstituteSide.SoloAndTwoPlayers, BaseFactionChanges.LantidsInstituteTile(Start().Game));
			Assert.Null(BaseFactionChanges.LantidsInstituteTile(RuleGame.Start(Race.Lantids, Race.Xenos).Game));
		}

		[Fact]
		[Trait("Rule", "LF-BASE-08")]
		public void TheLantidsUseTheirThreePlayerTileWithThreePlayersAndNoneWithFour()
		{
			// LF p.8: the tile is for fewer than 4 players, its 3-player side with 3
			var three = RuleGame.StartLostFleet(Race.Lantids, Race.Xenos, Race.Bescods).Game;
			var four = RuleGame.StartLostFleet(Race.Lantids, Race.Xenos, Race.Bescods, Race.HadschHallas).Game;

			Assert.Equal(3, three.Players.Count);
			Assert.Equal(LantidsInstituteSide.ThreePlayers, BaseFactionChanges.LantidsInstituteTile(three));
			Assert.Equal(4, four.Players.Count);
			Assert.Null(BaseFactionChanges.LantidsInstituteTile(four));
		}

		[Fact]
		[Trait("Rule", "LF-BASE-09")]
		public void AMineOnATerraPlanetGivesTwoKnowledge()
		{
			// Terra, their home type, 5 spaces from 3-16: a range of 1 and 2 Q.I.C. (RB p.11)
			var g = WithInstitute(Start());

			g.Play(Race.Lantids, MineOn(TerraFiveAway));

			g.Expect("Lantids knowledge", 2, g.Player(Race.Lantids).State.Resources.Knowledge);
			g.Expect("Lantids Q.I.C.", 0, g.Player(Race.Lantids).State.Resources.Qic);
		}

		[Fact]
		[Trait("Rule", "LF-BASE-09")]
		public void AMineBesideAnotherPlayersGivesTwoKnowledge()
		{
			var g = WithInstitute(Start());

			g.Play(Race.Lantids, MineOn(XenosMineNextDoor));

			g.Expect("Lantids knowledge", 2, g.Player(Race.Lantids).State.Resources.Knowledge);
		}

		[Fact]
		[Trait("Rule", "LF-BASE-09")]
		public void NoOtherMineAndNoMineWithoutTheInstituteGivesAny()
		{
			// A planet of nobody's, not their home type (the Xenos' offer to charge power is left unanswered)
			var g = WithInstitute(Start());
			g.Play(Race.Lantids, MineOn(TitaniumNextDoor));
			g.Expect("Lantids knowledge after a mine on Titanium", 0, g.Player(Race.Lantids).State.Resources.Knowledge);

			// The tile covers the institute: without it a Terra planet gives nothing
			var withoutInstitute = WithResources(Start());
			withoutInstitute.Play(Race.Lantids, MineOn(TerraFiveAway));
			withoutInstitute.Expect("Lantids knowledge without the institute", 0, withoutInstitute.Player(Race.Lantids).State.Resources.Knowledge);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void AMineThatIsBothGivesTwoOnce()
		{
			// The author's call 4: a mine beside another player's on a Terra planet gives 2 knowledge, not 4
			var g = WithInstitute(Start()).PlaceBuilding(Race.Xenos, TerraFiveAway, BuildingType.Mine);

			g.Play(Race.Lantids, MineOn(TerraFiveAway));

			g.Expect("Lantids knowledge", 2, g.Player(Race.Lantids).State.Resources.Knowledge);
		}

		[Fact]
		[Trait("Rule", "LF-BASE-10")]
		public void TheThreePlayerSideAlsoChargesOnePower()
		{
			var beside = BaseFactionChanges.LantidsInstituteGains(LantidsInstituteSide.ThreePlayers, besideAnotherPlayer: true, onHomePlanetType: false);
			Assert.Collection(beside,
				e => Assert.Equal(2, Assert.IsType<ResourcesGain>(e).Knowledge),
				e => Assert.Equal(1, Assert.IsType<PowerGain>(e).Power));

			// Review Focus 5: the 3-player side gives nothing for the home type
			Assert.Empty(BaseFactionChanges.LantidsInstituteGains(LantidsInstituteSide.ThreePlayers, besideAnotherPlayer: false, onHomePlanetType: true));
		}

		[Theory]
		[Trait("Kind", "Other")]
		[InlineData(LantidsInstituteSide.SoloAndTwoPlayers, true, false, 2, 0)]
		[InlineData(LantidsInstituteSide.SoloAndTwoPlayers, false, true, 2, 0)]
		[InlineData(LantidsInstituteSide.SoloAndTwoPlayers, true, true, 2, 0)]
		[InlineData(LantidsInstituteSide.SoloAndTwoPlayers, false, false, 0, 0)]
		[InlineData(LantidsInstituteSide.ThreePlayers, true, true, 2, 1)]
		[InlineData(LantidsInstituteSide.ThreePlayers, false, false, 0, 0)]
		[InlineData(null, true, false, 2, 0)]
		[InlineData(null, true, true, 2, 0)]
		[InlineData(null, false, true, 0, 0)]
		[InlineData(null, false, false, 0, 0)]
		public void TheGainsOfEverySide(LantidsInstituteSide? tile, bool beside, bool home, int knowledge, int power)
		{
			var effects = BaseFactionChanges.LantidsInstituteGains(tile, beside, home);

			var resources = effects.OfType<ResourcesGain>().ToList();
			var powers = effects.OfType<PowerGain>().ToList();
			Assert.Equal(effects.Count, resources.Count + powers.Count);
			Assert.True(resources.Count <= 1, "at most one gain of knowledge");
			Assert.True(powers.Count <= 1, "at most one gain of power");
			Assert.Equal(knowledge, resources.Sum(r => r.Knowledge));
			Assert.Equal(power, powers.Sum(p => p.Power));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ABaseGameKeepsTheBoardsOwnAbility()
		{
			// Review Focus 1: on the base board 4-15 is 3 spaces from 3-16, so the Lantids' own Q.I.C. is enough.
			// RACE-LANTIDS-10 keeps proving the 2 knowledge of a mine beside another player's
			var g = RuleGame.Start(Race.Lantids, Race.Xenos).SkipSetupWithDefaults()
				.PlaceBuilding(Race.Lantids, "1-7", BuildingType.PlanetaryInstitute)
				.Edit(Race.Lantids, state =>
				{
					state.Resources.Ores = 15;
					state.Resources.Credits = 30;
					state.Resources.Knowledge = 0;
				});

			g.Play(Race.Lantids, MineOn(TerraFiveAway));

			g.Expect($"the structure on {TerraFiveAway}", BuildingType.Mine, g.Hex(TerraFiveAway).Buildings.Single(b => b.PlayerId == g.Player(Race.Lantids).Id).Type);
			g.Expect("Lantids knowledge", 0, g.Player(Race.Lantids).State.Resources.Knowledge);
		}

		private static RuleGame Start()
		{
			return RuleGame.StartLostFleet(Race.Lantids, Race.Xenos).SkipSetupWithDefaults();
		}

		/// <summary>The Lantids' planetary institute on 1-7, and enough to build any mine of these tests.</summary>
		private static RuleGame WithInstitute(RuleGame g)
		{
			return WithResources(g.PlaceBuilding(Race.Lantids, "1-7", BuildingType.PlanetaryInstitute));
		}

		/// <summary>15 ore, 30 credits, 2 Q.I.C. and no knowledge for the Lantids.</summary>
		private static RuleGame WithResources(RuleGame g)
		{
			return g.Edit(Race.Lantids, state =>
			{
				state.Resources.Ores = 15;
				state.Resources.Credits = 30;
				state.Resources.Qic = 2;
				state.Resources.Knowledge = 0;
			});
		}
	}
}
