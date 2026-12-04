using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using GaiaProject.Common.Reflection;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.ViewModels.Actions;

namespace GaiaProject.Server.Games;

/// <summary>
/// The posted JSON of an action as the Engine's PlayerAction: dispatched on its numeric Type, then read into the request
/// class of ViewModels/Actions for that type.
/// </summary>
internal static class ActionReader
{
	/// <summary>
	/// As leniently as the old server's Newtonsoft read the request classes: keys in any letter case, numbers (enums
	/// too) written as strings. Only ever used to read.
	/// </summary>
	private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
	{
		Converters = { new JsonStringEnumConverter() },
	};

	/// <summary>The Automa's two actions: played by the server in a loop, never posted.</summary>
	public static bool IsPlayedByTheServer(JsonElement action)
	{
		var actionType = (ActionType)ReadType(action);
		return actionType is ActionType.AutomaSetup or ActionType.AutomaTurn;
	}

	public static PlayerAction Read(JsonElement action)
	{
		var actionType = (ActionType)ReadType(action);
		var phase = actionType.GetAttributeOfType<AvailableInPhaseAttribute>().Phase;
		return phase == GamePhase.Setup
			? GetSetupAction(action)
			: GetRoundsAction(action);
	}

	/// <summary>
	/// The "Type" key exactly as written (PascalCase), as the old server looked it up: missing, it is 0; a number written
	/// as a string counts. Anything else throws, as there.
	/// </summary>
	private static int ReadType(JsonElement action)
	{
		if (!action.TryGetProperty(nameof(ActionViewModel.Type), out var type))
		{
			return 0;
		}
		return type.ValueKind == JsonValueKind.String
			? int.Parse(type.GetString()!, CultureInfo.InvariantCulture)
			: type.GetInt32();
	}

	private static PlayerAction GetSetupAction(JsonElement action)
	{
		var typeEnum = (ActionType)ReadType(action);
		switch (typeEnum)
		{
			default:
				throw new NotImplementedException();
			case ActionType.SelectRace:
				{
					var actionVm = action.Deserialize<SelectRaceActionViewModel>(Options)!;
					return new SelectRaceAction
					{
						Race = actionVm.Race,
					};
				}
			case ActionType.AdjustSectors:
				{
					var actionVm = action.Deserialize<AdjustSectorsActionViewModel>(Options)!;
					return new AdjustSectorsAction
					{
						Adjustments = actionVm.Adjustments.Select(o => new AdjustSectorsAction.SectorAdjustment
						{
							SectorId = o.SectorId,
							Rotation = o.Rotation,
						})
						.ToList(),
					};
				}
			case ActionType.BidForRace:
				{
					var actionVm = action.Deserialize<BidForRaceActionViewModel>(Options)!;
					return new BidForRaceAction
					{
						Race = actionVm.Race,
						Points = actionVm.Points,
					};
				}
			case ActionType.PlaceInitialStructure:
				{
					var actionVm = action.Deserialize<PlaceInitialStructureActionViewModel>(Options)!;
					return new PlaceInitialStructureAction
					{
						TargetHexId = actionVm.HexId,
					};
				}
			case ActionType.SelectStartingRoundBooster:
				{
					var actionVm = action.Deserialize<SelectRoundBoosterActionViewModel>(Options)!;
					return new SelectStartingRoundBoosterAction
					{
						Booster = actionVm.Booster,
					};
				}
		}
	}

	private static PlayerAction GetRoundsAction(JsonElement action)
	{
		var typeEnum = (ActionType)ReadType(action);
		switch (typeEnum)
		{
			default:
				throw new NotImplementedException();
			case ActionType.PassTurn:
				{
					return new PassTurnAction();
				}
			case ActionType.ColonizePlanet:
				{
					var actionVm = action.Deserialize<ColonizePlanetActionViewModel>(Options)!;
					return new ColonizePlanetAction
					{
						TargetHexId = actionVm.HexId,
						AndPass = actionVm.AndPass
					};
				}
			case ActionType.UpgradeExistingStructure:
				{
					var actionVm = action.Deserialize<UpgradeExistingStructureActionViewModel>(Options)!;
					return new UpgradeExistingStructureAction
					{
						TargetHexId = actionVm.HexId,
						TargetBuildingType = actionVm.TargetBuilding,
						AndPass = actionVm.AndPass
					};
				}
			case ActionType.ResearchTechnology:
				{
					var actionVm = action.Deserialize<ResearchTechnologyActionViewModel>(Options)!;
					return new ResearchTechnologyAction
					{
						TrackId = actionVm.Track
					};
				}
			case ActionType.ChooseTechnologyTile:
				{
					var actionVm = action.Deserialize<ChooseTechnologyTileActionViewModel>(Options)!;
					return new ChooseTechnologyTileAction
					{
						TileId = actionVm.TileId,
						Advanced = actionVm.Advanced,
						CoveredTileId = (StandardTechnologyTileType?)actionVm.CoveredTileId
					};
				}
			case ActionType.ChargePower:
				{
					var actionVm = action.Deserialize<ChargeOrDeclinePowerActionViewModel>(Options)!;
					return new ChargePowerAction
					{
						Accepted = actionVm.Accepted
					};
				}
			case ActionType.Pass:
				{
					var actionVm = action.Deserialize<PassActionViewModel>(Options)!;
					return new PassAction
					{
						SelectedRoundBooster = actionVm.SelectedRoundBooster,
					};
				}
			case ActionType.Conversions:
				{
					var actionVm = action.Deserialize<ConversionsActionViewModel>(Options)!;
					return new ConversionsAction
					{
						Conversions = actionVm.Conversions
					};
				}
			case ActionType.StartGaiaProject:
				{
					var actionVm = action.Deserialize<StartGaiaProjectActionViewModel>(Options)!;
					return new StartGaiaProjectAction
					{
						HexId = actionVm.HexId
					};
				}
			case ActionType.SortIncomes:
				{
					var actionVm = action.Deserialize<SortIncomesActionViewModel>(Options)!;
					return new SortIncomesAction
					{
						SortedIncomes = actionVm.SortedIncomes
					};
				}
			case ActionType.ChooseTinkeringTile:
				{
					var actionVm = action.Deserialize<ChooseTinkeringTileActionViewModel>(Options)!;
					return new ChooseTinkeringTileAction
					{
						Tile = actionVm.Tile
					};
				}
			case ActionType.Power:
				{
					var actionVm = action.Deserialize<PowerActionViewModel>(Options)!;
					return new PowerAction
					{
						ActionId = actionVm.Id
					};
				}
			case ActionType.Qic:
				{
					var actionVm = action.Deserialize<QicActionViewModel>(Options)!;
					return new QicAction
					{
						ActionId = actionVm.Id
					};
				}
			case ActionType.UseTechnologyTile:
				{
					var actionVm = action.Deserialize<UseTechnologyTileActionViewModel>(Options)!;
					return new UseTechnologyTileAction
					{
						TileId = actionVm.TileId,
						Advanced = actionVm.Advanced
					};
				}
			case ActionType.UseRoundBooster:
				{
					return new UseRoundBoosterAction();
				}
			case ActionType.BescodsResearchProgress:
				{
					return new BescodsResearchProgressAction();
				}
			case ActionType.GleensBoostRange:
				{
					return new GleensBoostRangeAction();
				}
			case ActionType.SpaceGiantsBuildMine:
				{
					return new SpaceGiantsBuildMineAction();
				}
			case ActionType.TinkeroidsUseTinkeringTile:
				{
					return new TinkeroidsUseTinkeringTileAction();
				}
			case ActionType.IvitsPlaceSpaceStation:
				{
					var actionVm = action.Deserialize<IvitsPlaceSpaceStationActionViewModel>(Options)!;
					return new IvitsPlaceSpaceStationAction
					{
						HexId = actionVm.HexId
					};
				}
			case ActionType.AmbasSwapPlanetaryInstituteAndMine:
				{
					var actionVm = action.Deserialize<AmbasSwapPlanetaryInstituteAndMineActionViewModel>(Options)!;
					return new AmbasSwapPlanetaryInstituteAndMineAction
					{
						HexId = actionVm.HexId
					};
				}
			case ActionType.FiraksDowngradeResearchLab:
				{
					var actionVm = action.Deserialize<FiraksDowngradeResearchLabActionViewModel>(Options)!;
					return new FiraksDowngradeResearchLabAction
					{
						HexId = actionVm.HexId
					};
				}
			case ActionType.MoweydsPlacePowerRing:
				{
					var actionVm = action.Deserialize<MoweydsPlacePowerRingActionViewModel>(Options)!;
					return new MoweydsPlacePowerRingAction
					{
						HexId = actionVm.HexId
					};
				}
			case ActionType.ItarsBurnPowerForTechnologyTile:
				{
					var actionVm = action.Deserialize<ItarsBurnPowerForTechnologyTileActionViewModel>(Options)!;
					return new ItarsBurnPowerForTechnologyTileAction
					{
						Accepted = actionVm.Accepted
					};
				}
			case ActionType.TerransDecideIncome:
				{
					var actionVm = action.Deserialize<TerransDecideIncomeActionViewModel>(Options)!;
					return new TerransDecideIncomeAction
					{
						Credits = actionVm.Credits,
						Ores = actionVm.Ores,
						Knowledge = actionVm.Knowledge,
						Qic = actionVm.Qic
					};
				}
			case ActionType.UseRightAcademy:
				{
					return new UseRightAcademyAction();
				}
			case ActionType.FormFederation:
				{
					var actionVm = action.Deserialize<FormFederationActionViewModel>(Options)!;
					return new FormFederationAction
					{
						SelectedBuildings = actionVm.SelectedBuildings,
						SelectedSatellites = actionVm.SelectedSatellites,
						SelectedFederationToken = actionVm.SelectedFederationToken
					};
				}
			case ActionType.PlaceLostPlanet:
				{
					var actionVm = action.Deserialize<PlaceLostPlanetActionViewModel>(Options)!;
					return new PlaceLostPlanetAction
					{
						HexId = actionVm.HexId,
						AndPass = actionVm.AndPass
					};
				}
			case ActionType.RescoreFederationToken:
				{
					var actionVm = action.Deserialize<RescoreFederationTokenActionViewModel>(Options)!;
					return new RescoreFederationTokenAction
					{
						Token = actionVm.Token
					};
				}
			case ActionType.TaklonsLeech:
				{
					var actionVm = action.Deserialize<TaklonsLeechActionViewModel>(Options)!;
					return new TaklonsLeechAction
					{
						Accepted = actionVm.Accepted,
						ChargeFirstThenToken = actionVm.ChargeFirstThenToken
					};
				}
			case ActionType.AcceptOrDeclineLastStep:
				{
					var actionVm = action.Deserialize<AcceptOrDeclineLastStepActionViewModel>(Options)!;
					return new AcceptOrDeclineLastStepAction
					{
						Accepted = actionVm.Accepted,
						Track = actionVm.Track
					};
				}
			case ActionType.ExploreSpaceship:
				{
					var actionVm = action.Deserialize<ExploreSpaceshipActionViewModel>(Options)!;
					return new ExploreSpaceshipAction
					{
						Ship = actionVm.Ship
					};
				}
			case ActionType.ShipAction:
				{
					var actionVm = action.Deserialize<ShipActionViewModel>(Options)!;
					return new ShipActionAction
					{
						Ship = actionVm.Ship,
						Space = actionVm.Space
					};
				}
			case ActionType.ExamineArtifact:
				{
					var actionVm = action.Deserialize<ExamineArtifactActionViewModel>(Options)!;
					return new ExamineArtifactAction
					{
						Artifact = actionVm.Artifact
					};
				}
		}
	}
}
