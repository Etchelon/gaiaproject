using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;

namespace Rules.Test.Scenario
{
	/// <summary>Small steps the rule tests share: arranging power, checking it, passing with a booster.</summary>
	public static class RuleSteps
	{
		/// <summary>Sets the power tokens of each area. A shortcut: no rule runs.</summary>
		public static void SetPower(PlayerState state, int bowl1, int bowl2, int bowl3, int gaiaArea = 0)
		{
			state.Resources.Power.Bowl1 = bowl1;
			state.Resources.Power.Bowl2 = bowl2;
			state.Resources.Power.Bowl3 = bowl3;
			state.Resources.Power.GaiaArea = gaiaArea;
		}

		/// <summary>Checks the power tokens of areas I, II and III.</summary>
		public static void ExpectPower(RuleGame g, Race race, int bowl1, int bowl2, int bowl3)
		{
			var power = g.Player(race).State.Resources.Power;
			g.Expect($"{race} tokens in area I", bowl1, power.Bowl1);
			g.Expect($"{race} tokens in area II", bowl2, power.Bowl2);
			g.Expect($"{race} tokens in area III", bowl3, power.Bowl3);
		}

		/// <summary>A pass taking the booster for the next round.</summary>
		public static PassAction Pass(RoundBoosterType booster) => new() { SelectedRoundBooster = booster };

		/// <summary>An upgrade of the structure on a hex to a building type.</summary>
		public static UpgradeExistingStructureAction UpgradeTo(string hexId, BuildingType type) => new()
		{
			TargetHexId = hexId,
			TargetBuildingType = type,
		};

		/// <summary>Answers a tech tile decision with the standard tile below a research area; returns the tile.</summary>
		public static StandardTechnologyTileType ChooseTileBelow(RuleGame g, Race race, ResearchTrackType track)
		{
			var tile = g.Game.BoardState.ResearchBoard.Tracks.Single(t => t.Id == track).StandardTiles.Type;
			g.Play(race, new ChooseTechnologyTileAction { TileId = (int)tile });
			return tile;
		}

		/// <summary>The first round booster nobody holds.</summary>
		public static RoundBoosterType FreeBooster(RuleGame g)
		{
			return g.Game.BoardState.RoundBoosters.AvailableRoundBooster.First(b => !b.IsTaken).Id;
		}
	}
}
