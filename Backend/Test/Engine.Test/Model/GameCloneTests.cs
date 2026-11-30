using System.Linq;
using Engine.Test.Logic.Automa;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using Xunit;

namespace Engine.Test.Model
{
	public class GameCloneTests
	{
		[Fact]
		public void ChangingTheCloneLeavesTheGameAsItWas()
		{
			var game = SoloGames.Rounds(Race.Geodens, Race.Terrans);
			var before = GameDocumentSerializer.ToJson(game);

			var clone = game.Clone();
			var board = clone.BoardState;
			board.ResearchBoard.PowerActions.ToList().ForEach(a => a.IsAvailable = false);
			board.ResearchBoard.QicActions.ToList().ForEach(a => a.IsAvailable = false);
			board.ResearchBoard.Tracks.ToList().ForEach(t => t.IsAdvancedTileAvailable = false);
			board.ResearchBoard.FreeStandardTiles.ToList().ForEach(p => p.Remaining = 0);
			board.ScoringBoard.ScoringTiles.ToList().ForEach(t => t.RoundNumber = 0);
			board.RoundBoosters.AvailableRoundBooster.ToList().ForEach(b => b.PlayerId = SoloGames.PersonId);

			Assert.Equal(before, GameDocumentSerializer.ToJson(game));
		}
	}
}
