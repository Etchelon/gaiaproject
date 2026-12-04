using GaiaProject.Engine.Model;
using GaiaProject.ViewModels.Game;

namespace GaiaProject.Server.Games.Views;

public static partial class GameViews
{
	private const int LogsPageSize = 30;

	/// <summary>
	/// The last 30 groups of the game log, oldest first: what Game/{id} shows.
	/// </summary>
	private static List<GameLogViewModel> Logs(GaiaProjectGame game)
	{
		return LogGroups(game).TakeLast(LogsPageSize).ToList();
	}

	/// <summary>
	/// The groups of the game log after an action, oldest first: without an id, every group. With one, the groups after
	/// the last group whose own action id is at most that id (the system groups after it included), preceded by that
	/// group when one of its sub-logs has a later action id. When no group's id is at most that id, every group.
	/// </summary>
	public static List<GameLogViewModel> LogsAfter(GaiaProjectGame game, int? afterActionId)
	{
		var groups = LogGroups(game);
		if (afterActionId is not { } after)
		{
			return groups;
		}
		var last = groups.FindLastIndex(g => g.ActionId <= after);
		if (last < 0)
		{
			return groups;
		}
		var start = groups[last].SubLogs?.Any(sl => sl.ActionId > after) == true ? last : last + 1;
		return groups.Skip(start).ToList();
	}

	/// <summary>
	/// The game log, oldest first: adjacent entries of the same turn and action form one group (an entry without an action
	/// is a group of its own).
	/// </summary>
	public static List<GameLogViewModel> LogGroups(GaiaProjectGame game)
	{
		string FormatDate(DateTime date) => date.ToString("dd/MM/yyyy hh:mm");
		string GetPlayerUsername(string id) => game.GetPlayer(id)?.Username ?? "ERROR";
		// A row without a player (the neutral player of a final scoring card) has no name and no race
		GameSubLogViewModel SubLog(GameLog sl) => new()
		{
			Message = sl.Message,
			Timestamp = FormatDate(sl.Timestamp),
			Player = sl.PlayerId == null ? "" : GetPlayerUsername(sl.PlayerId),
			Race = sl.PlayerId == null ? null : sl.Race,
			ActionId = sl.ActionId,
			IsDecision = sl.IsDecision,
			Events = MoveEvents(sl.Events),
			Place = sl.Place,
			Points = sl.Points,
		};

		var logs = game.GameLogs;
		var ordered = logs.OrderBy(l => l.Timestamp).ToList();
		var uniqueActionId = -1;
		// The key is computed exactly once per entry, in order: it decrements the counter for an entry without an action
		var byTurn = new List<List<GameLog>>();
		string? lastKey = null;
		foreach (var log in ordered)
		{
			var key = $"{log.Turn ?? -1}_{(log.ActionId.HasValue ? log.ActionId.Value : uniqueActionId--)}";
			if (byTurn.Count == 0 || key != lastKey)
			{
				byTurn.Add([]);
			}
			byTurn[^1].Add(log);
			lastKey = key;
		}
		return byTurn.Select(g =>
			{
				var first = g.FirstOrDefault(l => l.Important) ?? g.First();
				if (first.IsSystem)
				{
					return new GameLogViewModel
					{
						IsSystem = true,
						Important = first.Important,
						Message = first.Message,
						Timestamp = FormatDate(first.Timestamp),
						// a card's rows (a final scoring step); null for any other system log
						SubLogs = first.SubLogs?.Select(SubLog).ToList(),
						Events = MoveEvents(first.Events),
					};
				}

				var subLogs = (first.SubLogs ?? [])
					.Concat(g.Skip(1).SelectMany(sl =>
					{
						var ret = new List<GameLog> { sl };
						return sl.SubLogs != null
							? ret.Concat(sl.SubLogs)
							: ret;
					}));
				return new GameLogViewModel
				{
					IsSystem = false,
					Important = first.Important,
					Message = first.Message,
					Timestamp = FormatDate(first.Timestamp),
					Turn = first.Turn,
					ActionId = first.ActionId,
					Player = GetPlayerUsername(first.PlayerId),
					Race = first.Race,
					SubLogs = subLogs.Select(SubLog).ToList(),
					IsDecision = first.IsDecision,
					Events = MoveEvents(first.Events),
				};
			})
			.ToList();
	}

	private static List<MoveEventViewModel> MoveEvents(List<MoveEvent>? events)
	{
		return events?.Select(e => new MoveEventViewModel
		{
			Kind = e.Kind,
			PlayerId = e.PlayerId,
			HexId = e.HexId,
			OtherHexId = e.OtherHexId,
			HexIds = e.HexIds?.ToList(),
			SatelliteHexIds = e.SatelliteHexIds?.ToList(),
			Building = e.Building,
			FromBuilding = e.FromBuilding,
			Track = e.Track,
			FromLevel = e.FromLevel,
			ToLevel = e.ToLevel,
			Tile = e.Tile,
			Advanced = e.Advanced,
			CoveredTile = e.CoveredTile,
			Token = e.Token,
			Space = e.Space,
			SpaceId = e.SpaceId,
			Booster = e.Booster,
			Resource = e.Resource,
			Amount = e.Amount,
			Temporary = e.Temporary,
			From = e.From,
			To = e.To,
			VpPaid = e.VpPaid,
			Race = e.Race,
			Source = e.Source,
			Artifact = e.Artifact,
		})
		.ToList() ?? [];
	}
}
