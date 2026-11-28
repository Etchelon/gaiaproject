using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Setup
{
	public class AuctionedRace
	{
		public Race Race { get; set; }
		public string PlayerId { get; set; }
		public int Bid { get; set; } = 0;

		public AuctionedRace Clone()
		{
			return new AuctionedRace
			{
				Race = Race,
				PlayerId = PlayerId,
				Bid = Bid,
			};
		}
	}
}