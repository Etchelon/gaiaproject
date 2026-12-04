using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;

namespace GaiaProject.Engine.Logic.Entities.Effects
{
	/// <summary>
	/// A Moweyds' power ring goes on a planet of theirs, under their structure (LF p.13): the ring is recorded on the planet's
	/// hex, so that a structure built there later keeps it, and the structure already there is worth 2 more. Only the player's
	/// own structure gains, never the Lantids' mine on the same planet.
	/// </summary>
	public class PowerRingPlacedEffect : Effect
	{
		public string HexId { get; }

		public PowerRingPlacedEffect(string hexId)
		{
			HexId = hexId;
		}

		public override void ApplyTo(GaiaProjectGame game)
		{
			var player = game.GetPlayer(PlayerId);
			player.State.PowerRingHexIds ??= new List<string>();
			player.State.PowerRingHexIds.Add(HexId);
			var building = NewFactions.StructureToRing(player, game.BoardState.Map.Hexes.Single(h => h.Id == HexId));
			if (building == null)
			{
				return;
			}
			building.PowerValue += Building.PowerRingValue;
			// The action's own line already says where the ring went
			game.LogEffect(this, $"the power value of the structure on {HexId} is now {building.PowerValue}");
		}
	}
}
