using System.Collections.Generic;
using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Decisions
{
	/// <summary>The Tinkeroids' choice of the round's tinkering tile, among the tiles left of the round's group (LF p.13).</summary>
	public class ChooseTinkeringTileDecision : PendingDecision
	{
		public override PendingDecisionType Type => PendingDecisionType.ChooseTinkeringTile;
		public int Round { get; set; }
		public List<TinkeringTileType> Tiles { get; set; }
		public override string Description => $"must choose the tinkering tile of round {Round}";
	}
}
