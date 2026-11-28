using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	public class ItarsBurnPowerForTechnologyTileAction : PlayerAction
	{
		public override ActionType Type => ActionType.ItarsBurnPowerForTechnologyTile;

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
		public bool Accepted { get; set; }

		public override string ToString()
		{
			return Accepted
				? "takes a technology tile by burning power from Gaia area"
				: "declines to burn power for a technology tile";
		}
	}
}