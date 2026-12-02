using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.Logic.Entities.Effects
{
	public class AcquireRoundBoosterEffect : Effect
	{
		public RoundBoosterType Booster { get; }
		public RoundBoosterType? PreviousBooster { get; }

		public AcquireRoundBoosterEffect(RoundBoosterType booster, RoundBoosterType? previousBooster)
		{
			Booster = booster;
			PreviousBooster = previousBooster;
		}

		/// <summary>
		/// Applies this effect to the supplied game, modifying it
		/// </summary>
		/// <param name="game">The game state to modify</param>
		public override void ApplyTo(GaiaProjectGame game)
		{
			var player = game.GetPlayer(PlayerId);
			if (PreviousBooster.HasValue)
			{
				var boosters = game.BoardState.RoundBoosters;
				var previous = boosters.AvailableRoundBooster.Single(b => b.Id == PreviousBooster);
				previous.PlayerId = null;
				game.RecordEvent(ActionId, new MoveEvent { Kind = MoveEventKind.RoundBoosterReturned, PlayerId = PlayerId, Booster = PreviousBooster });
				// In a solo game a returned booster goes to the end of the row: the Automa picks a booster by its position
				if (game.Options?.Automa != null)
				{
					boosters.AvailableRoundBooster = boosters.AvailableRoundBooster.Where(b => b != previous).Append(previous).ToArray();
				}
			}
			var booster = game.BoardState.RoundBoosters.AvailableRoundBooster.Single(b => b.Id == Booster);
			booster.PlayerId = player.Id;
			game.RecordEvent(ActionId, new MoveEvent { Kind = MoveEventKind.RoundBoosterTaken, PlayerId = PlayerId, Booster = Booster });
			player.State.RoundBooster = new Model.Players.RoundBooster
			{
				Id = Booster,
				Used = false
			};
		}
	}
}
