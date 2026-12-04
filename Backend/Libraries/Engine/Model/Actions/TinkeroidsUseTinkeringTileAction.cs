using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	/// <summary>
	/// The action of the Tinkeroids' planetary institute (LF p.13): the action of their current tinkering tile. No field: the
	/// tile is the one on their board this round.
	/// </summary>
	public class TinkeroidsUseTinkeringTileAction : PlayerAction
	{
		public override ActionType Type => ActionType.TinkeroidsUseTinkeringTile;
		public override string ToString() => "uses the tinkering tile";
	}
}
