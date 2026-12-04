using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.Logic.Entities.Effects
{
	/// <summary>
	/// A Transdim planet that becomes a Gaia planet as its Gaia project starts, by the T F Mars' power action or the booster
	/// GaiaProjectActionGainPower (LF p.14), instead of in the next Gaia phase (RB p.10), which then leaves it alone as it is
	/// gaiaformed already.
	/// </summary>
	public class PlanetTurnedGaiaEffect : Effect
	{
		public string HexId { get; }

		public PlanetTurnedGaiaEffect(string hexId)
		{
			HexId = hexId;
		}

		public override void ApplyTo(GaiaProjectGame game)
		{
			game.BoardState.Map.Hexes.Single(h => h.Id == HexId).WasGaiaformed = true;
			game.RecordEvent(ActionId, new MoveEvent { Kind = MoveEventKind.PlanetTurnedGaia, PlayerId = PlayerId, HexId = HexId });
			game.LogEffect(this, "Turns the Transdim planet into a Gaia planet at once.");
		}
	}
}
