using System;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.Logic.Automa
{
	/// <summary>
	/// Applies a chosen Automa step to the game in place. The Automa pays nothing and gains no resources, VP, income,
	/// technology tile, federation token or Lost Planet from a step.
	/// </summary>
	public static class AutomaStepApplier
	{
		public static void Apply(GaiaProjectGame game, AutomaStep step)
		{
			switch (step)
			{
				case BuildMineStep mine:
					BuildMine(game, mine);
					break;
				case UpgradeStep upgrade:
					new BuildingDeployedEffect(
						upgrade.To,
						upgrade.HexId,
						upgrade.From == BuildingType.ResearchLab && upgrade.To == BuildingType.TradingStation ? BuildingType.ResearchLab : null)
					{
						PlayerId = PlayerInGame.AutomaId
					}.ApplyTo(game);
					break;
				case PowerQicStep { Power: { } power }:
					game.BoardState.ResearchBoard.PowerActions.Single(a => a.Type == power).IsAvailable = false;
					break;
				case PowerQicStep { Qic: { } qic }:
					game.BoardState.ResearchBoard.QicActions.Single(a => a.Type == qic).IsAvailable = false;
					break;
				case ResearchStep research:
					Research(game, research);
					break;
				default:
					throw new ArgumentOutOfRangeException(nameof(step), step, "Unknown Automa step.");
			}
		}

		private static void BuildMine(GaiaProjectGame game, BuildMineStep step)
		{
			var automa = game.GetPlayer(PlayerInGame.AutomaId);
			var hexes = game.BoardState.Map.Hexes;
			var hex = hexes.Single(h => h.Id == step.HexId);
			var hasNeighbour = hexes.Any(h => AutomaSelection.Distance(h, hex) == 1 && h.Buildings.Any(b => b.PlayerId == PlayerInGame.AutomaId));
			if (!hasNeighbour)
			{
				automa.State.Buildings.Satellites += 1;
			}

			var isTransdim = hex.PlanetType == PlanetType.Transdim;
			new HexColonizedEffect(isTransdim ? PlanetType.Gaia : hex.PlanetType, hex.SectorId) { PlayerId = PlayerInGame.AutomaId }.ApplyTo(game);
			new BuildingDeployedEffect(BuildingType.Mine, hex.Id) { PlayerId = PlayerInGame.AutomaId }.ApplyTo(game);
			if (isTransdim)
			{
				hex.WasGaiaformed = true;
			}
		}

		private static void Research(GaiaProjectGame game, ResearchStep step)
		{
			if (step.TakesAdvancedTile)
			{
				game.BoardState.ResearchBoard.Tracks.Single(t => t.Id == step.Track).IsAdvancedTileAvailable = false;
				return;
			}
			game.GetPlayer(PlayerInGame.AutomaId).State.ResearchAdvancements.Single(a => a.Track == step.Track).Steps += 1;
		}
	}
}
