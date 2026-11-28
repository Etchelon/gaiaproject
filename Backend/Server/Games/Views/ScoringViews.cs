using GaiaProject.Core.Model;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;
using GaiaProject.ViewModels.Board;

namespace GaiaProject.Server.Games.Views;

public static partial class GameViews
{
	private static ScoringBoardViewModel ScoringBoard(ScoringBoard board, GaiaProjectGame game, IReadOnlyDictionary<string, User?> users)
	{
		return new ScoringBoardViewModel
		{
			ScoringTiles = (board.ScoringTiles ?? [])
				.Select(t => new ScoringTileViewModel { TileId = t.Id, RoundNumber = t.RoundNumber, Inactive = IsInactive(t, game) })
				.ToList(),
			FinalScoring1 = board.FinalScoring1 is { } first ? FinalScoring(first, game, users) : null,
			FinalScoring2 = board.FinalScoring2 is { } second ? FinalScoring(second, game, users) : null,
		};
	}

	/// <summary>A round scoring tile is inactive once its round is over; none is during the setup.</summary>
	private static bool IsInactive(ScoringTile tile, GaiaProjectGame game)
	{
		if (game.CurrentPhaseId == GamePhase.Setup)
		{
			return false;
		}
		return game.Rounds.CurrentRound > tile.RoundNumber;
	}

	private static FinalScoringStateViewModel FinalScoring(FinalScoringState state, GaiaProjectGame game, IReadOnlyDictionary<string, User?> users)
	{
		return new FinalScoringStateViewModel
		{
			TileId = state.Id,
			Players = (state.Players ?? [])
				.Select(ps => new FinalScoringStateViewModel.PlayerFinalScoringStatusViewModel
				{
					Player = PlayerInfo(game.Players.First(p => p.Id == ps.PlayerId), game.ActivePlayerId, users),
					Count = ps.Count,
					Points = ps.Points,
				})
				.ToList(),
		};
	}
}
