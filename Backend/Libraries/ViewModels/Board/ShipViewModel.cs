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
		/// <summary>The stack of standard tech tiles on the ship; null without one, and then left out.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public StandardTechnologyTileStackViewModel TechTiles { get; set; }
		/// <summary>The federation token on the ship; null once taken or without one, and then left out.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public FederationTokenType? FederationToken { get; set; }
		/// <summary>The Twilight's artifact places in order: the artifact on each, null once taken. Null, and left out, on a ship without the list.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public List<ArtifactType?> Artifacts { get; set; }
	}

	public class ShuttleViewModel
	{
		public string PlayerId { get; set; }
		/// <summary>1 to 4.</summary>
		public int Space { get; set; }
	}
}
