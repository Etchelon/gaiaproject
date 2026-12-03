using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Board
{
	/// <summary>The spaceship boards in play and the Exploration Shuttles on them (the Lost Fleet).</summary>
	public class LostFleetState
	{
		public List<ShipState> Ships { get; set; } = new();

		public LostFleetState Clone()
		{
			return new LostFleetState { Ships = Ships.Select(s => s.Clone()).ToList() };
		}
	}

	public class ShipState
	{
		public Spaceship Id { get; set; }
		public List<ShuttleOnShip> Shuttles { get; set; } = new();
		/// <summary>The action spaces (1 to 3) covered by an action token this round (LF p.10).</summary>
		public List<int> UsedActions { get; set; } = new();

		public ShipState Clone()
		{
			return new ShipState { Id = Id, Shuttles = Shuttles.Select(s => s.Clone()).ToList(), UsedActions = UsedActions.ToList() };
		}
	}

	public class ShuttleOnShip
	{
		public string PlayerId { get; set; }
		/// <summary>The shuttle space it stands on, 1 to 4.</summary>
		public int Space { get; set; }

		public ShuttleOnShip Clone()
		{
			return new ShuttleOnShip { PlayerId = PlayerId, Space = Space };
		}
	}
}
