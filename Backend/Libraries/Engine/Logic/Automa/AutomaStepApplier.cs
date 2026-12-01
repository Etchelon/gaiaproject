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
		/// <summary>
		/// Applies the step and records its events on the turn with the given action id. Without one (the planner's
		/// copy of the game) nothing is recorded.
		/// </summary>
		public static void Apply(GaiaProjectGame game, AutomaStep step, int? actionId = null)
		{
			void Record(MoveEvent evt)
			{
				if (actionId.HasValue)
				{
					evt.PlayerId = PlayerInGame.AutomaId;
					game.RecordEvent(actionId, evt);
				}
			}

			switch (step)
			{
				case BuildMineStep mine:
					BuildMine(game, mine, actionId);
					break;
				case UpgradeStep upgrade:
					new BuildingDeployedEffect(
						upgrade.To,
						upgrade.HexId,
						upgrade.From == BuildingType.ResearchLab && upgrade.To == BuildingType.TradingStation ? BuildingType.ResearchLab : null)
					{
						PlayerId = PlayerInGame.AutomaId,
						ActionId = actionId,
						RecordsEvents = actionId.HasValue,
					}.ApplyTo(game);
					break;
				case PowerQicStep { Power: { } power }:
					game.BoardState.ResearchBoard.PowerActions.Single(a => a.Type == power).IsAvailable = false;
					Record(new MoveEvent { Kind = MoveEventKind.ActionSpaceUsed, Space = ActionSpaceKind.Power, SpaceId = (int)power });
					break;
				case PowerQicStep { Qic: { } qic }:
					game.BoardState.ResearchBoard.QicActions.Single(a => a.Type == qic).IsAvailable = false;
					Record(new MoveEvent { Kind = MoveEventKind.ActionSpaceUsed, Space = ActionSpaceKind.Qic, SpaceId = (int)qic });
					break;
				case ResearchStep research:
					Research(game, research, Record);
					break;
				default:
					throw new ArgumentOutOfRangeException(nameof(step), step, "Unknown Automa step.");
			}
		}

		private static void BuildMine(GaiaProjectGame game, BuildMineStep step, int? actionId)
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
			new BuildingDeployedEffect(BuildingType.Mine, hex.Id)
			{
				PlayerId = PlayerInGame.AutomaId,
				ActionId = actionId,
				RecordsEvents = actionId.HasValue,
			}.ApplyTo(game);
			if (isTransdim)
			{
				hex.WasGaiaformed = true;
			}
		}

		private static void Research(GaiaProjectGame game, ResearchStep step, Action<MoveEvent> record)
		{
			if (step.TakesAdvancedTile)
			{
				var track = game.BoardState.ResearchBoard.Tracks.Single(t => t.Id == step.Track);
				track.IsAdvancedTileAvailable = false;
				record(new MoveEvent { Kind = MoveEventKind.TechnologyTileTaken, Tile = (int)track.AdvancedTileType, Advanced = true });
				return;
			}
			var advancement = game.GetPlayer(PlayerInGame.AutomaId).State.ResearchAdvancements.Single(a => a.Track == step.Track);
			advancement.Steps += 1;
			record(new MoveEvent { Kind = MoveEventKind.ResearchStep, Track = step.Track, FromLevel = advancement.Steps - 1, ToLevel = advancement.Steps });
		}
	}
}
