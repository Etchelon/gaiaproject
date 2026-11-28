using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	public class ColonizePlanetAction : PlayerAction
	{
		public override ActionType Type => ActionType.ColonizePlanet;
		public string TargetHexId { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
		public bool AndPass { get; set; }

		public override string ToString()
		{
			return $"builds a mine on hex {TargetHexId}";
		}
	}
}