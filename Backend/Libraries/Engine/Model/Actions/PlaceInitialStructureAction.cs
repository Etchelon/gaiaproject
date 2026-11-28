using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	public class PlaceInitialStructureAction : PlayerAction
	{
		public override ActionType Type => ActionType.PlaceInitialStructure;
		public string TargetHexId { get; set; }

		public override string ToString()
		{
			return $"places its initial structure on hex {TargetHexId}";
		}
	}
}