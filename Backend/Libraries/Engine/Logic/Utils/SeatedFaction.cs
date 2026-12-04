using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Logic.Utils
{
	/// <summary>A player of the setup with the faction they play and their place in turn order.</summary>
	public readonly record struct SeatedFaction(string PlayerId, Race Race, int TurnOrder);
}
