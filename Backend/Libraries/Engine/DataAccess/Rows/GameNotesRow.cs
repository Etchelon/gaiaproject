using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace GaiaProject.Engine.DataAccess.Rows
{
	[Table("game_notes")]
	public class GameNotesRow : BaseModel
	{
		[PrimaryKey("game_id", true)]
		public string GameId { get; set; }
		[PrimaryKey("user_id", true)]
		public string UserId { get; set; }
		[Column("notes")]
		public string Notes { get; set; }
	}
}
