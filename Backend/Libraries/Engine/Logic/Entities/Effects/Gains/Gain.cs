using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;

namespace GaiaProject.Engine.Logic.Entities.Effects.Gains
{
	/// <summary>
	/// A gain changes the player's state by giving him something,
	/// be it resources or other benefits. Gains can be composite, which means
	/// that they provide multiple benefits. For example gaining a federation
	/// token may provide both resources and points
	/// </summary>
	public abstract class Gain : Effect
	{
		/// <summary>
		/// The type of gain
		/// </summary>
		public abstract GainType Type { get; }
		/// <summary>
		/// The source of the gain: either an action or another gain
		/// </summary>
		public GainSourceType SourceType { get; set; } = GainSourceType.Action;

		/// <summary>
		/// Links this gain to a composite gain
		/// </summary>
		/// <param name="gain"></param>
		public void LinkToGain(CompositeGain gain)
		{
			SourceType = GainSourceType.CompositeGain;
			Description = gain.Description;
		}

		public virtual void ApplyTo(GaiaProjectGame game, PlayerAction action)
		{
			var nullAction = new NullAction { PlayerId = PlayerId };
			var ctx = new ActionContext(nullAction, game);
			var player = game.Players.Single(p => p.Id == PlayerId);
			var before = player.State.Clone();
			var playerState = ResourceUtils.ApplyGain(this, ctx);
			player.State = playerState;
			RecordEvents(game, before, playerState);
			game.LogGain(this);
		}

		private void RecordEvents(GaiaProjectGame game, PlayerState before, PlayerState after)
		{
			switch (this)
			{
				case PowerGain powerGain:
					game.RecordEvent(ActionId, new MoveEvent { Kind = MoveEventKind.PowerCharged, PlayerId = PlayerId, Amount = powerGain.Power, VpPaid = powerGain.SpentPoints });
					break;
				case ResourcesGain { PowerTokens: > 0 } resourcesGain:
					game.RecordEvent(ActionId, new MoveEvent
					{
						Kind = MoveEventKind.PowerMoved,
						PlayerId = PlayerId,
						Amount = resourcesGain.PowerTokens,
						From = PowerPools.BrainstoneLocation.Removed,
						To = PowerPools.BrainstoneLocation.Bowl1,
					});
					break;
				case AreaThreePowerTokensGain areaThreeGain:
					game.RecordEvent(ActionId, new MoveEvent
					{
						Kind = MoveEventKind.PowerMoved,
						PlayerId = PlayerId,
						Amount = areaThreeGain.Tokens,
						From = PowerPools.BrainstoneLocation.Removed,
						To = PowerPools.BrainstoneLocation.Bowl3,
					});
					break;
			}
			var source = this switch
			{
				ResourcesGain resourcesGain => resourcesGain.Source,
				PointsGain pointsGain => pointsGain.Source,
				_ => null,
			};
			// The points paid for a charge are the charge's VpPaid
			var includePoints = this is not PowerGain { SpentPoints: not null };
			MoveEventDiff.Between(PlayerId, before, after, source, includePoints).ForEach(evt => game.RecordEvent(ActionId, evt));
		}
	}
}
