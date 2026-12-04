using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Abstractions;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.Entities;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Logic.Entities.Effects.Costs;
using GaiaProject.Engine.Logic.Entities.Effects.Gains;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Decisions;

namespace GaiaProject.Engine.Logic.ActionHandlers.Rounds
{
	public class PlaceLostPlanetActionHandler : ActionHandlerBase<PlaceLostPlanetAction>
	{
		private MapService _mapService;
		private Hex _targetHex;
		private bool _isInRange;
		private int _requiredQics = 0;

		protected override void InitializeImpl(GaiaProjectGame game, PlaceLostPlanetAction action)
		{
			_mapService = new MapService(game.BoardState.Map);
			_targetHex = _mapService.GetHex(action.HexId);
			_isInRange = IsInRange();
		}

		protected override List<Effect> HandleImpl(GaiaProjectGame game, PlaceLostPlanetAction action)
		{
			var effects = new List<Effect>
			{
				new ClearTempStatsEffect(),
				new BuildingDeployedEffect(BuildingType.LostPlanet, action.HexId),
				new HexColonizedEffect(PlanetType.LostPlanet, _targetHex.SectorId),
			};
			if (this._requiredQics > 0)
			{
				effects.Insert(0, new ResourcesCost(new Resources { Qic = this._requiredQics }));
			}

			// If Geodens, check if they should earn knowledge
			if (Player.RaceId == Race.Geodens)
			{
				var hasPlanetaryInstitute = Player.State.Buildings.PlanetaryInstitute;
				if (hasPlanetaryInstitute)
				{
					effects.Add(new ResourcesGain(new Resources { Knowledge = 3 }, "Planetary Institute"));
				}
			}
			// LF p.15: the Lost Planet counts as a colonized planet
			var darkanians = NewFactions.DarkaniansInstituteGain(game, Player, _targetHex.SectorId);
			if (darkanians != null)
			{
				effects.Add(darkanians);
			}

			// Check if player is scoring points for the mine
			var points = PointUtils.GetPointsForBuildingStructure(BuildingType.Mine, Player.Id, PlanetType.LostPlanet, game, sectorId: _targetHex.SectorId);
			effects.AddRange(points);

			// Check if the new planet is enlarging an existing Federation
			var federationGrowth = FederationGrowthUtils.GetFederationGrowth(_targetHex, Player, _mapService);
			if (federationGrowth != null)
			{
				effects.Add(federationGrowth);
			}

			// Check if other players need to charge power
			var chargePowerEffects = PowerManagementUtils.GetChargePowerEffects(_targetHex, _mapService, action, game);
			effects.AddRange(chargePowerEffects);

			// The mine a spaceship's piece gave comes once the player is left with the end of the turn: passing on here would
			// carry it into a later turn, so the turn does not pass while one is owed
			if (action.AndPass && Player.State.OwedMine == null)
			{
				var someoneCanChargePower = chargePowerEffects.OfType<PendingDecisionEffect>().Any();
				if (someoneCanChargePower)
				{
					effects.Add(new AutoPassAfterPendingDecisionsEffect());
				}
				else
				{
					var nextPlayerId = TurnOrderUtils.GetNextPlayer(action.PlayerId, game, true);
					effects.Add(new PassTurnToPlayerEffect(nextPlayerId));
				}
			}
			else
			{
				effects.Add(new PendingDecisionEffect(new PerformConversionOrPassTurnDecision()));
			}
			return effects;
		}

		protected override (bool isValid, string errorMessage) Validate(GaiaProjectGame game, PlaceLostPlanetAction action)
		{
			if (!IsSpaceHex())
			{
				return (false, "The selected hex is not a space hex");
			}
			if (_targetHex.Spaceship.HasValue)
			{
				return (false, "A spaceship is on this space.");
			}
			if (HasIvitsSpaceStation())
			{
				return (false, "You cannot place the Lost Planet in a hex with an Ivits space station");
			}
			if (HasSatellite())
			{
				return (false, "You cannot place the Lost Planet in a hex with a satellite");
			}
			if (!_isInRange)
			{
				return (false, "The target hex is out of range");
			}
			return (true, null);
		}

		#region Validation

		private bool IsSpaceHex()
		{
			return !_targetHex.ActualPlanetType.HasValue;
		}

		private bool HasIvitsSpaceStation()
		{
			return _targetHex.Buildings.SingleOrDefault(b => b.Type == BuildingType.IvitsSpaceStation) != null;
		}

		private bool HasSatellite()
		{
			return _targetHex.Buildings.Any(b => b.Type == BuildingType.Satellite);
		}

		private bool IsInRange()
		{
			var (hex, requiredQics) = _mapService.GetHexesReachableBy(Player).SingleOrDefault(o => o.hex.Id == _targetHex.Id);
			if (hex == null)
			{
				return false;
			}

			this._requiredQics = requiredQics;
			return Player.State.Resources.Qic >= requiredQics;
		}

		#endregion
	}
}