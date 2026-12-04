using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Decisions;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.Races
{
	/// <summary>
	/// Steps the race tests share: a faction chosen by playing, its starting state checked against its faction board, its
	/// home planet type checked by the first mine of the setup (RB p.6, p.19), and small moves and counts.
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

		/// <summary>Checks that the race is at level 1 of each area given (none, one or more) and at level 0 of every other area.</summary>
		public static void ExpectResearchLevels(RuleGame g, Race race, params ResearchTrackType[] atLevelOne)
		{
			var advancements = g.Player(race).State.ResearchAdvancements;
			g.Expect($"{race} research areas", 6, advancements.Count);
			foreach (var advancement in advancements)
			{
				g.Expect($"{race} level in {advancement.Track}", atLevelOne.Contains(advancement.Track) ? 1 : 0, advancement.Steps);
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

		/// <summary>A starting mine of the setup on a hex.</summary>
		public static PlaceInitialStructureAction Mine(string hexId) => new() { TargetHexId = hexId };

		/// <summary>A Build a Mine action on a hex.</summary>
		public static ColonizePlanetAction MineOn(string hexId) => new() { TargetHexId = hexId };

		/// <summary>The power tokens a race has in its three areas and its Gaia area.</summary>
		public static int Tokens(RuleGame g, Race race)
		{
			var power = g.Player(race).State.Resources.Power;
			return power.Bowl1 + power.Bowl2 + power.Bowl3 + power.GaiaArea;
		}

		/// <summary>The race ends its turn and the other players pass for the round, so that the race plays on.</summary>
		public static RuleGame EndTurn(RuleGame g, Race race)
		{
			g.Play(race, new PassTurnAction());
			return PassUntilTurnOf(g, race);
		}

		/// <summary>
		/// Answers the income decisions of the next round, each income in the order listed, until the race has a decision of
		/// the type; fails if another player's decision of the Gaia phase comes first.
		/// </summary>
		public static T PlayToGaiaPhaseDecision<T>(RuleGame g, Race race) where T : PendingDecision
		{
			for (var answered = 0; answered < 10 && g.Player(race).Actions.PendingDecision is not T; answered++)
			{
				var active = g.ActiveRace;
				var pending = g.Player(active).Actions.PendingDecision;
				g.Expect($"{active} decision before {race} has {typeof(T).Name}", PendingDecisionType.SortIncomes, pending?.Type);
				var sort = (SortIncomesDecision)pending!;
				g.Play(active, new SortIncomesAction { SortedIncomes = Enumerable.Range(0, sort.PowerIncomes.Count + sort.PowerTokenIncomes.Count).ToList() });
			}
			var decision = g.Player(race).Actions.PendingDecision;
			g.Expect($"{race} decision", typeof(T).Name, decision?.GetType().Name);
			return (T)decision!;
		}
	}
}
