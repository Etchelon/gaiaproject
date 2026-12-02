using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using GaiaProject.Common.Reflection;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Logic.Entities.Effects.Costs;
using GaiaProject.Engine.Logic.Entities.Effects.Gains;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Rounds;
using GaiaProject.Engine.Model.Setup;

namespace GaiaProject.Engine.Model
{
	public class GaiaProjectGame
	{
		public string Id { get; set; }

		public const int LastRound = 6;

		public string Name { get; set; }
		// The readable, unique web address of this game
		public string Slug { get; set; }
		// Id of the User that created this game
		public string CreatedBy { get; set; }
		public DateTime Created { get; set; }
		public DateTime? Ended { get; set; }
		public List<PlayerInGame> Players { get; set; }
		public GamePhase CurrentPhaseId { get; set; }
		public GameOptions Options { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public BoardState BoardState { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public SetupPhase Setup { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public RoundsPhase Rounds { get; set; }

		public int CurrentTurn { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public List<PlayerAction> Actions = new List<PlayerAction>();

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public List<GameLog> GameLogs { get; set; } = new List<GameLog>();

		public string CurrentPlayerId => CurrentPlayer?.Id;

		public PlayerInGame CurrentPlayer => Players.SingleOrDefault(p => p.Actions.IsCurrentPlayer);

		public string ActivePlayerId => PendingDecisions.FirstOrDefault()?.PlayerId
			?? CurrentPlayerId;

		public PlayerInGame ActivePlayer => Players.SingleOrDefault(p => p.Id == ActivePlayerId);

		public IEnumerable<PendingDecision> PendingDecisions => Players
			.Where(p => p.Actions.ActivationState == ActivationState.WaitingForDecision)
			.OrderBy(p => TurnOrderUtils.GetTurnOrderRelativeTo(p.Id, CurrentPlayerId, this))
			.Select(p => p.Actions.PendingDecision)
			.Where(pd => pd != null);

		/// <summary>
		/// The id of the latest action in the log, a decision's included; null when no action was logged
		/// </summary>
		public int? LatestActionId => GameLogs
			.SelectMany(gl => (gl.SubLogs ?? new List<GameLog>()).Prepend(gl))
			.Max(gl => gl.ActionId);

		#region Logs (new)

		/// <summary>
		/// Files an event on the log of the action that caused it: a move's top-level log, or a decision's own sub-log.
		/// Without an action (upkeep), on the last important system log. Dropped when no log fits.
		/// </summary>
		public void RecordEvent(int? actionId, MoveEvent evt)
		{
			var log = actionId.HasValue
				? GameLogs.FirstOrDefault(gl => gl.ActionId == actionId)
					// FirstOrDefault, never Single: a move's gain and cost sub-logs carry the same id as a decision's
					?? GameLogs.SelectMany(gl => gl.SubLogs ?? new List<GameLog>()).FirstOrDefault(sl => sl.IsDecision && sl.ActionId == actionId)
					// An action that is not logged, such as PassTurn
					?? GameLogs.LastOrDefault(gl => gl.ActionId.HasValue)
				: GameLogs.LastOrDefault(gl => gl.IsSystem && gl.Important);
			if (log == null)
			{
				return;
			}
			(log.Events ??= new List<MoveEvent>()).Add(evt);
		}

		private void AddGameLog(GameLog log)
		{
			// The log of the action itself, or else the move whose sub-log is the decision with that action id
			var parentLog = log.ActionId > 0
				? GameLogs.SingleOrDefault(gl => gl.ActionId == log.ActionId)
					?? GameLogs.FirstOrDefault(gl => gl.SubLogs?.Any(sl => sl.ActionId == log.ActionId) == true)
				: null;
			if (parentLog != null)
			{
				(parentLog.SubLogs ?? (parentLog.SubLogs = new List<GameLog>())).Add(log);
				return;
			}
			GameLogs.Add(log);
		}

		private GameLog LogForPlayer(string playerId, string message, int? actionId = null)
		{
			var player = GetPlayer(playerId);
			return new GameLog
			{
				Turn = CurrentTurn,
				Timestamp = DateTime.Now,
				Message = message,
				ActionId = actionId,
				PlayerId = playerId,
				Race = player.RaceId,
			};
		}

		public void LogSystemMessage(string message, bool important = false)
		{
			var log = new GameLog
			{
				Timestamp = DateTime.Now,
				Message = message,
				Important = important
			};
			AddGameLog(log);
		}

		/// <summary>
		/// A system card (a final scoring step): a top-level system log, not important, whose rows are its sub-logs.
		/// Returned so the caller adds the rows and the events once the step is scored.
		/// </summary>
		public GameLog LogSystemCard(string message)
		{
			var card = new GameLog
			{
				Timestamp = DateTime.Now,
				Message = message,
				SubLogs = new List<GameLog>(),
			};
			GameLogs.Add(card);
			return card;
		}

		public void LogAction(PlayerAction action)
		{
			var message = action.ToString();
			var log = LogForPlayer(action.PlayerId, message, action.Id);
			log.IsDecision = action.Type.HasAttributeOfType<DecisionAttribute>();

			if (action.SpawnedFromActionId.HasValue)
			{
				var parentLog = GameLogs.Single(gl => gl.ActionId == action.SpawnedFromActionId.Value);
				(parentLog.SubLogs ?? (parentLog.SubLogs = new List<GameLog>())).Add(log);
				return;
			}

			GameLogs.Add(log);
		}

		public void LogEffect(Effect effect, string message)
		{
			if (!effect.Loggable)
			{
				return;
			}
			var log = LogForPlayer(effect.PlayerId, message, effect.ActionId);
			AddGameLog(log);
		}

		public void LogGain(Gain gain)
		{
			LogEffect(gain, $"gains {gain}");
		}

		public void LogCost(Cost cost)
		{
			LogEffect(cost, $"spends {cost}");
		}

		public void LogPowerReturnsInGaiaPhase(PlayerInGame player, int power, bool hasMovedBrainstone)
		{
			var message = $"moves {power} power {(hasMovedBrainstone ? " and brainstone" : "")} from Gaia Area to Bowl {(player.RaceId == Race.Terrans ? 2 : 1)}";
			var log = LogForPlayer(player.Id, message);
			AddGameLog(log);
		}

		public void LogPlayerMessage(PlayerInGame player, string message)
		{
			var log = LogForPlayer(player.Id, message);
			AddGameLog(log);
		}

		#endregion

		public GaiaProjectGame Clone()
		{
			return new GaiaProjectGame
			{
				Id = Id,
				Name = Name,
				Slug = Slug,
				CreatedBy = CreatedBy,
				Created = Created,
				Ended = Ended,
				Players = Players.Select(p => p.Clone()).ToList(),
				CurrentPhaseId = CurrentPhaseId,
				Options = Options?.Clone(),
				BoardState = BoardState?.Clone(),
				Setup = Setup?.Clone(),
				Rounds = Rounds?.Clone(),
				Actions = Actions.ToList(),
				GameLogs = GameLogs.Select(l => l.Clone()).ToList(),
				CurrentTurn = CurrentTurn,
			};
		}

		public PlayerInGame GetPlayer(string id)
		{
			return Players.Single(p => p.Id == id);
		}
	}
}