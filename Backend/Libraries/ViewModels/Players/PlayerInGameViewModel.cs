using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;

namespace GaiaProject.ViewModels.Players
{
	public class PlayerInGameViewModel
	{
		public string Id { get; set; }
		public string Username { get; set; }
		public Race? RaceId { get; set; }
		public bool IsActive { get; set; }
		public int? Placement { get; set; }
		public PlayerStateViewModel State { get; set; }

		/// <summary>The Automa's seat only: absent for a person, so the views of games between people are unchanged.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public AutomaViewModel Automa { get; set; }
	}
}