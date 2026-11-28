using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;
using GaiaProject.ViewModels.Board;

namespace GaiaProject.Server.Games.Views;

public static partial class GameViews
{
	private static ResearchBoardViewModel ResearchBoard(ResearchBoard board, GaiaProjectGame game)
	{
		return new ResearchBoardViewModel
		{
			Tracks = (board.Tracks ?? []).Select(t => ResearchTrack(t, game)).ToList(),
			FreeStandardTiles = (board.FreeStandardTiles ?? []).Select(TechnologyTilePile).ToList(),
			PowerActions = (board.PowerActions ?? [])
				.Select(a => new PowerActionSpaceViewModel { Type = a.Type, IsAvailable = a.IsAvailable })
				.ToList(),
			QicActions = (board.QicActions ?? [])
				.Select(a => new QicActionSpaceViewModel { Type = a.Type, IsAvailable = a.IsAvailable })
				.ToList(),
		};
	}

	private static ResearchTrackViewModel ResearchTrack(ResearchTrack track, GaiaProjectGame game)
	{
		return new ResearchTrackViewModel
		{
			Id = track.Id,
			Players = ResearchTrackPlayers(track, game),
			StandardTiles = track.StandardTiles is { } pile ? TechnologyTilePile(pile) : null,
			AdvancedTileType = track.IsAdvancedTileAvailable ? track.AdvancedTileType : null,
			Federation = track.IsFederationTokenAvailable ? track.Federation : null,
			LostPlanet = track.IsLostPlanetAvailable,
		};
	}

	/// <summary>The players who have picked a faction, with their steps on this track.</summary>
	private static List<PlayerAdvancementViewModel> ResearchTrackPlayers(ResearchTrack track, GaiaProjectGame game)
	{
		var trackId = track.Id;
		return game.Players
			.Where(p => p.State != null)
			.SelectMany(p => p.State.ResearchAdvancements
				.Where(adv => adv.Track == trackId)
				// If races haven't been picked yet, display nothing
				.Select(adv => p.RaceId.HasValue
					? new PlayerAdvancementViewModel { RaceId = p.RaceId.Value, Steps = adv.Steps }
					: null))
			.OfType<PlayerAdvancementViewModel>()
			.ToList();
	}

	private static StandardTechnologyTileStackViewModel TechnologyTilePile(TechnologyTilePile pile)
	{
		return new StandardTechnologyTileStackViewModel
		{
			Type = pile.Type,
			Total = pile.Total,
			Remaining = pile.Remaining,
		};
	}
}
