using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.Logic.Entities.Effects
{
	public class RaceSelectedEffect : Effect
	{
		public Race Race { get; }

		public RaceSelectedEffect(Race race)
		{
			Race = race;
		}

		public override void ApplyTo(GaiaProjectGame game)
		{
			if (game.Options.Auction)
			{
				game.Setup.AuctionState.AvailableRaces.Add(Race);
			}
			else
			{
				// In an auction game the race is only put up for auction: it is chosen when the auction ends
				game.RecordEvent(ActionId, new MoveEvent { Kind = MoveEventKind.RaceSelected, PlayerId = PlayerId, Race = Race });
				var player = game.GetPlayer(PlayerId);
				player.RaceId = Race;
				player.State = Factory.InitialPlayerState(Race, player.InitialOrder, game.Options.StartingVPs, expansion: game.Options.Expansion);
				// Once the last faction is chosen (LF p.8); nothing before
				TerraformingBoard.Assign(game);
			}
		}
	}
}