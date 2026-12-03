using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using Xunit;

namespace Engine.Test.DataAccess
{
	/// <summary>How the expansion switch is stored: a base game's options are written as before the switch existed.</summary>
	public class GameOptionsStoredFormatTests
	{
		[Fact]
		public void ABaseGamesOptionsAreWrittenWithoutTheExpansion()
		{
			var json = GameDocumentSerializer.ToJson(new GameOptions { GameName = "g" });

			Assert.DoesNotContain("Expansion", json);
		}

		[Fact]
		public void ALostFleetGamesOptionsAreWrittenWithIt()
		{
			var json = GameDocumentSerializer.ToJson(new GameOptions { GameName = "g", Expansion = Expansion.LostFleet });

			Assert.Contains("\"Expansion\":1", json);
			Assert.Equal(Expansion.LostFleet, GameDocumentSerializer.FromJson<GameOptions>(json).Expansion);
		}

		[Fact]
		public void OptionsStoredBeforeTheSwitchReadAsABaseGame()
		{
			var stored = GameDocumentSerializer.ToJson(new GameOptions { GameName = "g" });

			var read = GameDocumentSerializer.FromJson<GameOptions>(stored);

			Assert.Equal(Expansion.None, read.Expansion);
			Assert.Equal(stored, GameDocumentSerializer.ToJson(read));
		}
	}
}
