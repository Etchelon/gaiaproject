using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;

namespace GaiaProject.Engine.Logic.Entities.Effects
{
	/// <summary>The player's Exploration Shuttle lands on a spaceship, on its free space with the lowest number (LF p.9).</summary>
	public class ShuttlePlacedEffect : Effect
	{
		public Spaceship Ship { get; }

		/// <summary>The Moweyds' starting shuttle (LF p.13): a placement at setup, not an exploration.</summary>
		public bool AtStart { get; }

		public ShuttlePlacedEffect(Spaceship ship, bool atStart = false)
		{
			Ship = ship;
			AtStart = atStart;
		}

		public override void ApplyTo(GaiaProjectGame game)
		{
			var ship = LostFleetRules.Ship(game, Ship);
			ship.Shuttles.Add(new ShuttleOnShip { PlayerId = PlayerId, Space = LostFleetRules.LowestFreeSpace(ship) });
			var hexId = game.BoardState.Map.Hexes.First(h => h.Spaceship == Ship).Id;
			game.RecordEvent(ActionId, new MoveEvent { Kind = MoveEventKind.ShuttlePlaced, PlayerId = PlayerId, HexId = hexId });
			game.LogEffect(this, AtStart
				? $"Starts the game with an Exploration Shuttle on the {LostFleetRules.Name(Ship)}."
				: $"Explores the {Ship}.");
		}
	}
}
