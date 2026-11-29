using System.Collections.Generic;
using System.Linq;

namespace GaiaProject.Engine.Logic.Automa
{
	public enum AutomaAction { Upgrade, BuildMine, PowerQic, ResearchHighest, ResearchRandom, FactionAction }

	public enum AutomaDirection { Left, Right }

	public enum AutomaFinalTile { None, Top, Bottom }

	public sealed record DecisionCard(
		int Number,
		bool Starting,
		AutomaAction Action,
		int Vp,
		bool PassX,
		int PassBooster,
		int SetupBooster,
		AutomaFinalTile FinalTile,
		int Range,
		AutomaDirection Direction,
		int Count,
		AutomaDirection CountDirection);

	public static class AutomaCards
	{
		public static IReadOnlyList<DecisionCard> All { get; } = new List<DecisionCard>
		{
			new(1, true, AutomaAction.Upgrade, 1, true, 1, 1, AutomaFinalTile.Top, 4, AutomaDirection.Right, 1, AutomaDirection.Right),
			new(2, true, AutomaAction.Upgrade, 1, true, 2, 2, AutomaFinalTile.Bottom, 2, AutomaDirection.Right, 2, AutomaDirection.Right),
			new(3, false, AutomaAction.ResearchHighest, 1, true, 3, 3, AutomaFinalTile.Top, 2, AutomaDirection.Right, 3, AutomaDirection.Right),
			new(4, true, AutomaAction.BuildMine, 1, false, 1, 4, AutomaFinalTile.None, 2, AutomaDirection.Left, 4, AutomaDirection.Left),
			new(5, true, AutomaAction.PowerQic, 1, true, 2, 5, AutomaFinalTile.Bottom, 2, AutomaDirection.Left, 5, AutomaDirection.Left),
			new(6, false, AutomaAction.BuildMine, 3, false, 3, 1, AutomaFinalTile.Top, 2, AutomaDirection.Right, 1, AutomaDirection.Left),
			new(7, true, AutomaAction.ResearchRandom, 0, false, 3, 2, AutomaFinalTile.Top, 2, AutomaDirection.Right, 4, AutomaDirection.Right),
			new(8, false, AutomaAction.BuildMine, 3, true, 2, 3, AutomaFinalTile.Bottom, 4, AutomaDirection.Left, 1, AutomaDirection.Left),
			new(9, false, AutomaAction.FactionAction, 0, false, 3, 4, AutomaFinalTile.Bottom, 2, AutomaDirection.Left, 2, AutomaDirection.Left),
			new(10, false, AutomaAction.Upgrade, 3, true, 1, 5, AutomaFinalTile.Top, 2, AutomaDirection.Left, 3, AutomaDirection.Left),
			new(11, false, AutomaAction.Upgrade, 2, false, 2, 1, AutomaFinalTile.Bottom, 4, AutomaDirection.Right, 1, AutomaDirection.Right),
			new(12, false, AutomaAction.PowerQic, 3, true, 3, 2, AutomaFinalTile.Top, 2, AutomaDirection.Left, 1, AutomaDirection.Left),
			new(13, true, AutomaAction.FactionAction, 0, false, 3, 3, AutomaFinalTile.None, 2, AutomaDirection.Left, 2, AutomaDirection.Left),
			new(14, false, AutomaAction.PowerQic, 3, false, 2, 4, AutomaFinalTile.Bottom, 2, AutomaDirection.Left, 3, AutomaDirection.Left),
			new(15, false, AutomaAction.ResearchHighest, 1, false, 1, 5, AutomaFinalTile.Top, 2, AutomaDirection.Left, 2, AutomaDirection.Right),
			new(16, false, AutomaAction.PowerQic, 3, true, 1, 1, AutomaFinalTile.Top, 2, AutomaDirection.Right, 3, AutomaDirection.Right),
			new(17, false, AutomaAction.ResearchRandom, 2, false, 1, 2, AutomaFinalTile.Bottom, 2, AutomaDirection.Right, 5, AutomaDirection.Right),
		};

		public static DecisionCard Get(int number) => All.First(c => c.Number == number);
	}
}
