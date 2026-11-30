using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model
{
	public class GameOptions
	{
		public string GameName { get; set; }
		public MapShape MapShape { get; set; }
		public TurnOrderSelectionMode TurnOrderSelectionMode { get; set; } = TurnOrderSelectionMode.Random;
		public RaceSelectionMode FactionSelectionMode { get; set; } = RaceSelectionMode.Random;
		public bool Auction { get; set; }
		public bool PreventSandwiching { get; set; }
		public bool RotateSectorsInSetup { get; set; }
		public int MinPlayers { get; set; } = 2;
		public int MaxPlayers { get; set; } = 4;
		public int StartingVPs { get; set; } = 10;
		public int MinutesPerMove { get; set; } = 240;

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public AutomaOptions Automa { get; set; }

		internal GameOptions Clone()
		{
			return new GameOptions
			{
				GameName = GameName,
				MapShape = MapShape,
				TurnOrderSelectionMode = TurnOrderSelectionMode,
				FactionSelectionMode = FactionSelectionMode,
				Auction = Auction,
				PreventSandwiching = PreventSandwiching,
				RotateSectorsInSetup = RotateSectorsInSetup,
				MinPlayers = MinPlayers,
				MaxPlayers = MaxPlayers,
				StartingVPs = StartingVPs,
				MinutesPerMove = MinutesPerMove,
				Automa = Automa?.Clone()
			};
		}
	}
}
