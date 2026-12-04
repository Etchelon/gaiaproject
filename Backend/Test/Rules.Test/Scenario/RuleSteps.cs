using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Decisions;
using GaiaProject.Engine.Model.Players;

namespace Rules.Test.Scenario
{
	/// <summary>Small steps the rule tests share: arranging power, checking it, passing, researching, measuring income.</summary>
	public static class RuleSteps
	{
		/// <summary>Sets the power tokens of each area. A shortcut: no rule runs.</summary>
		public static void SetPower(PlayerState state, int bowl1, int bowl2, int bowl3, int gaiaArea = 0)
		{
			state.Resources.Power.Bowl1 = bowl1;
			state.Resources.Power.Bowl2 = bowl2;
			state.Resources.Power.Bowl3 = bowl3;
			state.Resources.Power.GaiaArea = gaiaArea;
		}

		/// <summary>Checks the power tokens of areas I, II and III.</summary>
		public static void ExpectPower(RuleGame g, Race race, int bowl1, int bowl2, int bowl3)
		{
			var power = g.Player(race).State.Resources.Power;
			g.Expect($"{race} tokens in area I", bowl1, power.Bowl1);
			g.Expect($"{race} tokens in area II", bowl2, power.Bowl2);
			g.Expect($"{race} tokens in area III", bowl3, power.Bowl3);
		}

		/// <summary>A pass taking the booster for the next round.</summary>
		public static PassAction Pass(RoundBoosterType booster) => new() { SelectedRoundBooster = booster };

		/// <summary>An upgrade of the structure on a hex to a building type.</summary>
		public static UpgradeExistingStructureAction UpgradeTo(string hexId, BuildingType type) => new()
		{
			TargetHexId = hexId,
			TargetBuildingType = type,
		};

		/// <summary>Answers a tech tile decision with the standard tile below a research area; returns the tile.</summary>
		public static StandardTechnologyTileType ChooseTileBelow(RuleGame g, Race race, ResearchTrackType track)
		{
			var tile = g.Game.BoardState.ResearchBoard.Tracks.Single(t => t.Id == track).StandardTiles.Type;
			g.Play(race, new ChooseTechnologyTileAction { TileId = (int)tile });
			return tile;
		}

		/// <summary>The first round booster nobody holds.</summary>
		public static RoundBoosterType FreeBooster(RuleGame g)
		{
			return g.Game.BoardState.RoundBoosters.AvailableRoundBooster.First(b => !b.IsTaken).Id;
		}

		/// <summary>The level of the race's token in a research area.</summary>
		public static int ResearchLevel(RuleGame g, Race race, ResearchTrackType track)
		{
			return g.Player(race).State.ResearchAdvancements.Single(a => a.Track == track).Steps;
		}

		/// <summary>
		/// The race researches an area from level from to level to, one step a turn at 4 knowledge each (RB p.15), and ends
		/// each turn; the other players pass whenever their turn comes, before the first step too, so that the race plays on.
		/// Level 5 needs a federation token on its green side (RB p.15), which the race is given. The knowledge and the token
		/// are shortcuts; each step is played. Level 5 of Navigation asks for the Lost Planet before the turn can end: take that
		/// step with a move of the test's own.
		/// </summary>
		public static RuleGame ResearchTo(RuleGame g, Race race, ResearchTrackType track, int from, int to)
		{
			g.Expect($"{race} level in {track} before researching", from, ResearchLevel(g, race, track));
			PassUntilTurnOf(g, race);
			for (var level = from + 1; level <= to; level++)
			{
				if (level == 5)
				{
					g.Edit(race, state => state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits)));
				}
				g.Edit(race, state => state.Resources.Knowledge = 4);
				g.Play(race, new ResearchTechnologyAction { TrackId = track });
				g.Play(race, new PassTurnAction());
				PassUntilTurnOf(g, race);
			}
			return g;
		}

		/// <summary>The other players pass with a free booster until it is the race's turn.</summary>
		public static RuleGame PassUntilTurnOf(RuleGame g, Race race)
		{
			while (g.ActiveRace != race)
			{
				g.Play(g.ActiveRace, Pass(FreeBooster(g)));
			}
			return g;
		}

		/// <summary>
		/// The race takes its turn's action (research, the 4 knowledge given) and ends its turn, then is offered power by a
		/// shortcut: out of its turn it is the active player again, for that decision only. The turn has passed to another
		/// player, which is checked.
		/// </summary>
		public static RuleGame OfferPowerOutOfTurn(RuleGame g, Race race)
		{
			g.Edit(race, state => state.Resources.Knowledge = 4);
			g.Play(race, new ResearchTechnologyAction { TrackId = ResearchTrackType.Economy });
			g.Play(race, new PassTurnAction());
			g.Expect($"{race} is the player whose turn it is", false, g.Game.CurrentPlayer?.RaceId == race);
			g.EditGame(game =>
			{
				var player = game.Players.Single(p => p.RaceId == race);
				player.Actions.MustTakeDecision(new ChargePowerDecision { Amount = 1 }.ForPlayer(player.Id));
			});
			return g;
		}

		/// <summary>
		/// What the next round's income gives the race (RB p.10). All its power tokens go to area I first, so that each power
		/// charged moves one token to area II. The race passes with the booster, the others with another free booster, and
		/// the next round's income decisions are answered as SkipToRound does. The race must not have passed yet.
		/// </summary>
		public static IncomeGained IncomeOfNextRound(RuleGame g, Race race, RoundBoosterType booster)
		{
			g.Edit(race, state => SetPower(state, 12, 0, 0));
			var before = g.Player(race).State.Resources.Clone();
			var round = g.Game.Rounds.CurrentRound;
			while (g.ActiveRace != race)
			{
				var other = g.Game.BoardState.RoundBoosters.AvailableRoundBooster.First(b => !b.IsTaken && b.Id != booster).Id;
				g.Play(g.ActiveRace, Pass(other));
			}
			g.Play(race, Pass(booster));
			g.SkipToRound(round + 1);
			var after = g.Player(race).State.Resources;
			return new IncomeGained(
				after.Ores - before.Ores,
				after.Credits - before.Credits,
				after.Knowledge - before.Knowledge,
				after.Qic - before.Qic,
				after.Power.Bowl2 + 2 * after.Power.Bowl3);
		}
	}

	/// <summary>Resources a round's income gave, and the power it charged.</summary>
	public record IncomeGained(int Ore, int Credits, int Knowledge, int Qic, int PowerCharged)
	{
		/// <summary>This income less another: what a source adds, when the other game lacks only that source.</summary>
		public IncomeGained Minus(IncomeGained other) =>
			new(Ore - other.Ore, Credits - other.Credits, Knowledge - other.Knowledge, Qic - other.Qic, PowerCharged - other.PowerCharged);
	}
}
