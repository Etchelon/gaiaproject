using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Model.Board;
using Xunit;

namespace Engine.Test.Logic.Automa
{
	public class AutomaSelectionTests
	{
		private readonly MapService _mapService = new(2, MapShape.IntroductoryGame2P);

		private Hex At(int row, int column) => _mapService.Map.Hexes.Single(h => h.Row == row && h.Column == column);

		[Fact]
		public void DistanceAsTheMapMeasuresIt()
		{
			Assert.Equal(0, AutomaSelection.Distance(At(12, 7), At(12, 7)));
			Assert.Equal(1, AutomaSelection.Distance(At(12, 7), At(10, 7)));
			Assert.Equal(1, AutomaSelection.Distance(At(12, 7), At(11, 8)));
			Assert.Equal(2, AutomaSelection.Distance(At(12, 7), At(10, 9)));
			Assert.Equal(2, AutomaSelection.Distance(At(12, 7), At(12, 9)));
			Assert.Equal(3, AutomaSelection.Distance(At(12, 7), At(16, 9)));
		}

		[Fact]
		public void DistanceIsTheSmallestRangeThatReaches()
		{
			var hexes = _mapService.Map.Hexes;
			foreach (var a in hexes)
			{
				foreach (var b in hexes.Where(h => h.Id != a.Id))
				{
					var smallest = Enumerable.Range(1, 40).First(d => _mapService.FindHexesWithinDistance(a, d).Any(h => h.Id == b.Id));
					Assert.Equal(smallest, AutomaSelection.Distance(a, b));
				}
			}
		}

		[Fact]
		public void BoardOrderReadsColumnsLeftToRightEachFromTheBottomUp()
		{
			var order = AutomaSelection.BoardOrder(new[] { At(10, 9), At(10, 5), At(12, 5) });
			Assert.Equal(new[] { At(12, 5), At(10, 5), At(10, 9) }, order);
			Assert.Equal(At(12, 5), AutomaSelection.Directional(order, AutomaDirection.Right));
			Assert.Equal(At(10, 9), AutomaSelection.Directional(order, AutomaDirection.Left));
		}

		[Theory]
		[InlineData(4, 5, AutomaDirection.Left, 3)] // the rulebook's example: "5 left" with four free spaces picks the rightmost one
		[InlineData(4, 1, AutomaDirection.Right, 0)]
		[InlineData(4, 5, AutomaDirection.Right, 0)]
		[InlineData(4, 1, AutomaDirection.Left, 3)]
		[InlineData(4, 2, AutomaDirection.Left, 2)]
		[InlineData(2, 3, AutomaDirection.Left, 1)]
		[InlineData(0, 1, AutomaDirection.Right, -1)]
		public void NumberedSelectionWrapsAround(int count, int number, AutomaDirection direction, int index)
			=> Assert.Equal(index, AutomaSelection.NumberedIndex(count, number, direction));

		[Fact]
		public void ATieBreakNobodySatisfiesChangesNothing()
		{
			Assert.Equal(new[] { 1, 2, 3 }, AutomaSelection.Prefer(new[] { 1, 2, 3 }, x => x > 5));
			Assert.Equal(new[] { 2, 3 }, AutomaSelection.Prefer(new[] { 1, 2, 3 }, x => x >= 2));
			Assert.Equal(new[] { 3, 3 }, AutomaSelection.Fewest(new[] { 5, 3, 3, 4 }, x => x));
			Assert.Equal(new[] { 5, 3 }, AutomaSelection.Fewest(new[] { 5, 3 }, _ => (int?)null));
			Assert.Empty(AutomaSelection.Fewest(new int[0], x => x));
		}

		[Fact]
		public void MostKeepsTheLargestAndIgnoresNull()
		{
			int?[] keys = { 1, 3, 3, null };
			Assert.Equal(new[] { 1, 2 }, AutomaSelection.Most(new[] { 0, 1, 2, 3 }, i => keys[i]));
			Assert.Equal(new[] { 5, 3 }, AutomaSelection.Most(new[] { 5, 3 }, _ => (int?)null));
			Assert.Empty(AutomaSelection.Most(new int[0], x => x));
		}
	}
}
