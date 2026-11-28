using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	public class StartGaiaProjectAction : PlayerAction
	{
		public override ActionType Type => ActionType.StartGaiaProject;
		public string HexId { get; set; }

		public override string ToString()
		{
			return $"starts a Gaia project on hex {HexId}";
		}
	}
}