using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.LostFleet;

namespace GaiaProject.Engine.Model.Actions
{
	/// <summary>The Tinkeroids' answer to their choice of the round's tinkering tile (LF p.13).</summary>
	public class ChooseTinkeringTileAction : PlayerAction
	{
		public override ActionType Type => ActionType.ChooseTinkeringTile;
		public TinkeringTileType Tile { get; set; }

		public override string ToString() => $"chooses the tinkering tile {TinkeringTiles.Name(Tile)}";
	}
}
