using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Utils;
using Xunit;

namespace Engine.Test.Logic.Utils
{
	public class RaceUtilsTests
	{
		[Fact]
		public void InitialResearchSteps()
		{
			var races = Enum.GetValues(typeof(Race));
			foreach (var raceObj in races)
			{
				var race = (Race)raceObj;
				if (race == Race.None)
				{
					continue;
				}
				var initialSteps = RaceUtils.GetInitialResearchSteps(race);
				switch (race)
				{
					default:
						throw new Exception($"Race {race} not handled.");
					case Race.Geodens:
						Assert.Equal(new[] { ResearchTrackType.Terraformation }, initialSteps);
						break;
					case Race.Ambas:
					case Race.Gleens:
						Assert.Equal(new[] { ResearchTrackType.Navigation }, initialSteps);
						break;
					case Race.Xenos:
						Assert.Equal(new[] { ResearchTrackType.ArtificialIntelligence }, initialSteps);
						break;
					case Race.BalTaks:
					case Race.Terrans:
						Assert.Equal(new[] { ResearchTrackType.Gaiaformation }, initialSteps);
						break;
					case Race.HadschHallas:
						Assert.Equal(new[] { ResearchTrackType.Economy }, initialSteps);
						break;
					case Race.Nevlas:
						Assert.Equal(new[] { ResearchTrackType.Science }, initialSteps);
						break;
					case Race.Bescods:
					case Race.Firaks:
					case Race.Itars:
					case Race.Ivits:
					case Race.Lantids:
					case Race.Taklons:
						Assert.Empty(initialSteps);
						break;
					// LF art Races/Boards_original/Darkanians.webp: the only board with two areas at level 1
					case Race.Darkanians:
						Assert.Equal(new[] { ResearchTrackType.Navigation, ResearchTrackType.Economy }, initialSteps);
						break;
					case Race.Tinkeroids:
						Assert.Equal(new[] { ResearchTrackType.Science }, initialSteps);
						break;
					case Race.Moweyds:
						Assert.Equal(new[] { ResearchTrackType.Gaiaformation }, initialSteps);
						break;
					case Race.SpaceGiants:
						Assert.Equal(new[] { ResearchTrackType.Navigation }, initialSteps);
						break;
				}
			}
		}

		[Fact]
		public void RandomFactionsAreOnePerColourAndReachEveryFaction()
		{
			var drawn = new HashSet<Race>();
			for (var draw = 0; draw < 300; draw++)
			{
				var factions = RaceUtils.RandomizeRaces(4, Expansion.None);

				Assert.Equal(4, factions.Count);
				Assert.DoesNotContain(Race.None, factions);
				Assert.Equal(4, factions.Select(RaceUtils.GetColor).Distinct().Count());
				drawn.UnionWith(factions);
			}

			Assert.Equal(14, drawn.Count);
		}

		[Fact]
		public void ALostFleetDrawHoldsNoNewFaction()
		{
			// The four new factions (LF p.13) are not finished: no draw offers them
			var newFactions = new[] { Race.Darkanians, Race.Tinkeroids, Race.Moweyds, Race.SpaceGiants };
			for (var draw = 0; draw < 300; draw++)
			{
				var factions = RaceUtils.RandomizeRaces(2, Expansion.LostFleet);

				Assert.Equal(2, factions.Count);
				Assert.Empty(factions.Intersect(newFactions));
			}
		}
	}
}
