using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Abstractions;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;

namespace GaiaProject.Engine.Logic.ActionHandlers.Setup
{
	public class AdjustSectorsActionHandler : ActionHandlerBase<AdjustSectorsAction>
	{
		private MapService _mapService;
		private Map _newMapState;
		private bool _onlySpaceSectors;

		protected override void InitializeImpl(GaiaProjectGame game, AdjustSectorsAction action)
		{
			_mapService = new MapService(game.BoardState.Map, true);
			// LF p.4: only space sectors turn. Checked before turning, so that Validate refuses any other tile cleanly
			_onlySpaceSectors = action.Adjustments.All(adj => IsSpaceSector(game.BoardState.Map, adj.SectorId));
			if (!_onlySpaceSectors)
			{
				return;
			}
			action.Adjustments.ForEach(adj =>
			{
				var clockwise = adj.Rotation < 0;
				_mapService.RotateSector(adj.SectorId, Math.Abs(adj.Rotation), clockwise);
			});
			_newMapState = _mapService.Map;
		}

		protected override List<Effect> HandleImpl(GaiaProjectGame game, AdjustSectorsAction action)
		{
			var firstPlayer = game.Players.OrderBy(p => p.TurnOrder).First();
			return new List<Effect>
			{
				new GotoSubphaseEffect(SetupSubPhase.SelectRaces),
				new PassTurnToPlayerEffect(firstPlayer.Id, ActionType.SelectRace),
				new MapAdjustedEffect(_newMapState)
			};
		}

		protected override (bool isValid, string errorMessage) Validate(GaiaProjectGame game, AdjustSectorsAction action)
		{
			if (!_onlySpaceSectors)
			{
				return (false, "Only space sectors can be rotated.");
			}
			var (isValid, invalidHexes) = _mapService.FindInvalidHexes();
			if (!isValid)
			{
				return (false, $"The map as you adjusted it is invalid. The following hexes are now adjacent: {string.Join(", ", invalidHexes)}");
			}
			return (true, null);
		}

		/// <summary>A sector of the map whose hexes are all of a space sector: an unknown sector is none.</summary>
		private static bool IsSpaceSector(Map map, string sectorId)
		{
			var hexes = map.Hexes.Where(h => h.SectorId == sectorId).ToList();
			return hexes.Count > 0 && hexes.All(h => h.TileKind == TileKind.SpaceSector);
		}
	}
}
