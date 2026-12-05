using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Players;
using GaiaProject.Engine.Model.Rounds;
using GaiaProject.Engine.Model.Setup;

namespace GaiaProject.Engine.Logic.Utils
{
	public static class Factory
	{
		public static SetupPhase InitialSetupPhase(string initialPlayerId, List<PlayerInGame> players, GameOptions options)
		{
			var nPlayers = players.Count;
			SetupSubPhase subPhase;
			AuctionState auctionState = null;
			// TODO: make it a pure method and return starting player Id and his ActionState
			var firstPlayer = players.OrderBy(p => p.TurnOrder).First();
			if (options.RotateSectorsInSetup)
			{
				if (options.FactionSelectionMode == RaceSelectionMode.Random)
				{
					throw new ArgumentException("You cannot have sector rotation with randomized factions", nameof(options));
				}
				subPhase = SetupSubPhase.LastPlayerAssemblesMap;
				// The races are picked once the map is adjusted: an auction needs its state then, as below
				if (options.Auction)
				{
					auctionState = AuctionState.InitBeforeRaceSelection();
				}
				// In a solo game the person rotates the sectors, even though the Automa comes last in turn order
				var lastPlayer = players.Where(p => !p.IsAutoma).OrderBy(p => p.TurnOrder).Last();
				lastPlayer.Actions = ActionState.FromAction(ActionType.AdjustSectors);
			}
			else if (options.Auction)
			{
				if (options.FactionSelectionMode == RaceSelectionMode.Random)
				{
					subPhase = SetupSubPhase.Auction;
					var races = RaceUtils.RandomizeRaces(nPlayers, options.Expansion);
					auctionState = AuctionState.FromAvailableRaces(races);
					firstPlayer.Actions = ActionState.FromAction(ActionType.BidForRace);
				}
				else
				{
					subPhase = SetupSubPhase.SelectRaces;
					auctionState = AuctionState.InitBeforeRaceSelection();
					firstPlayer.Actions = ActionState.FromAction(ActionType.SelectRace);
				}
			}
			else
			{
				if (options.FactionSelectionMode == RaceSelectionMode.Random)
				{
					subPhase = SetupSubPhase.InitialPlacement;
					var first = StartingPlacement.First(players.Select(p => new SeatedFaction(p.Id, p.RaceId!.Value, p.TurnOrder)));
					players.Single(p => p.Id == first).Actions = ActionState.FromAction(ActionType.PlaceInitialStructure);
				}
				else
				{
					subPhase = SetupSubPhase.SelectRaces;
					firstPlayer.Actions = ActionState.FromAction(ActionType.SelectRace);
				}
			}

			return new SetupPhase
			{
				SubPhase = subPhase,
				AuctionState = auctionState,
			};
		}

		public static RoundsPhase InitialRoundsPhase(GaiaProjectGame game)
		{
			var firstPlayer = game.Players.OrderBy(p => p.TurnOrder).First();
			firstPlayer.Actions.ResetForNewRound().MustTakeMainAction();
			return new RoundsPhase();
		}

		/// <param name="expansion">The game's expansion: The Lost Fleet adjusts some factions' start (BaseFactionChanges.AtStart).</param>
		public static PlayerState InitialPlayerState(Race race, int turnOrder, int startingVPs = 10, int? auctionPoints = null, Expansion expansion = Expansion.None)
		{
			var state = new PlayerState
			{
				CurrentRoundTurnOrder = turnOrder,
				NextRoundTurnOrder = null,
				Points = startingVPs,
				AuctionPoints = auctionPoints,
				Range = RaceUtils.GetRaceInitialLevel(race, RaceUtils.Feature.InitialNavigationRange),
				TerraformingCost = RaceUtils.GetRaceInitialLevel(race, RaceUtils.Feature.InitialTerraformingCost),
				Federations = new List<Federation>(),
				AdvancedTechnologyTiles = new List<AdvancedTechnologyTile>(),
				StandardTechnologyTiles = new List<StandardTechnologyTile>(),
				Resources = InitialResources(race),
				Gaiaformers = Enumerable.Range(0, 3).Select(n => InitialGaiaformerState(n, race)).ToList(),
				RoundBooster = null,
				Incomes = IncomeUtils.GetBaseIncomes(race),
				ResearchAdvancements = GetInitialResearchAdvancements(race),
				Buildings = DeployedBuildings.None()
			};
			// LF p.2, p.13: the Tinkeroids' six tinkering tiles. Only a state made here has them: a Tinkeroids state stored
			// before them keeps none, and plays without them
			if (race == Race.Tinkeroids)
			{
				state.TinkeringTiles = TinkeringTiles.All.ToList();
			}
			return BaseFactionChanges.AtStart(race, state, expansion);
		}

		public static PlayerState InitialAutomaState(Race faction, AutomaDifficulty difficulty, Expansion expansion)
		{
			var setupTrack = AutomaFactions.Get(faction).SetupTrack;
			return new PlayerState
			{
				CurrentRoundTurnOrder = 2,
				Points = AutomaRules.StartingVp(difficulty, expansion),
				ResearchAdvancements = Enum.GetValues<ResearchTrackType>()
					.Select(track => new ResearchAdvancement { Track = track, Steps = track == setupTrack ? 1 : 0 })
					.ToList(),
				Resources = new PlayerResources(),
				Buildings = DeployedBuildings.None()
			};
		}

		private static PlayerResources InitialResources(Race race)
		{
			var initialSteps = RaceUtils.GetInitialResearchSteps(race);
			var isGleen = race == Race.Gleens;
			// Gleens don't get the Qic from navigation at start, they get an ore instead
			var bonusInitialOres = (initialSteps.Contains(ResearchTrackType.Terraformation) ? 2 : 0) + (isGleen ? 1 : 0);
			var bonusInitialQic = (initialSteps.Contains(ResearchTrackType.ArtificialIntelligence) ? 1 : 0)
				+ (initialSteps.Contains(ResearchTrackType.Navigation) && !isGleen ? 1 : 0);
			return new PlayerResources
			{
				Credits = RaceUtils.GetRaceInitialLevel(race, RaceUtils.Feature.InitialCredits),
				Ores = RaceUtils.GetRaceInitialLevel(race, RaceUtils.Feature.InitialOres) + bonusInitialOres,
				Knowledge = RaceUtils.GetRaceInitialLevel(race, RaceUtils.Feature.InitialKnowledge),
				Qic = RaceUtils.GetRaceInitialLevel(race, RaceUtils.Feature.InitialQic) + bonusInitialQic,
				Power = new PowerPools
				{
					Bowl1 = RaceUtils.GetRaceInitialLevel(race, RaceUtils.Feature.InitialPowerBowl1),
					Bowl2 = RaceUtils.GetRaceInitialLevel(race, RaceUtils.Feature.InitialPowerBowl2),
					Bowl3 = RaceUtils.GetRaceInitialLevel(race, RaceUtils.Feature.InitialPowerBowl3),
					GaiaArea = 0,
					Brainstone = race == Race.Taklons ? PowerPools.BrainstoneLocation.Bowl1 : (PowerPools.BrainstoneLocation?)null
				}
			};
		}

		private static List<ResearchAdvancement> GetInitialResearchAdvancements(Race race)
		{
			var initialSteps = RaceUtils.GetInitialResearchSteps(race);
			var enumValues = typeof(ResearchTrackType)
				.GetEnumValues()
				.Cast<ResearchTrackType>()
				.ToArray();
			var ret = new List<ResearchAdvancement>(enumValues.Length);
			foreach (var val in enumValues)
			{
				var steps = initialSteps.Contains(val) ? 1 : 0;
				ret.Add(new ResearchAdvancement { Track = val, Steps = steps });
			}
			return ret;
		}

		private static Gaiaformer InitialGaiaformerState(int index, Race race)
		{
			var initialSteps = RaceUtils.GetInitialResearchSteps(race);
			return initialSteps.Contains(ResearchTrackType.Gaiaformation) && index == 0
				? new Gaiaformer
				{
					Id = index,
					Unlocked = true,
					Available = true,
					OnHexId = null,
					SpentInGaiaArea = false
				}
				: new Gaiaformer
				{
					Id = index,
					Unlocked = false,
					Available = false,
					OnHexId = null,
					SpentInGaiaArea = false
				};
		}
	}
}