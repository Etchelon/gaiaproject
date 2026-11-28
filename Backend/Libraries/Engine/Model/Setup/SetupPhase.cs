using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Setup
{
	public class SetupPhase
	{
		public SetupSubPhase SubPhase { get; set; } = SetupSubPhase.RandomizeResearchBoard;

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public AuctionState AuctionState { get; set; }

		public SetupPhase Clone()
		{
			return new SetupPhase
			{
				SubPhase = SubPhase,
				AuctionState = AuctionState?.Clone()
			};
		}
	}
}