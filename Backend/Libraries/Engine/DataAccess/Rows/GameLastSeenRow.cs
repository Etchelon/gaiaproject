using System;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace GaiaProject.Engine.DataAccess.Rows
{
	[Table("game_last_seen")]
	public class GameLastSeenRow : BaseModel
	{
		[PrimaryKey("game_id", true)]
		public string GameId { get; set; }
		[PrimaryKey("user_id", true)]
		public string UserId { get; set; }
		[Column("action_id")]
		public int ActionId { get; set; }
		[Column("updated_at")]
		public DateTime UpdatedAt { get; set; }
	}
}
