using System.Linq;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.Logic.Entities.Effects
{
	public class AuctionEndedEffect : Effect
	{
		public override void ApplyTo(GaiaProjectGame game)
		{
			game.Players.ForEach(p =>
			{
				var auctionedRace = game.Setup.AuctionState.Auctions.Single(o => o.PlayerId == p.Id);
				var raceOrder = game.Setup.AuctionState.AvailableRaces.IndexOf(auctionedRace.Race) + 1;
				p.RaceId = auctionedRace.Race;
				p.State = Factory.InitialPlayerState(auctionedRace.Race, raceOrder, game.Options.StartingVPs, auctionedRace.Bid, expansion: game.Options.Expansion);
			});
			// Every faction is known now (LF p.8)
			TerraformingBoard.Assign(game);
			game.LogSystemMessage("All players have bid for a race.");
		}
	}
}
