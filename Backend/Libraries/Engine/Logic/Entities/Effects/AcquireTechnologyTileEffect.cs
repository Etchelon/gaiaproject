using System;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Players;

namespace GaiaProject.Engine.Logic.Entities.Effects
{
	public class AcquireTechnologyTileEffect : Effect
	{
		public int TileId { get; }
		public bool Advanced { get; }
		public StandardTechnologyTileType? CoveredStandardTile { get; set; }

		public AcquireTechnologyTileEffect(int tileId, bool advanced, StandardTechnologyTileType? coveredStandardTile = null)
		{
			TileId = tileId;
			Advanced = advanced;
			CoveredStandardTile = coveredStandardTile;
		}

		/// <summary>
		/// Applies this effect to the supplied game, modifying it
		/// </summary>
		/// <param name="game">The game state to modify</param>
		public override void ApplyTo(GaiaProjectGame game)
		{
			string log;
			var player = game.GetPlayer(PlayerId);
			game.RecordEvent(ActionId, new MoveEvent
			{
				Kind = MoveEventKind.TechnologyTileTaken,
				PlayerId = PlayerId,
				Tile = TileId,
				Advanced = Advanced,
				CoveredTile = CoveredStandardTile,
			});
			if (Advanced)
			{
				var newTile = new AdvancedTechnologyTile
				{
					Id = (AdvancedTechnologyTileType)TileId,
					CoveredTile = CoveredStandardTile!.Value,
					Used = false
				};
				player.State.AdvancedTechnologyTiles.Add(newTile);
				var coveredTile = player.State.StandardTechnologyTiles.Single(st => st.Id == CoveredStandardTile);
				coveredTile.CoveredByAdvancedTile = true;
				coveredTile.Used = false;
				// The tile of the scoring board extension (LF p.5), or else of a research area; neither is refilled (RB p.13)
				var extension = LostFleetRules.ExtensionHolding(game, newTile.Id);
				if (extension != null)
				{
					extension.IsAdvancedTileAvailable = false;
				}
				else
				{
					var tilesTrack = game.BoardState.ResearchBoard.Tracks.Single(t => t.AdvancedTileType == newTile.Id);
					tilesTrack.IsAdvancedTileAvailable = false;
				}
				log = $"acquires advanced tile {newTile.Id.ToDescription()}, covering standard tile {CoveredStandardTile!.Value.ToDescription()}";
			}
			else
			{
				var newTile = new StandardTechnologyTile
				{
					Id = (StandardTechnologyTileType)TileId,
					CoveredByAdvancedTile = false,
					Used = false
				};
				player.State.StandardTechnologyTiles.Add(newTile);
				var trackWithTile = game.BoardState.ResearchBoard
					.Tracks.SingleOrDefault(t => t.StandardTiles.Type == newTile.Id);
				if (trackWithTile != null)
				{
					--trackWithTile.StandardTiles.Remaining;
				}
				else
				{
					// A tile of the lower row, or else of a spaceship's stack (LF p.10)
					// Validation keeps a tile that lies nowhere out; a move that skipped it fails here with the reason
					var pile = game.BoardState.ResearchBoard.FreeStandardTiles.FirstOrDefault(t => t.Type == newTile.Id)
						?? LostFleetRules.ShipWithTechTile(game, newTile.Id)?.TechTiles
						?? throw new InvalidOperationException($"Standard tile {newTile.Id} lies neither on the research board nor on a spaceship.");
					--pile.Remaining;
				}
				log = $"acquires standard tile {newTile.Id.ToDescription()}";
			}
		}
	}
}