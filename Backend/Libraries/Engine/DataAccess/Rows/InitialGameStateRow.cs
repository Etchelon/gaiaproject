using System.Text.Json;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace GaiaProject.Engine.DataAccess.Rows
{
	[Table("initial_game_states")]
	public class InitialGameStateRow : BaseModel
	{
		[PrimaryKey("game_id", true)]
		public string GameId { get; set; }
		[Column("state")]
		public JsonElement State { get; set; }
	}
}
