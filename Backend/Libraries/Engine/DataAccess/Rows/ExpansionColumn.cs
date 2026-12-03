using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.DataAccess.Rows
{
	/// <summary>
	/// The one place that turns a game's expansion into the text of the games.expansion column.
	/// </summary>
	public static class ExpansionColumn
	{
		public static string Of(GameOptions options)
		{
			return options?.Expansion == Expansion.LostFleet ? "lost_fleet" : "none";
		}
	}
}
