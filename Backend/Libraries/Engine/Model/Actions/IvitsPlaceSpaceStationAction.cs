using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	public class IvitsPlaceSpaceStationAction : PlayerAction
	{
		public override ActionType Type => ActionType.IvitsPlaceSpaceStation;
		public string HexId { get; set; }

		public override string ToString()
		{
			return $"places a space station on hex {HexId}";
		}
	}
}