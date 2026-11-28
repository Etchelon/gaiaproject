using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	public class FiraksDowngradeResearchLabAction : PlayerAction
	{
		public override ActionType Type => ActionType.FiraksDowngradeResearchLab;
		public string HexId { get; set; }

		public override string ToString()
		{
			return $"downgrades research lab on hex {HexId}";
		}
	}
}