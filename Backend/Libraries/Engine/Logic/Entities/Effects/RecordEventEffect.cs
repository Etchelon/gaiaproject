using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.Logic.Entities.Effects
{
	/// <summary>
	/// Records a move event that no other effect records, for the player the effect is for
	/// </summary>
	public class RecordEventEffect : Effect
	{
		public MoveEvent Event { get; }

		public RecordEventEffect(MoveEvent evt)
		{
			Event = evt;
		}

		public override void ApplyTo(GaiaProjectGame game)
		{
			Event.PlayerId = PlayerId;
			game.RecordEvent(ActionId, Event);
		}
	}
}
