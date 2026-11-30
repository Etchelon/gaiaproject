using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	public class AutomaSetupAction : PlayerAction
	{
		public override ActionType Type => ActionType.AutomaSetup;

		/// <summary>
		/// What the Automa did, set by its handler for the game log; never stored
		/// </summary>
		[JsonIgnore]
		public string Summary { get; set; }

		public override string ToString()
		{
			return Summary ?? "plays its turn";
		}
	}
}
