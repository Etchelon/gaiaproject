using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	public class PlaceLostPlanetAction : PlayerAction
	{
		public override ActionType Type => ActionType.PlaceLostPlanet;
		public string HexId { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
		public bool AndPass { get; set; }

		public override string ToString()
		{
			return $"discovers the Lost Planet on hex {HexId}";
		}
	}
}