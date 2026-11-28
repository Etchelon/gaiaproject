using GaiaProject.Core.Model;
using GaiaProject.Engine.Model.Setup;
using GaiaProject.ViewModels;

namespace GaiaProject.Server.Games.Views;

public static partial class GameViews
{
	/// <summary>One entry per race up for auction, in order; the bidder's username comes from the profile.</summary>
	private static AuctionStateViewModel AuctionState(AuctionState auctionState, IReadOnlyDictionary<string, User?> users)
	{
		var order = 0;
		return new AuctionStateViewModel
		{
			AuctionedRaces = auctionState.AvailableRaces
				.Select(race =>
				{
					var auction = auctionState.Auctions.SingleOrDefault(o => o.Race == race);
					return new AuctionStateViewModel.AuctionViewModel
					{
						Order = order++,
						Race = race,
						PlayerUsername = auction?.PlayerId != null ? Profile(users, auction.PlayerId)?.Username : null,
						Points = auction?.Bid,
					};
				})
				.ToList(),
		};
	}
}
