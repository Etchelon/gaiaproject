using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Players
{
	public class RoundBooster
	{
		public RoundBoosterType Id { get; set; }
		public bool Used { get; set; }

		public bool HasAction => Id == RoundBoosterType.BoostRangeGainPower
								 || Id == RoundBoosterType.TerraformActionGainCredits
								 || Id == RoundBoosterType.GaiaProjectActionGainPower;

		public RoundBooster Clone()
		{
			return new RoundBooster
			{
				Id = Id,
				Used = Used
			};
		}
	}
}