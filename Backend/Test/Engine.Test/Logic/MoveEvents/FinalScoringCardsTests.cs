using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Engine.Test.Logic.Automa;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;
using Xunit;

namespace Engine.Test.Logic.MoveEvents
{
	// A solo game has 2 players, so the objectives are scored against the neutral player too
	[Collection(SoloCreationCollection.Name)]
	public class FinalScoringCardsTests : IDisposable
	{
		private const string Title = "Final Scoring";
		private const string Tracks = "Technology Tracks";
		private const string Resources = "Remaining resources";
		private const string Auction = "Auction costs";

		private readonly TextWriter _console = Console.Out;
		private readonly SoloStore _store = new SoloStore();

		public FinalScoringCardsTests()
		{
			Console.SetOut(TextWriter.Null);
		}

		public void Dispose()
		{
			Console.SetOut(_console);
		}

		[Fact]
		public async Task TheFinalScoringTitleIsAPlainTitle()
		{
			var game = await Ended();

			var title = game.GameLogs.Single(l => l.Message == Title);
			Assert.True(title.Important);
			Assert.Null(title.Events);
			Assert.Null(title.SubLogs);
		}

		[Fact]
		public async Task EachStepIsOneCardInOrder()
		{
			var game = await Ended();

			var cards = Cards(game);
			var scoring = game.BoardState.ScoringBoard;
			Assert.Equal(new[]
			{
				$"Objective 1: {scoring.FinalScoring1.Id.ToDescription()}",
				$"Objective 2: {scoring.FinalScoring2.Id.ToDescription()}",
				Tracks,
				Resources,
			}, cards.Select(c => c.Message));
			Assert.All(cards, c =>
			{
				Assert.True(c.IsSystem);
				Assert.False(c.Important);
				Assert.Null(c.ActionId);
			});
		}

		[Fact]
		public async Task TheObjectiveCardsListEveryEntityByPlace()
		{
			var game = await Ended();

			// Final scoring changes no count: the ended game gives what was scored
			var (first, second) = PointUtils.ProcessFinalScorings(game);
			var cards = Cards(game);
			foreach (var (card, expected) in new[] { (cards[0], first), (cards[1], second) })
			{
				Assert.Equal(3, card.SubLogs.Count);
				var neutral = Assert.Single(card.SubLogs, r => r.PlayerId == null);
				Assert.Null(neutral.Race);
				Assert.Contains(card.SubLogs, r => r.PlayerId == SoloStore.PersonId);
				Assert.Contains(card.SubLogs, r => r.PlayerId == PlayerInGame.AutomaId);
				Assert.Equal(1, card.SubLogs[0].Place);
				Assert.All(card.SubLogs.Zip(card.SubLogs.Skip(1)), pair => Assert.True(pair.First.Place <= pair.Second.Place));
				Assert.All(card.SubLogs, row =>
				{
					var entity = expected.Single(ps => ps.PlayerId == (row.PlayerId ?? PointUtils.GhostPlayer));
					Assert.Equal(entity.Points, row.Points);
					Assert.Equal(1 + expected.Count(ps => ps.Count > entity.Count), row.Place);
					Assert.StartsWith($"{entity.Count} ", row.Message);
					if (row.PlayerId != null)
					{
						Assert.Equal(game.GetPlayer(row.PlayerId).RaceId, row.Race);
					}
				});
			}
		}

		[Theory]
		[InlineData(new[] { 5, 5, 3 }, new[] { 1, 1, 3 })]
		[InlineData(new[] { 5, 3, 3 }, new[] { 1, 2, 2 })]
		[InlineData(new[] { 4, 4, 4 }, new[] { 1, 1, 1 })]
		public void TiedEntitiesShareThePlace(int[] counts, int[] places)
		{
			Assert.Equal(places, PointUtils.PlacesByCount(counts));
		}

		[Fact]
		public async Task TheTracksCardListsEveryPlayerIncludingZero()
		{
			var game = await Ended();

			var card = Cards(game).Single(c => c.Message == Tracks);
			Assert.Equal(game.Players.OrderBy(p => p.TurnOrder).Select(p => p.Id), card.SubLogs.Select(r => r.PlayerId));
			Assert.All(card.SubLogs, row =>
			{
				var steps = game.GetPlayer(row.PlayerId).State.ResearchAdvancements.Sum(adv => Math.Max(0, adv.Steps - 2));
				Assert.Equal($"{steps} {(steps == 1 ? "step" : "steps")} above level 2", row.Message);
				Assert.Equal(steps * 4, row.Points);
				Assert.Null(row.Place);
			});
		}

		[Fact]
		public async Task ResourcesRowsAreHumansOnly()
		{
			var game = await Ended();

			var card = Cards(game).Single(c => c.Message == Resources);
			var row = Assert.Single(card.SubLogs);
			Assert.Equal(SoloStore.PersonId, row.PlayerId);
			Assert.Equal("leftover resources", row.Message);
			Assert.NotNull(row.Points);
			Assert.Null(row.Place);
		}

		[Fact]
		public async Task EachCardCarriesItsOwnPointEvents()
		{
			var game = await Ended();

			var cards = Cards(game);
			Assert.Null(game.GameLogs.Single(l => l.Message == Title).Events);
			Assert.All(cards.SelectMany(c => c.SubLogs), row => Assert.Null(row.Events));
			Assert.All(cards, card =>
			{
				var points = PointEvents(card);
				Assert.All(points, e => Assert.Contains(card.SubLogs, r => r.PlayerId == e.PlayerId));
				Assert.All(card.SubLogs.Where(r => r.PlayerId != null), row =>
				{
					var own = points.Where(e => e.PlayerId == row.PlayerId).ToList();
					Assert.Equal(row.Points, own.Sum(e => e.Amount));
					if (row.Points == 0)
					{
						Assert.Empty(own);
					}
				});
			});
			// Not true by vacuity: the objectives give points to someone
			Assert.NotEmpty(cards.Take(2).SelectMany(PointEvents));
		}

		[Theory]
		[InlineData(0)]
		[InlineData(3)]
		public async Task TheAuctionCardAppearsOnlyWhenSomeonePaid(int cost)
		{
			var id = await Create();
			var person = new ScriptedPerson(_store, id, Race.Terrans);
			await person.PlayUntil(g => g.Rounds?.CurrentRound == 6);
			_store.Mutate(id, game =>
			{
				game.Options.Auction = true;
				game.GetPlayer(SoloStore.PersonId).State.AuctionPoints = cost;
			});

			var ended = await person.PlayToTheEnd();

			var auction = Cards(ended).SingleOrDefault(c => c.Message == Auction);
			if (cost == 0)
			{
				Assert.Null(auction);
				return;
			}
			Assert.NotNull(auction);
			Assert.Same(auction, Cards(ended).Last());
			var row = Assert.Single(auction.SubLogs);
			Assert.Equal(SoloStore.PersonId, row.PlayerId);
			Assert.Equal(-3, row.Points);
			Assert.Equal("paid in the auction", row.Message);
			Assert.Equal(-3, PointEvents(auction).Where(e => e.PlayerId == SoloStore.PersonId).Sum(e => e.Amount));
		}

		// The system logs after the title
		private static List<GameLog> Cards(GaiaProjectGame game)
		{
			var title = game.GameLogs.FindIndex(l => l.Message == Title);
			Assert.True(title >= 0, "No final scoring title.");
			return game.GameLogs.Skip(title + 1).ToList();
		}

		private static List<MoveEvent> PointEvents(GameLog log) => (log.Events ?? new List<MoveEvent>())
			.Where(e => e.Kind == MoveEventKind.ResourceChanged && e.Resource == MoveResource.Points)
			.ToList();

		private async Task<GaiaProjectGame> Ended()
		{
			var id = await Create();
			return await new ScriptedPerson(_store, id, Race.Terrans).PlayToTheEnd();
		}

		private async Task<string> Create()
		{
			var game = await _store.Manager.CreateGame(SoloStore.Solo(Race.Geodens, AutomaDifficulty.Automa), SoloStore.PersonId);
			return game.Id;
		}
	}
}
