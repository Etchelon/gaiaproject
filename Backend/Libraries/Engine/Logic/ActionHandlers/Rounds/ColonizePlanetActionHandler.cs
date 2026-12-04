using System.Collections.Generic;
using System.Diagnostics;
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
	public class ColonizePlanetActionHandler : ActionHandlerBase<ColonizePlanetAction>
	{
		private ActionContext _ctx;
		private Hex _targetHex;
		private MapService _mapService;
		private bool _isGaiaformedTransdim;
		private bool _isLantidsParasiteMine;
		private bool _isInRange;
		private int _requiredQics = 0;
		private bool _isGrantedMine;

		protected override void InitializeImpl(GaiaProjectGame game, ColonizePlanetAction action)
		{
			_ctx = new ActionContext(action, game);
			_targetHex = game.BoardState.Map.Hexes.Single(h => h.Id == action.TargetHexId);
			_mapService = new MapService(game.BoardState.Map);
			_isGaiaformedTransdim = ColonizationUtils.IsGaiaformedTransdim(Player, _targetHex);
			_isLantidsParasiteMine = ColonizationUtils.IsLantidsParasiteMine(Player, _targetHex);
			// Read before anything changes the player's moves; the replay of a rollback reads it here too
			_isGrantedMine = GrantedMines.IsDue(Player);
			// Calculate requiredQics as a side effect of IsInRange() here.
			// So that when rolling back the game state (without validation) the value is still calculated
			_isInRange = IsInRange();
		}

		protected override List<Effect> HandleImpl(GaiaProjectGame game, ColonizePlanetAction action)
		{
			var effects = new List<Effect>
			{
				GetActionCost(out var nSteps),
				new IncomeVariationEffect(IncomeSource.Buildings),
				// Clears the mark of a spaceship action too
				new ClearTempStatsEffect(),
				new BuildingDeployedEffect(BuildingType.Mine, _targetHex.Id)
			};
			// The mine a spaceship's piece gave is built: it is owed no more
			if (_isGrantedMine)
			{
				effects.Add(new OwedMineEffect(null));
			}
			// LF p.10: the Gaiaformer is retired instead of standing on the asteroids
			if (ColonizationUtils.RetiresAGaiaformer(Player, _targetHex))
			{
				effects.Add(new GaiaformerRetiredEffect(_targetHex.Id));
			}

			// Check if player is scoring points for the mine
			Debug.Assert(_targetHex.ActualPlanetType.HasValue, "_targetHex.PlanetType != null");
			var points = PointUtils.GetPointsForBuildingStructure(BuildingType.Mine, Player.Id, _targetHex.ActualPlanetType.Value, game, _isLantidsParasiteMine, _targetHex.SectorId);
			effects.AddRange(points);
			// LF p.10: 6 VP for a protoplanet; the author's call: none for the Lantids' mine beside another player's, which is the
			// base game's mine on a planet already colonized
			if (_targetHex.PlanetType == PlanetType.Protoplanet && !_isLantidsParasiteMine)
			{
				effects.Add(new PointsGain(6, "Protoplanet"));
			}
			// Free steps included; a Gaia planet, asteroids and the Lantids' mine beside another player's take none
			effects.AddRange(PointUtils.GetPointsForTerraformingSteps(Player.Id, nSteps, game));

			var isNewPlanetType = !Player.State.KnownPlanetTypes.Contains(_targetHex.ActualPlanetType.Value);
			effects.Add(new HexColonizedEffect(
				_isLantidsParasiteMine ? (PlanetType?)null : _targetHex.ActualPlanetType.Value,
				_targetHex.SectorId
			));

			var hasPlanetaryInstitute = Player.State.Buildings.PlanetaryInstitute;
			// If Geodens, check if they should earn knowledge
			if (Player.RaceId == Race.Geodens && hasPlanetaryInstitute && isNewPlanetType)
			{
				effects.Add(new ResourcesGain(new Resources { Knowledge = 3 }, "Planetary Institute"));
			}
			// Only the Lantids build a mine beside another player's, but the guard keeps it plain: it colonizes no planet
			if (!_isLantidsParasiteMine)
			{
				var darkanians = NewFactions.DarkaniansInstituteGain(game, Player, _targetHex.SectorId);
				if (darkanians != null)
				{
					effects.Add(darkanians);
				}
			}

			// With fewer than 4 players in a Lost Fleet game an adjustment tile covers the institute's ability (LF p.8)
			if (Player.RaceId == Race.Lantids && hasPlanetaryInstitute)
			{
				effects.AddRange(BaseFactionChanges.LantidsInstituteGains(
					BaseFactionChanges.LantidsInstituteTile(game),
					_isLantidsParasiteMine,
					_targetHex.PlanetType == TerraformationUtils.GetRaceNativePlanetType(Race.Lantids)
				));
			}

			// Check if the new planet is enlarging an existing Federation
			var federationGrowth = FederationGrowthUtils.GetFederationGrowth(_targetHex, Player, _mapService);
			if (federationGrowth != null)
			{
				effects.Add(federationGrowth);
			}

			// Check if other players should gain power
			var chargePowerEffects = PowerManagementUtils.GetChargePowerEffects(_targetHex, _mapService, action, game);
			effects.AddRange(chargePowerEffects);

			if (action.AndPass)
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

		protected override (bool isValid, string errorMessage) Validate(GaiaProjectGame game, ColonizePlanetAction action)
		{
			// Before anything else reads the planet type of the hex
			if (!HoldsAPlanetToColonize(out var reason))
			{
				return (false, reason);
			}
			// The Eclipse's credit action (LF p.14) was paid for a mine on asteroids
			if (ColonizationUtils.OwesTheEclipsesMine(Player) && _targetHex.PlanetType != PlanetType.Asteroids)
			{
				return (false, "Your spaceship action builds a mine on asteroids.");
			}
			// Free terraforming steps (a power action, booster 4, the T F Mars' credit action) are for a planet that needs
			// terraforming: neither asteroids nor a Gaia planet, printed or turned Gaia, take any (owner ruling 2026-12-03)
			if (Player.State.TempTerraformationSteps.HasValue)
			{
				if (_targetHex.PlanetType == PlanetType.Asteroids)
				{
					return (false, "Asteroids take no terraforming: the mine of a terraforming action cannot go there.");
				}
				if (_targetHex.ActualPlanetType == PlanetType.Gaia)
				{
					return (false, "A Gaia planet takes no terraforming: the mine of a terraforming action cannot go there.");
				}
			}
			if (!IsHexAvailable(out reason))
			{
				return (false, reason);
			}
			if (!HasMinesAvailable())
			{
				return (false, "You have no mines left to build");
			}
			if (!_isInRange)
			{
				return (false, "The target hex is out of range");
			}
			if (!CanPayCosts(out reason))
			{
				return (false, reason);
			}
			return (true, null);
		}

		#region Validation

		private bool HoldsAPlanetToColonize(out string reason)
		{
			reason = _targetHex.Spaceship.HasValue ? "A spaceship is on this space."
				: !_targetHex.PlanetType.HasValue ? "There is no planet on this space."
				: null;
			return reason == null;
		}

		private bool IsHexAvailable(out string reason)
		{
			reason = null;
			if (_isGaiaformedTransdim)
			{
				return true;
			}

			var isOwnedByAnotherPlayer = _targetHex.Buildings.Any(b => b.PlayerId != Player.Id);
			if (isOwnedByAnotherPlayer && !_isLantidsParasiteMine)
			{
				reason = "The target hex is already owned by another player";
				return false;
			}
			var isOwnedByPlayer = _targetHex.Buildings.Any(b => b.PlayerId == Player.Id && b.Type != BuildingType.Gaiaformer);
			if (isOwnedByPlayer)
			{
				reason = "You have already colonized the target hex";
				return false;
			}

			return true;
		}

		private bool HasMinesAvailable()
		{
			return BuildingUtils.HasSpareBuildingsOfType(BuildingType.Mine, Player);
		}

		private bool IsInRange()
		{
			if (_isGaiaformedTransdim)
			{
				return true;
			}
			// LF p.15: the token's mine is of limitless range, and asks no Q.I.C. for it
			if (_isGrantedMine && Player.State.OwedMine == GrantedMine.AnyRange)
			{
				return true;
			}
			var (hex, requiredQics) = _mapService.GetHexesReachableBy(Player).SingleOrDefault(o => o.hex.Id == _targetHex.Id);
			if (hex == null)
			{
				return false;
			}

			this._requiredQics = requiredQics;
			return Player.State.Resources.Qic >= requiredQics;
		}

		private bool CanPayCosts(out string reason)
		{
			return ColonizationUtils.CanPayColonizationCost(_ctx, _targetHex, this._requiredQics, out reason);
		}

		#endregion

		private ResourcesCost GetActionCost(out int nSteps)
		{
			return ColonizationUtils.GetColonizationCost(Player, _targetHex, this._requiredQics, out nSteps);
		}
	}
}
