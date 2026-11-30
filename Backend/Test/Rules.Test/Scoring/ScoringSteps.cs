using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.Scoring
{
	/// <summary>
	/// The scoring chapter's games and steps. The 2-player game: Terrans and Taklons on the 2-player introductory map, the
	/// Terrans first, their starting mines on 1-7 and 3-16, the Taklons' on 1-6 and 2-11. The 4-player game: Terrans, Hadsch
	/// Hallas, Ambas and Geodens on the 3-4 player introductory map, starting mines on 10-13 and 3-16 (Terrans), 1-18 and 2-16
	/// (Hadsch Hallas), 2-11 and 6-6 (Ambas), 1-17 and 5-16 (Geodens).
	/// </summary>
	internal static class ScoringSteps
	{
		/// <summary>The races of the 4-player game, in turn order.</summary>
		public static readonly Race[] FourPlayers = { Race.Terrans, Race.HadschHallas, Race.Ambas, Race.Geodens };

		/// <summary>Boosters 1 to 5 of RB p.23: income and special actions only, no VP when passing.</summary>
		private static readonly RoundBoosterType[] NoPassVpBoosters =
		{
			RoundBoosterType.GainOreGainKnowledge,
			RoundBoosterType.GainCreditsGainQic,
			RoundBoosterType.GainPowerTokensGainOre,
			RoundBoosterType.TerraformActionGainCredits,
			RoundBoosterType.BoostRangeGainPower,
		};

		/// <summary>The 2-player game in round 1, with the board's round boosters chosen by default.</summary>
		public static RuleGame Start()
		{
			return RuleGame.Start(Race.Terrans, Race.Taklons).SkipSetupWithDefaults();
		}

		/// <summary>
		/// The 2-player game in round 1 with these five round boosters on the board (RB p.5: players + 3), an arrangement:
		/// the Terrans pick the first in the setup, the Taklons the second, the three others stay free.
		/// </summary>
		public static RuleGame StartWithBoosters(RoundBoosterType terrans, RoundBoosterType taklons, params RoundBoosterType[] free)
		{
			if (free.Length != 3)
			{
				throw new ArgumentException("A 2-player game has 5 round boosters", nameof(free));
			}
			var onBoard = new[] { terrans, taklons }.Concat(free).ToArray();
			return RuleGame.Start(Race.Terrans, Race.Taklons)
				.EditGame(game => game.BoardState.RoundBoosters.AvailableRoundBooster = onBoard
					.Select(id => new RoundBoosters.RoundBoosterTile { Id = id })
					.ToArray())
				.SkipSetup(
					new Dictionary<Race, string[]>
					{
						[Race.Terrans] = new[] { "1-7", "3-16" },
						[Race.Taklons] = new[] { "1-6", "2-11" },
					},
					new Dictionary<Race, RoundBoosterType> { [Race.Terrans] = terrans, [Race.Taklons] = taklons });
		}

		/// <summary>The 4-player game in round 1 with these final scoring tiles on the board.</summary>
		public static RuleGame StartFourPlayers(FinalScoringTileType first, FinalScoringTileType second)
		{
			return WithFinalTiles(RuleGame.Start(FourPlayers).SkipSetupWithDefaults(), first, second);
		}

		/// <summary>Puts these two final scoring tiles on the board. A shortcut: no rule runs.</summary>
		public static RuleGame WithFinalTiles(RuleGame g, FinalScoringTileType first, FinalScoringTileType second)
		{
			return g.EditGame(game =>
			{
				game.BoardState.ScoringBoard.FinalScoring1.Id = first;
				game.BoardState.ScoringBoard.FinalScoring2.Id = second;
			});
		}

		/// <summary>Puts a round scoring tile on the current round. A shortcut: no rule runs.</summary>
		public static RuleGame WithRoundTile(RuleGame g, RoundScoringTileType tile)
		{
			return g.EditGame(game => game.BoardState.ScoringBoard.ScoringTiles
				.Single(t => t.RoundNumber == game.Rounds.CurrentRound).Id = tile);
		}

		/// <summary>Fails unless the current round's scoring tile is this one.</summary>
		public static void ExpectRoundTile(RuleGame g, RoundScoringTileType tile)
		{
			var game = g.Game;
			var current = game.BoardState.ScoringBoard.ScoringTiles.Single(t => t.RoundNumber == game.Rounds.CurrentRound).Id;
			g.Expect($"scoring tile of round {game.Rounds.CurrentRound}", tile, current);
		}

		/// <summary>
		/// Plays to the action phase of round 6, every player passing round 5 with one of boosters 1 to 5, so that the passes
		/// of round 6 score no booster VP (RB p.23). Some such booster is always free: a player passing sees at most four of
		/// the five held, their own among them.
		/// </summary>
		public static RuleGame SkipToLastRound(RuleGame g)
		{
			var round = GaiaProjectGame.LastRound - 1;
			g.SkipToRound(round);
			while (g.Game.Rounds.CurrentRound == round)
			{
				var booster = g.Game.BoardState.RoundBoosters.AvailableRoundBooster
					.First(b => !b.IsTaken && NoPassVpBoosters.Contains(b.Id)).Id;
				g.Play(g.ActiveRace, Pass(booster));
			}
			return g.SkipToRound(GaiaProjectGame.LastRound);
		}

		/// <summary>
		/// Leaves every player with no credits, knowledge, ore or Q.I.C. and every power token of areas I to III in area I, so
		/// that the resource scoring of the game end (RB p.18) gives nothing. A shortcut: no rule runs.
		/// </summary>
		public static RuleGame EmptyResources(RuleGame g)
		{
			foreach (var player in g.Game.Players)
			{
				g.Edit(player.RaceId!.Value, state =>
				{
					var resources = state.Resources;
					resources.Credits = 0;
					resources.Knowledge = 0;
					resources.Ores = 0;
					resources.Qic = 0;
					var power = resources.Power;
					SetPower(state, power.Bowl1 + power.Bowl2 + power.Bowl3, 0, 0, power.GaiaArea);
				});
			}
			return g;
		}

		/// <summary>Fails unless every research token of the races is at level 2 or below: the research scoring (RB p.18) gives them nothing.</summary>
		public static void ExpectNoResearchScoring(RuleGame g, params Race[] races)
		{
			foreach (var race in races)
			{
				foreach (var track in Enum.GetValues<ResearchTrackType>())
				{
					g.Expect($"{race} at level 2 or below in {track}", true, ResearchLevel(g, race, track) <= 2);
				}
			}
		}

		/// <summary>
		/// Every player passes in round 6, the last, which ends the game (RB p.18); returns the VP each race gained from
		/// those passes and the final scoring.
		/// </summary>
		public static Dictionary<Race, int> PlayGameEnd(RuleGame g)
		{
			g.Expect("round of the last passes", GaiaProjectGame.LastRound, g.Game.Rounds.CurrentRound);
			var before = g.Game.Players.ToDictionary(p => p.RaceId!.Value, p => p.State.Points);
			while (!g.Game.Ended.HasValue)
			{
				g.Play(g.ActiveRace, new PassAction());
			}
			return g.Game.Players.ToDictionary(p => p.RaceId!.Value, p => p.State.Points - before[p.RaceId!.Value]);
		}

		/// <summary>Fails unless each race gained these VP at the game end.</summary>
		public static void ExpectGameEndVp(RuleGame g, Dictionary<Race, int> gained, params (Race Race, int Vp)[] expected)
		{
			foreach (var (race, vp) in expected)
			{
				g.Expect($"{race} VP of the game end", vp, gained[race]);
			}
		}

		/// <summary>A satellite of the race on an empty space, counted among the satellites it has built. A shortcut: no rule runs.</summary>
		public static RuleGame PlaceSatellite(RuleGame g, Race race, string hexId)
		{
			return g.EditGame(game =>
			{
				var player = game.Players.Single(p => p.RaceId == race);
				var hex = game.BoardState.Map.Hexes.Single(h => h.Id == hexId);
				if (hex.PlanetType.HasValue || hex.Buildings.Any())
				{
					throw new ArgumentException($"Hex {hexId} is no empty space", nameof(hexId));
				}
				hex.Buildings.Add(Building.Factory.Create(BuildingType.Satellite, player, hexId, null));
				player.State.Buildings.Satellites++;
			});
		}

		/// <summary>
		/// The Terrans research Navigation from level 0 to 5 (RuleSteps.ResearchTo: the others pass the round), place the Lost
		/// Planet on an empty space and end their turn. At the game end their level 5 scores 12 VP (RB p.18).
		/// </summary>
		public static RuleGame TerransTakeTheLostPlanet(RuleGame g, string hexId)
		{
			ResearchTo(g, Race.Terrans, ResearchTrackType.Navigation, 0, 4);
			g.Edit(Race.Terrans, state =>
			{
				state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits));
				state.Resources.Knowledge = 4;
			});
			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Navigation });
			g.Play(Race.Terrans, new PlaceLostPlanetAction { HexId = hexId });
			g.Play(Race.Terrans, new PassTurnAction());
			return g;
		}
	}
}
