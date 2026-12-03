using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.Logic.Entities.Effects
{
	/// <summary>
	/// Marks the player with the mine a spaceship's piece gave them (LF p.15), which GrantedMines.BecomeDue makes their move
	/// once their action is otherwise over; null settles it, when the mine is built or given up.
	/// </summary>
	public class OwedMineEffect : Effect
	{
		public GrantedMine? Mine { get; }

		public OwedMineEffect(GrantedMine? mine)
		{
			Mine = mine;
		}

		public override void ApplyTo(GaiaProjectGame game)
		{
			// Only a second mine-giving action slipped in through the turn check's inherited gap can overwrite a mine still owed
			game.GetPlayer(PlayerId).State.OwedMine = Mine;
		}
	}
}
