using System;
using System.Collections.Generic;
using System.Text.Json;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace GaiaProject.Engine.DataAccess.Rows
{
	/// <summary>
	/// A game: the whole document in State, plus copies of the fields the queries need.
	/// </summary>
	[Table("games")]
	public class GameRow : BaseModel
	{
		[PrimaryKey("id", true)]
		public string Id { get; set; }
		[Column("name")]
		public string Name { get; set; }
		[Column("slug")]
		public string Slug { get; set; }
		[Column("created_by")]
		public string CreatedBy { get; set; }
		[Column("created")]
		public DateTime Created { get; set; }
		[Column("ended")]
		public DateTime? Ended { get; set; }
		[Column("player_ids")]
		public List<string> PlayerIds { get; set; }
		[Column("expansion")]
		public string Expansion { get; set; }
		[Column("state")]
		public JsonElement State { get; set; }
	}
}
