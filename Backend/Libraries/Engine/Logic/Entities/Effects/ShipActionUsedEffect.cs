using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.Logic.Entities.Effects
{
	/// <summary>An action token covers a spaceship's action space until the end of the round (LF p.10).</summary>
	public class ShipActionUsedEffect : Effect
	{
		public Spaceship Ship { get; }
		public int Space { get; }

		public ShipActionUsedEffect(Spaceship ship, int space)
		{
			Ship = ship;
			Space = space;
		}

		public override void ApplyTo(GaiaProjectGame game)
		{
			LostFleetRules.Ship(game, Ship).UsedActions.Add(Space);
			game.RecordEvent(ActionId, new MoveEvent { Kind = MoveEventKind.ActionSpaceUsed, PlayerId = PlayerId, Space = ActionSpaceKind.Ship, SpaceId = (int)Ship * 10 + Space });
		}
	}
}
