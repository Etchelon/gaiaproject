using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.Logic.Entities.Effects
{
	/// <summary>
	/// A tinkering tile goes on the Tinkeroids' board for the round (LF p.13): it leaves the tiles not yet placed and becomes
	/// the current tile. Nothing is logged here: the choice's own line, or the line of the last tile placed for them, says it.
	/// </summary>
	public class TinkeringTileChosenEffect : Effect
	{
		public TinkeringTileType Tile { get; }

		public TinkeringTileChosenEffect(TinkeringTileType tile)
		{
			Tile = tile;
		}

		public override void ApplyTo(GaiaProjectGame game)
		{
			var state = game.GetPlayer(PlayerId).State;
			state.TinkeringTiles?.Remove(Tile);
			state.CurrentTinkeringTile = Tile;
		}
	}
}
