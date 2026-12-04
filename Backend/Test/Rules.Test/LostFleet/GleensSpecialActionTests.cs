using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Races.RaceSteps;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The Gleens' special action of The Lost Fleet. LF p.11, "7) Special Actions": "The Space Giants and the Gleens each
	/// have a special action on their Exploration board that they can use once per round. You cannot combine this special
	/// action with another action. ... The Gleens' special action allows you to perform one of the following actions once:
	/// 'Build a Mine', 'Start a Gaia Project', or 'Explore a Lost Fleet Spaceship,' with your basic range increased by 2
	/// spaces. All the usual rules for performing the respective action still apply." LF art Races/Exploration/Gleens.webp:
	/// the red octagon of a special action with "+2" and the range arrow.
	///
	/// The games: Boards.LostFleet(2), the Gleens first with their starting mines on 1-8 and 2-10, a range of 1 and no Q.I.C.
	/// (RACE-GLEENS-01), the Terrans second on 1-7 and 3-16. The Desert planet 6outlined-15 is 3 spaces from 1-8, the Transdim
	/// planet 2-17 2 spaces from 2-10, the Ice planet 3-12 5 spaces from 2-10; the Eclipse (I5-0) is next to 1-8, the Twilight
	/// (I1-0) 3 spaces from 2-10, the T F Mars (I3-0) 4 spaces from 1-8 (BaseFactionStartTests).
	/// </summary>
	public class GleensSpecialActionTests
	{
		private const string ThreeAway = "6outlined-15";
		private const string TransdimTwoAway = "2-17";
		private const string IceFiveAway = "3-12";

		[Fact]
		[Trait("Rule", "LF-BASE-06")]
		public void AMineThreeSpacesAway()
		{
			var g = Start();
			var refusal = g.Refuses(Race.Gleens, MineOn(ThreeAway), "out of range");
			g.Expect("refused without an exception", true, refusal.Clean);

			g.Play(Race.Gleens, Special);
			g.Expect("Gleens' range boost", 2, g.Player(Race.Gleens).State.RangeBoost);
			g.Expect("Gleens' range", 3, g.Player(Race.Gleens).State.NavigationRange);

			var before = g.Player(Race.Gleens).State.Resources.Clone();
			g.Play(Race.Gleens, MineOn(ThreeAway));
			var after = g.Player(Race.Gleens).State.Resources;
			g.Expect($"the structure on {ThreeAway}", $"{BuildingType.Mine} of {g.Player(Race.Gleens).Id}", Structure(g, ThreeAway));
			// RB p.11: a mine costs 1 ore and 2 credits, and their home type needs no terraforming
			g.Expect("Gleens' ore spent", 1, before.Ores - after.Ores);
			g.Expect("Gleens' credits spent", 2, before.Credits - after.Credits);
			g.Expect("Gleens' Q.I.C.", 0, after.Qic);
			// The 2 are used up by the mine
			g.Expect("Gleens' range after the mine", 1, g.Player(Race.Gleens).State.NavigationRange);
		}

		[Fact]
		[Trait("Rule", "LF-BASE-06")]
		public void AGaiaProjectTwoSpacesAway()
		{
			// RB p.22: level 1 of Gaia Project gives a Gaiaformer
			var g = ResearchTo(Start(), Race.Gleens, ResearchTrackType.Gaiaformation, 0, 1);
			g.Edit(Race.Gleens, state => SetPower(state, 6, 0, 0));
			var refusal = g.Refuses(Race.Gleens, new StartGaiaProjectAction { HexId = TransdimTwoAway }, "not in range");
			g.Expect("refused without an exception", true, refusal.Clean);

			g.Play(Race.Gleens, Special);
			g.Play(Race.Gleens, new StartGaiaProjectAction { HexId = TransdimTwoAway });

			g.Expect($"the structure on {TransdimTwoAway}", $"{BuildingType.Gaiaformer} of {g.Player(Race.Gleens).Id}", Structure(g, TransdimTwoAway));
			// RB p.12: at level 1 a Gaia project moves 6 power tokens to the Gaia area
			g.Expect("Gleens' tokens in the Gaia area", 6, g.Player(Race.Gleens).State.Resources.Power.GaiaArea);
			// The 2 are used up by the Gaia project: their range is level 1 of Navigation's again (RB p.22)
			g.Expect("Gleens' range after the Gaia project", 1, g.Player(Race.Gleens).State.NavigationRange);
		}

		[Fact]
		[Trait("Rule", "LF-BASE-06")]
		[Trait("Rule", "LF-SHIP-12")]
		public void ASpaceshipThreeSpacesAway()
		{
			var g = Start().Edit(Race.Gleens, state => state.Points = 10);
			var refusal = g.Refuses(Race.Gleens, Explore(Spaceship.Twilight), "out of range");
			g.Expect("refused without an exception", true, refusal.Clean);

			g.Play(Race.Gleens, Special);
			g.Play(Race.Gleens, Explore(Spaceship.Twilight));

			g.Expect("shuttles on the Twilight", $"{g.Player(Race.Gleens).Id}:1", ShuttlesOn(g, Spaceship.Twilight));
			// LF p.9: a shuttle costs 5 VP
			g.Expect("Gleens' points", 5, g.Player(Race.Gleens).State.Points);
			g.Expect("Gleens' Q.I.C.", 0, g.Player(Race.Gleens).State.Resources.Qic);

			// LF p.9: Q.I.C. still add their range. The T F Mars is 4 spaces away: 1 + 2 from a Q.I.C. is 3, and 3 + 2 is 5
			var mars = Start().Edit(Race.Gleens, state =>
			{
				state.Points = 10;
				state.Resources.Qic = 1;
			});
			var tooFar = mars.Refuses(Race.Gleens, Explore(Spaceship.TFMars), "out of range");
			mars.Expect("refused without an exception", true, tooFar.Clean);

			mars.Play(Race.Gleens, Special);
			mars.Play(Race.Gleens, Explore(Spaceship.TFMars));

			mars.Expect("shuttles on the T F Mars", $"{mars.Player(Race.Gleens).Id}:1", ShuttlesOn(mars, Spaceship.TFMars));
			mars.Expect("Gleens' Q.I.C. after the range", 0, mars.Player(Race.Gleens).State.Resources.Qic);
		}

		[Fact]
		[Trait("Rule", "LF-BASE-06")]
		public void OnceARound()
		{
			var g = Start();
			g.Play(Race.Gleens, Special);
			g.Play(Race.Gleens, MineOn(ThreeAway));
			g.Play(Race.Gleens, new PassTurnAction());
			PassUntilTurnOf(g, Race.Gleens);

			var refusal = g.Refuses(Race.Gleens, Special, "already used");
			g.Expect("refused without an exception", true, refusal.Clean);

			// The special action comes back with the next round
			g.SkipToRound(2);
			PassUntilTurnOf(g, Race.Gleens);
			g.Play(Race.Gleens, Special);
			g.Expect("Gleens' range boost in round 2", 2, g.Player(Race.Gleens).State.RangeBoost);
		}

		[Fact]
		[Trait("Rule", "LF-BASE-07")]
		public void NothingElseUntilItsMoveIsMade()
		{
			var g = Start().Edit(Race.Gleens, state => state.Resources.Knowledge = 4);
			g.Play(Race.Gleens, Special);

			var research = g.Refuses(Race.Gleens, new ResearchTechnologyAction { TrackId = ResearchTrackType.Economy }, "explore the spaceship");
			g.Expect("research refused without an exception", true, research.Clean);
			var pass = g.Refuses(Race.Gleens, Pass(FreeBooster(g)), "explore the spaceship");
			g.Expect("passing refused without an exception", true, pass.Clean);

			// A free action is accepted and leaves the move owed
			g.Play(Race.Gleens, new ConversionsAction { Conversions = new List<Conversion> { Conversion.OreToCredit } });
			g.Expect("Gleens' moves after a free action", OwedMoves, Moves(g, Race.Gleens));

			// The usual rules still apply: 3-12 is 5 spaces away, beyond 1 + 2
			var far = g.Refuses(Race.Gleens, MineOn(IceFiveAway), "out of range");
			g.Expect("the far mine refused without an exception", true, far.Clean);
			g.Expect("Gleens' moves after the refusal", OwedMoves, Moves(g, Race.Gleens));
			g.Expect("Gleens' range boost after the refusal", 2, g.Player(Race.Gleens).State.RangeBoost);

			g.Play(Race.Gleens, MineOn(ThreeAway));
		}

		[Fact]
		[Trait("Rule", "LF-BASE-07")]
		public void NotAddedToAnotherAction()
		{
			// The author's call 2: neither is added to the other. RB p.23: the booster's action gives 3 more range
			var booster = WithTheRangeBooster();
			booster.Play(Race.Gleens, new UseRoundBoosterAction());
			var afterTheBooster = booster.Refuses(Race.Gleens, Special, "Your action is not over");
			booster.Expect("refused without an exception", true, afterTheBooster.Clean);
			booster.Expect("Gleens' range boost", 3, booster.Player(Race.Gleens).State.RangeBoost);

			var special = WithTheRangeBooster();
			special.Play(Race.Gleens, Special);
			var afterTheSpecial = special.Refuses(Race.Gleens, new UseRoundBoosterAction());
			special.Expect("refused without an exception", true, afterTheSpecial.Clean);
			special.Expect("Gleens' range boost", 2, special.Player(Race.Gleens).State.RangeBoost);

			// After the turn's action, the exploration of the Eclipse next to 1-8
			var explored = Start().Edit(Race.Gleens, state => state.Points = 10);
			explored.Play(Race.Gleens, Explore(Spaceship.Eclipse));
			var afterTheAction = explored.Refuses(Race.Gleens, Special, "already taken");
			explored.Expect("refused without an exception", true, afterTheAction.Clean);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void RefusedWithoutTheExpansionAndToAnotherFaction()
		{
			var baseGame = RuleGame.Start(Race.Gleens, Race.Terrans).SkipSetupWithDefaults();
			var inABaseGame = baseGame.Refuses(Race.Gleens, Special, "Lost Fleet");
			baseGame.Expect("refused without an exception", true, inABaseGame.Clean);

			var terrans = RuleGame.StartLostFleet(Race.Terrans, Race.Xenos).SkipSetupWithDefaults();
			var ofTheTerrans = terrans.Refuses(Race.Terrans, Special, "reserved");
			terrans.Expect("refused without an exception", true, ofTheTerrans.Clean);
		}

		// A game built without options is not a Lost Fleet game: the question is answered, not thrown. GameManager.CreateGame
		// never makes one, but a game can be built by hand without them, as Engine.Test builds its own (TestGameDataProvider)
		[Fact]
		[Trait("Kind", "Other")]
		public void AGameWithoutOptionsIsNotALostFleetGame()
		{
			Assert.False(BaseFactionChanges.HoldIn(new GaiaProjectGame()));
			Assert.False(BaseFactionChanges.HoldIn(new GaiaProjectGame { Options = new GameOptions() }));
			Assert.True(BaseFactionChanges.HoldIn(new GaiaProjectGame { Options = new GameOptions { Expansion = Expansion.LostFleet } }));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ARollbackReplaysTheSpecialAction()
		{
			// A rollback replays the stored moves from the game's start without validation, and nothing Edit arranged is in
			// that start: the Gleens explore with the 10 VP they start with
			var g = Start();
			g.Play(Race.Gleens, Special);
			g.Play(Race.Gleens, Explore(Spaceship.Twilight));
			var exploration = g.Game.Actions.Last().Id;
			g.Play(Race.Gleens, new PassTurnAction());
			g.Play(Race.Terrans, Pass(FreeBooster(g)));

			var rolledBack = g.GameAtAction(exploration);
			var gleens = rolledBack.Players.Single(p => p.RaceId == Race.Gleens);
			var twilight = rolledBack.BoardState.LostFleet.Ships.Single(s => s.Id == Spaceship.Twilight);
			g.Expect("shuttles on the Twilight", $"{gleens.Id}:1", string.Join(", ", twilight.Shuttles.Select(s => $"{s.PlayerId}:{s.Space}")));
			g.Expect("Gleens' points", 5, gleens.State.Points);
			g.Expect("Gleens' range boost", null, gleens.State.RangeBoost);
			g.Expect("Gleens' special action used", true, gleens.Actions.HasUsedRaceAction);
		}

		private static readonly string OwedMoves = string.Join(", ", ActionType.ColonizePlanet, ActionType.StartGaiaProject, ActionType.ExploreSpaceship);

		private static GleensBoostRangeAction Special => new();

		private static RuleGame Start()
		{
			return RuleGame.StartLostFleet(Race.Gleens, Race.Terrans).SkipSetupWithDefaults();
		}

		/// <summary>The default starting mines, the Gleens holding the range booster.</summary>
		private static RuleGame WithTheRangeBooster()
		{
			return RuleGame.StartLostFleet(Race.Gleens, Race.Terrans).SkipSetup(
				new Dictionary<Race, string[]>
				{
					[Race.Gleens] = new[] { "1-8", "2-10" },
					[Race.Terrans] = new[] { "1-7", "3-16" },
				},
				new Dictionary<Race, RoundBoosterType>
				{
					[Race.Gleens] = RoundBoosterType.BoostRangeGainPower,
					[Race.Terrans] = RoundBoosterType.GainOreGainKnowledge,
				});
		}

		private static ExploreSpaceshipAction Explore(Spaceship ship) => new() { Ship = ship };

		private static string ShuttlesOn(RuleGame g, Spaceship ship)
		{
			return string.Join(", ", g.Game.BoardState.LostFleet.Ships.Single(s => s.Id == ship).Shuttles.Select(s => $"{s.PlayerId}:{s.Space}"));
		}

		private static string Structure(RuleGame g, string hexId)
		{
			return string.Join(", ", g.Hex(hexId).Buildings.Select(b => $"{b.Type} of {b.PlayerId}"));
		}

		private static string Moves(RuleGame g, Race race) => string.Join(", ", g.Player(race).Actions.PossibleActions);
	}
}
