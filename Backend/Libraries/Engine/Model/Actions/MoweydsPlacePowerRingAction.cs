using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	/// <summary>The action of the Moweyds' planetary institute (LF p.13): a power ring on a planet of theirs.</summary>
	public class MoweydsPlacePowerRingAction : PlayerAction
	{
		public override ActionType Type => ActionType.MoweydsPlacePowerRing;
		public string HexId { get; set; }

		public override string ToString() => $"places a power ring on hex {HexId}";
	}
}
