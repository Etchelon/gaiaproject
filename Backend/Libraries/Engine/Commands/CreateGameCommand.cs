using GaiaProject.Common.Bus;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.Commands
{
	public class CreateGameCommand : ICommand
	{
		public string[] PlayerIds { get; set; }
		public GameOptions Options { get; set; }
		/// <summary>Null for a game drawn as usual. Not part of the options: it is not stored.</summary>
		public DictatedSetup Setup { get; set; }
	}
}
