using System.Collections.Generic;
using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;

namespace GaiaProject.ViewModels.Board
{
	public class ShipViewModel
	{
		public Spaceship Id { get; set; }
		public List<ShuttleViewModel> Shuttles { get; set; }
		/// <summary>The action spaces (1 to 3) covered by an action token this round; null, and left out, when none is.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public List<int> UsedActions { get; set; }
	}

	public class ShuttleViewModel
	{
		public string PlayerId { get; set; }
		/// <summary>1 to 4.</summary>
		public int Space { get; set; }
	}
}
