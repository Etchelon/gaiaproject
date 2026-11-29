using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.Races
{
	/// <summary>
	/// Steps the race tests share: a faction chosen by playing, its starting state checked against its faction board, its
	/// home planet type checked by the first mine of the setup (RB p.6, p.19).
	/// </summary>
	internal static class RaceSteps
	{
		/// <summary>A 2-player game with free choice in turn order (RB p.6, p.19), the first player having chosen the race.</summary>
		public static RuleGame ChosenFirst(Race race)
		{
			var g = RuleGame.StartWithoutRaces(2, new GameOptions { GameName = "Races", FactionSelectionMode = RaceSelectionMode.TurnOrder });
			g.PlayAs(RuleGame.SeatId(1), new SelectRaceAction { Race = race });
			return g;
		}

		/// <summary>Checks the ore, credits, knowledge and Q.I.C. a race has.</summary>
		public static void ExpectResources(RuleGame g, Race race, int ore, int credits, int knowledge, int qic)
		{
			var resources = g.Player(race).State.Resources;
			g.Expect($"{race} ore", ore, resources.Ores);
			g.Expect($"{race} credits", credits, resources.Credits);
			g.Expect($"{race} knowledge", knowledge, resources.Knowledge);
			g.Expect($"{race} Q.I.C.", qic, resources.Qic);
		}

		/// <summary>Checks the power tokens of areas I, II and III, and that the Gaia area is empty.</summary>
		public static void ExpectStartingPower(RuleGame g, Race race, int bowl1, int bowl2, int bowl3)
		{
			ExpectPower(g, race, bowl1, bowl2, bowl3);
			g.Expect($"{race} tokens in the Gaia area", 0, g.Player(race).State.Resources.Power.GaiaArea);
		}

		/// <summary>Checks that the race is at level 1 of the area given, if any, and at level 0 of every other area.</summary>
		public static void ExpectResearchLevels(RuleGame g, Race race, ResearchTrackType? atLevelOne)
		{
			var advancements = g.Player(race).State.ResearchAdvancements;
			g.Expect($"{race} research areas", 6, advancements.Count);
			foreach (var advancement in advancements)
			{
				g.Expect($"{race} level in {advancement.Track}", advancement.Track == atLevelOne ? 1 : 0, advancement.Steps);
			}
		}

		/// <summary>
		/// The race places the first starting mine of a game (RB p.19: on a planet of its home type): refused on the planet of
		/// another type, placed on the planet of its home type.
		/// </summary>
		public static void ExpectHomePlanet(Race race, Race other, string homeHexId, string otherTypeHexId)
		{
			var g = RuleGame.Start(race, other);

			g.Refuses(race, new PlaceInitialStructureAction { TargetHexId = otherTypeHexId }, "not of its native planet type");
			g.Play(race, new PlaceInitialStructureAction { TargetHexId = homeHexId });

			g.Expect($"structure on {homeHexId}", BuildingType.Mine, g.Hex(homeHexId).Buildings.Single().Type);
			g.Expect($"owner of the structure on {homeHexId}", g.Player(race).Id, g.Hex(homeHexId).Buildings.Single().PlayerId);
		}
	}
}
