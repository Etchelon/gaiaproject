using GaiaProject.Engine.Enums;

namespace GaiaProject.ViewModels.Actions
{
	/// <summary>The Tinkeroids' answer to their choice of the round's tinkering tile (LF p.13).</summary>
	public class ChooseTinkeringTileActionViewModel : ActionViewModel
	{
		public override ActionType Type => ActionType.ChooseTinkeringTile;
		public TinkeringTileType Tile { get; set; }
	}
}
