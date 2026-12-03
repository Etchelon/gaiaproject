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

		public ShuttlePlacedEffect(Spaceship ship)
		{
			Ship = ship;
		}

		public override void ApplyTo(GaiaProjectGame game)
		{
			var ship = LostFleetRules.Ship(game, Ship);
			ship.Shuttles.Add(new ShuttleOnShip { PlayerId = PlayerId, Space = LostFleetRules.LowestFreeSpace(ship) });
			var hexId = game.BoardState.Map.Hexes.First(h => h.Spaceship == Ship).Id;
			game.RecordEvent(ActionId, new MoveEvent { Kind = MoveEventKind.ShuttlePlaced, PlayerId = PlayerId, HexId = hexId });
			game.LogEffect(this, $"Explores the {Ship}.");
		}
	}
}
