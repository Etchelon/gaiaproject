using System.Collections.Generic;
using System.Linq;
using Engine.Test.Logic.Automa;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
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

		[Fact]
		public void TheCloneCopiesTheEvents()
		{
			var game = SoloGames.Rounds(Race.Geodens, Race.Terrans);
			game.GameLogs.Add(new GameLog
			{
				Message = "forms a federation",
				ActionId = 1,
				PlayerId = SoloGames.PersonId,
				Events = new List<MoveEvent>
				{
					new MoveEvent { Kind = MoveEventKind.FederationFormed, PlayerId = SoloGames.PersonId, HexIds = new List<string> { "1-1", "1-2" } },
				},
			});
			var original = game.GameLogs.Last();

			var clone = game.Clone().GameLogs.Last();

			Assert.Equal(GameDocumentSerializer.ToJson(original.Events), GameDocumentSerializer.ToJson(clone.Events));
			clone.Events.Add(new MoveEvent { Kind = MoveEventKind.Passed });
			clone.Events[0].HexIds.Add("1-3");
			var evt = Assert.Single(original.Events);
			Assert.Equal(new[] { "1-1", "1-2" }, evt.HexIds);
		}
	}
}
