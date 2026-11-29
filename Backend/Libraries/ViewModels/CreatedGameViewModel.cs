namespace GaiaProject.ViewModels
{
	/// <summary>What CreateGame answers: the new game's id, for the API calls, and its slug, for the game page's address.</summary>
	public class CreatedGameViewModel
	{
		public string Id { get; set; }
		public string Slug { get; set; }
	}
}
