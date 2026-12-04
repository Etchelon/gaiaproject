using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Abstractions;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;

namespace GaiaProject.Engine.Logic.ActionHandlers.Setup
{
	public class PlaceInitialStructureActionHandler : ActionHandlerBase<PlaceInitialStructureAction>
	{
		private PlayerInGame _player;
		private Hex _targetHex;

		protected override void InitializeImpl(GaiaProjectGame game, PlaceInitialStructureAction action)
		{
			_player = game.Players.First(p => p.Id == action.PlayerId);
			_targetHex = game.BoardState.Map.Hexes.First(h => h.Id == action.TargetHexId);
		}

		protected override List<Effect> HandleImpl(GaiaProjectGame game, PlaceInitialStructureAction action)
		{
			var ret = new List<Effect>();
			var race = _player.RaceId!.Value;
			ret.Add(new HexColonizedEffect(_targetHex.ActualPlanetType.Value, _targetHex.SectorId));
			ret.Add(new BuildingDeployedEffect(StartingPlacement.StartingStructure(race), action.TargetHexId));
			ret.Add(new IncomeVariationEffect(IncomeSource.Buildings));
			var startingShuttleShip = NewFactions.StartsWithShuttleOn(race);
			// Without that ship in play the faction starts without the shuttle
			if (startingShuttleShip.HasValue && LostFleetRules.Ship(game, startingShuttleShip.Value) != null)
			{
				// A placed shuttle, not an exploration: no VP, no power
				ret.Add(new ShuttlePlacedEffect(startingShuttleShip.Value, atStart: true));
			}

			var nextPlayerId = StartingPlacement.Next(game);
			if (nextPlayerId != null)
			{
				ret.Add(new PassTurnToPlayerEffect(nextPlayerId, ActionType.PlaceInitialStructure));
			}
			else
			{
				var lastPlayer = game.Players.OrderBy(p => p.TurnOrder).Last();
				ret.Add(new PassTurnToPlayerEffect(lastPlayer.Id, ActionType.SelectStartingRoundBooster));
				ret.Add(new GotoSubphaseEffect(SetupSubPhase.SelectRoundBoosters));
			}
			return ret;
		}

		protected override (bool isValid, string errorMessage) Validate(GaiaProjectGame game, PlaceInitialStructureAction action)
		{
			if (IsSpaceHex())
			{
				return (false, $"Player cannot place a starting mine on an empty space hex.");
			}
			var race = _player.RaceId!.Value;
			var startingType = StartingPlacement.StartingPlanetType(race);
			if (_targetHex.PlanetType != startingType)
			{
				return (false, NewFactions.IsNew(race)
					? $"The {race} start on a planet of type {startingType} (LF p.13), not {_targetHex.PlanetType}."
					: $"Player cannot place a starting mine on hex of type {_targetHex.PlanetType} because it is not of its native planet type.");
			}
			if (!HexIsEmpty())
			{
				return (false, $"Player cannot place another starting mine on this hex.");
			}
			return (true, null);
		}

		#region Validation

		private bool IsSpaceHex()
		{
			return !_targetHex.PlanetType.HasValue;
		}

		private bool HexIsEmpty()
		{
			return !_targetHex.Buildings.Any();
		}

		#endregion
	}
}
