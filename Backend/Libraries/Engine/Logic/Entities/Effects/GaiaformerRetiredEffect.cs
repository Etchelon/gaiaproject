using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.Logic.Entities.Effects
{
	/// <summary>
	/// The Gaiaformer a mine on asteroids uses up (LF p.10): retired for the rest of the game, on no hex.
	/// </summary>
	public class GaiaformerRetiredEffect : Effect
	{
		/// <summary>The asteroids the mine is built on.</summary>
		public string HexId { get; }

		public GaiaformerRetiredEffect(string hexId)
		{
			HexId = hexId;
		}

		public override void ApplyTo(GaiaProjectGame game)
		{
			var player = game.GetPlayer(PlayerId);
			player.State = GaiaformingUtils.RetireGaiaformer(player);
			game.RecordEvent(ActionId, new MoveEvent { Kind = MoveEventKind.GaiaformerRetired, PlayerId = PlayerId, HexId = HexId });
			game.LogEffect(this, "Retires a Gaiaformer.");
		}
	}
}
