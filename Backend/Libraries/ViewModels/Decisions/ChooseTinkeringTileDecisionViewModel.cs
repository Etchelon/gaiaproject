using System.Collections.Generic;
using GaiaProject.Engine.Enums;

namespace GaiaProject.ViewModels.Decisions
{
	/// <summary>The Tinkeroids' choice of the round's tinkering tile, among the tiles left of the round's group (LF p.13).</summary>
	public class ChooseTinkeringTileDecisionViewModel : PendingDecisionViewModel
	{
		public override PendingDecisionType Type => PendingDecisionType.ChooseTinkeringTile;
		public override string Description => $"You must choose your tinkering tile for round {Round}";
		public int Round { get; set; }
		public List<TinkeringTileType> Tiles { get; set; }
	}
}
