using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Players;
using Xunit;

namespace Engine.Test.Logic.MoveEvents
{
	public class MoveEventDiffTests
	{
		private const string PlayerId = "Terrans";
		private const string Source = "a source";

		private static PlayerState Before() => Factory.InitialPlayerState(Race.Terrans, 1);

		private static void AssertCarriesPlayerAndSource(MoveEvent evt)
		{
			Assert.Equal(PlayerId, evt.PlayerId);
			Assert.Equal(Source, evt.Source);
		}

		[Fact]
		public void ResourceDeltasAreAfterMinusBefore()
		{
			var before = Before();
			before.Resources.Credits = 29;
			before.Resources.Ores = 5;
			var after = before.Clone();
			after.Resources.Credits = 30;
			after.Resources.Ores = 2;

			var events = MoveEventDiff.Between(PlayerId, before, after, Source);

			Assert.Collection(events,
				e => { Assert.Equal((MoveEventKind.ResourceChanged, MoveResource.Credits, 1), (e.Kind, e.Resource!.Value, e.Amount!.Value)); AssertCarriesPlayerAndSource(e); },
				e => { Assert.Equal((MoveEventKind.ResourceChanged, MoveResource.Ores, -3), (e.Kind, e.Resource!.Value, e.Amount!.Value)); AssertCarriesPlayerAndSource(e); });
		}

		[Fact]
		public void PointsCanBeLeftOut()
		{
			var before = Before();
			before.Points = 10;
			var after = before.Clone();
			after.Points = 8;

			Assert.Empty(MoveEventDiff.Between(PlayerId, before, after, Source, includePoints: false));
			var points = Assert.Single(MoveEventDiff.Between(PlayerId, before, after, Source));
			Assert.Equal((MoveResource.Points, -2), (points.Resource!.Value, points.Amount!.Value));
		}

		[Fact]
		public void ALevelChangeIsAResearchStep()
		{
			var before = Before();
			before.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Economy).Steps = 0;
			var after = before.Clone();
			after.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Economy).Steps = 1;

			var step = Assert.Single(MoveEventDiff.Between(PlayerId, before, after, Source));

			Assert.Equal((MoveEventKind.ResearchStep, ResearchTrackType.Economy, 0, 1), (step.Kind, step.Track!.Value, step.FromLevel!.Value, step.ToLevel!.Value));
			AssertCarriesPlayerAndSource(step);
		}

		[Fact]
		public void AShipsRangeTileChangesTheBasicRange()
		{
			// LF p.15: the range tile of a ship adds 1 to the basic range, which the log shows as a lasting change
			var before = Before();
			var after = before.Clone();
			after.StandardTechnologyTiles.Add(new StandardTechnologyTile { Id = StandardTechnologyTileType.PassiveRange1 });

			var range = Assert.Single(MoveEventDiff.Between(PlayerId, before, after, Source));

			Assert.Equal((MoveEventKind.NavigationRangeChanged, 1, (bool?)null), (range.Kind, range.Amount!.Value, range.Temporary));
		}

		[Fact]
		public void ARangeBoostIsTemporary()
		{
			var before = Before();
			before.RangeBoost = null;
			var after = before.Clone();
			after.RangeBoost = 2;

			var range = Assert.Single(MoveEventDiff.Between(PlayerId, before, after, Source));

			Assert.Equal((MoveEventKind.NavigationRangeChanged, 2, true), (range.Kind, range.Amount!.Value, range.Temporary!.Value));
			AssertCarriesPlayerAndSource(range);
		}

		[Fact]
		public void TheBrainstoneMoving()
		{
			var before = Before();
			before.Resources.Power.Brainstone = PowerPools.BrainstoneLocation.Bowl1;
			var after = before.Clone();
			after.Resources.Power.Brainstone = PowerPools.BrainstoneLocation.Bowl2;

			var moved = Assert.Single(MoveEventDiff.Between(PlayerId, before, after, Source));

			Assert.Equal((MoveEventKind.BrainstoneMoved, PowerPools.BrainstoneLocation.Bowl1, PowerPools.BrainstoneLocation.Bowl2), (moved.Kind, moved.From!.Value, moved.To!.Value));
			AssertCarriesPlayerAndSource(moved);
		}

		[Fact]
		public void AUsedTokenIsFederationTokenUsed()
		{
			var before = Before();
			before.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits));
			before.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Knowledge));
			var after = before.Clone();
			after.FederationTokens[1].UsedForTechOrAdvancedTile = true;

			var used = Assert.Single(MoveEventDiff.Between(PlayerId, before, after, Source));

			Assert.Equal((MoveEventKind.FederationTokenUsed, FederationTokenType.Knowledge), (used.Kind, used.Token!.Value));
			AssertCarriesPlayerAndSource(used);
		}
	}
}
