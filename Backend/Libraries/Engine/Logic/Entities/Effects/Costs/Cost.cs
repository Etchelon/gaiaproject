using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;

namespace GaiaProject.Engine.Logic.Entities.Effects.Costs
{
	/// <summary>
	/// A cost is an effect that causes a reduction of a player's resources
	/// (actual resources or even other things like available gaiaformers)
	/// </summary>
	public abstract class Cost : Effect
	{
		public abstract CostType Type { get; }

		public virtual void ApplyTo(GaiaProjectGame game, PlayerAction action)
		{
			var player = game.Players.Single(p => p.Id == action.PlayerId);
			var before = player.State.Clone();
			var playerState = ResourceUtils.ApplyCost(this, new ActionContext(action, game));
			player.State = playerState;
			PowerMoves(action.PlayerId).ForEach(evt => game.RecordEvent(ActionId, evt));
			MoveEventDiff.Between(action.PlayerId, before, playerState, null).ForEach(evt => game.RecordEvent(ActionId, evt));
			game.LogCost(this);
		}

		private List<MoveEvent> PowerMoves(string playerId)
		{
			var moves = new List<MoveEvent>();
			void Move(int amount, PowerPools.BrainstoneLocation from, PowerPools.BrainstoneLocation to)
			{
				if (amount > 0)
				{
					moves.Add(new MoveEvent { Kind = MoveEventKind.PowerMoved, PlayerId = playerId, Amount = amount, From = from, To = to });
				}
			}
			switch (this)
			{
				case ResourcesCost resourcesCost:
					Move(resourcesCost.Power, PowerPools.BrainstoneLocation.Bowl3, PowerPools.BrainstoneLocation.Bowl1);
					break;
				case PowerTokensCost tokensCost:
					var to = tokensCost.MoveToGaiaArea ? PowerPools.BrainstoneLocation.GaiaArea : PowerPools.BrainstoneLocation.Removed;
					Move(tokensCost.Bowl1, PowerPools.BrainstoneLocation.Bowl1, to);
					Move(tokensCost.Bowl2, PowerPools.BrainstoneLocation.Bowl2, to);
					Move(tokensCost.Bowl3, PowerPools.BrainstoneLocation.Bowl3, to);
					if (!tokensCost.MoveToGaiaArea)
					{
						Move(tokensCost.Gaia, PowerPools.BrainstoneLocation.GaiaArea, to);
					}
					break;
			}
			return moves;
		}
	}
}
