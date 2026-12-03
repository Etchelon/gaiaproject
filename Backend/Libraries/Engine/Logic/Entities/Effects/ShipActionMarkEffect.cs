using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.Logic.Entities.Effects
{
	/// <summary>
	/// Marks the player with the effect of a spaceship action that the next move carries out (LF p.13, p.14), so that the
	/// move's handler knows it is owed and already paid. That move clears it with the other temporary effects.
	/// </summary>
	public class ShipActionMarkEffect : Effect
	{
		public ShipActionEffect Effect { get; }

		public ShipActionMarkEffect(ShipActionEffect effect)
		{
			Effect = effect;
		}

		public override void ApplyTo(GaiaProjectGame game)
		{
			game.GetPlayer(PlayerId).State.PendingShipEffect = Effect;
		}
	}
}
