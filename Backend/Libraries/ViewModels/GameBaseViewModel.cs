using System;
using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;
using GaiaProject.ViewModels.Users;

namespace GaiaProject.ViewModels
{
	public abstract class GameBaseViewModel
	{
		public string Id { get; set; }
		public string Name { get; set; }
		public string Slug { get; set; }
		public UserViewModel CreatedBy { get; set; }
		public DateTime Created { get; set; }
		public DateTime? Ended { get; set; }
		public GamePhase CurrentPhase { get; set; }

		/// <summary>Null for a base game, so that its views are as they were before the expansion.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public Expansion? Expansion { get; set; }
	}
}