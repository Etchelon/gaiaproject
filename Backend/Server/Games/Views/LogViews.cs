using GaiaProject.Engine.Model;
using GaiaProject.ViewModels.Game;

namespace GaiaProject.Server.Games.Views;

public static partial class GameViews
{
	private const int LogsPageSize = 30;

	/// <summary>
	/// The game log, oldest first: adjacent entries of the same turn and action form one group (an entry without an action
	/// is a group of its own), and only the last 30 groups are kept.
	/// </summary>
	private static List<GameLogViewModel> Logs(GaiaProjectGame game)
	{
		string FormatDate(DateTime date) => date.ToString("dd/MM/yyyy hh:mm");
		string GetPlayerUsername(string id) => game.GetPlayer(id)?.Username ?? "ERROR";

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
					SubLogs = subLogs.Select(sl => new GameSubLogViewModel
					{
						Message = sl.Message,
						Timestamp = FormatDate(sl.Timestamp),
						Player = GetPlayerUsername(sl.PlayerId),
						Race = sl.Race,
					})
					.ToList(),
				};
			})
			.TakeLast(LogsPageSize)
			.ToList();
	}
}
