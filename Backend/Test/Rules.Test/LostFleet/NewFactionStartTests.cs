using System.Linq;
using GaiaProject.Engine.Enums;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Races.RaceSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The starting values of the four new factions (LF p.13; LF art Races/Boards_original), read before any setup move. The
	/// boards print values before the bonus of a starting level 1 (RB p.6): Navigation's level 1 adds 1 Q.I.C., Gaia Project's
	/// unlocks one Gaiaformer.
	/// </summary>
	public class NewFactionStartTests
	{
		[Fact]
		[Trait("Rule", "LF-FACTION-02")]
		public void TheDarkaniansStartWithTheirBoard()
		{
			// LF art Races/Boards_original/Darkanians.webp: 1 Q.I.C. printed under the name, level 1 of Navigation and of
			// Economy, 4 power tokens in area I and 2 in area II. The Q.I.C. is the printed 1 and 1 from Navigation's level 1
			var g = RuleGame.StartLostFleet(Race.Darkanians, Race.Terrans);

			// credits, ore and knowledge as the owner confirmed them (2026-12-05): BGA's picture is cut above the track
			ExpectResources(g, Race.Darkanians, ore: 7, credits: 15, knowledge: 3, qic: 2);
			ExpectStartingPower(g, Race.Darkanians, 4, 2, 0);
			ExpectResearchLevels(g, Race.Darkanians, ResearchTrackType.Navigation, ResearchTrackType.Economy);
			ExpectUnlockedGaiaformers(g, Race.Darkanians, 0);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-03")]
		public void TheTinkeroidsStartWithTheirBoard()
		{
			// LF art Races/Boards_original/Tinkeroids.webp: 15 credits, 4 ore and 2 knowledge on the track, 1 Q.I.C. printed
			// under the name, level 1 of Science, 4 power tokens in area I and 2 in area II
			var g = RuleGame.StartLostFleet(Race.Tinkeroids, Race.Terrans);

			ExpectResources(g, Race.Tinkeroids, ore: 4, credits: 15, knowledge: 2, qic: 1);
			ExpectStartingPower(g, Race.Tinkeroids, 4, 2, 0);
			ExpectResearchLevels(g, Race.Tinkeroids, ResearchTrackType.Science);
			ExpectUnlockedGaiaformers(g, Race.Tinkeroids, 0);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-04")]
		public void TheMoweydsStartWithTheirBoard()
		{
			// LF art Races/Boards_original/Moweyds.webp: 2 Q.I.C. printed under the name, level 1 of Gaia Project, 4 power
			// tokens in area I and 4 in area II. Gaia Project's level 1 unlocks one Gaiaformer (RB p.6)
			var g = RuleGame.StartLostFleet(Race.Moweyds, Race.Terrans);

			// credits, ore and knowledge as the owner confirmed them (2026-12-05): BGA's picture is cut above the track
			ExpectResources(g, Race.Moweyds, ore: 6, credits: 15, knowledge: 5, qic: 2);
			ExpectStartingPower(g, Race.Moweyds, 4, 4, 0);
			ExpectResearchLevels(g, Race.Moweyds, ResearchTrackType.Gaiaformation);
			ExpectUnlockedGaiaformers(g, Race.Moweyds, 1);
			g.Expect("Moweyds Gaiaformers available", 1, g.Player(Race.Moweyds).State.Gaiaformers.Count(gf => gf.Available));
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-05")]
		public void TheSpaceGiantsStartWithTheirBoard()
		{
			// LF art Races/Boards_original/SpaceGiants.webp: 15 credits, 6 ore and 3 knowledge on the track, 1 Q.I.C. printed
			// under the name, level 1 of Navigation, 4 power tokens in area I and 4 in area II. The Q.I.C. is the printed 1 and
			// 1 from Navigation's level 1
			var g = RuleGame.StartLostFleet(Race.SpaceGiants, Race.Terrans);

			ExpectResources(g, Race.SpaceGiants, ore: 6, credits: 15, knowledge: 3, qic: 2);
			ExpectStartingPower(g, Race.SpaceGiants, 4, 4, 0);
			ExpectResearchLevels(g, Race.SpaceGiants, ResearchTrackType.Navigation);
			ExpectUnlockedGaiaformers(g, Race.SpaceGiants, 0);
		}

		private static void ExpectUnlockedGaiaformers(RuleGame g, Race race, int unlocked)
		{
			g.Expect($"{race} Gaiaformers unlocked", unlocked, g.Player(race).State.Gaiaformers.Count(gf => gf.Unlocked));
		}
	}
}
