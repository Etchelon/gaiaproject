using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Common;
using GaiaProject.Common.Extensions;
using GaiaProject.Common.Utils;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Catalog;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.Logic.Utils
{
	public static class RaceUtils
	{
		public class ActionInfo
		{
			public ActionType Id { get; set; }
			public string Name { get; set; }
		}

		public static List<Race> RandomizeRaces(int nPlayers, Expansion expansion)
		{
			// The factions of a colour share a board: shuffle the colours, take one per player, then one faction of each colour
			return GameCatalog.Factions(expansion)
				.GroupBy(GetColor)
				.Select(colour => colour.ToList())
				.ToList()
				.Shuffle()
				.Take(nPlayers)
				.Select(factions => factions[ThreadSafeRandom.ThisThreadsRandom.Next(factions.Count)])
				.ToList();
		}

		public static string GetName(Race? race)
		{
			if (!race.HasValue)
			{
				return "";
			}
			return Enum.GetName(typeof(Race), race.Value);
		}

		public static string GetColor(Race race)
		{
			return race switch
			{
				Race.None => "transparent",
				Race.Terrans => "blue",
				Race.Lantids => "blue",
				Race.Ambas => "brown",
				Race.Taklons => "brown",
				Race.Geodens => "orange",
				Race.BalTaks => "orange",
				Race.Ivits => "red",
				Race.HadschHallas => "red",
				Race.Xenos => "yellow",
				Race.Gleens => "yellow",
				Race.Nevlas => "white",
				Race.Itars => "white",
				Race.Bescods => "gray",
				Race.Firaks => "gray",
				Race.Darkanians => "pink",
				Race.Tinkeroids => "pink",
				Race.Moweyds => "turquoise",
				Race.SpaceGiants => "turquoise",
				_ => "transparent"
			};
		}

		public static int GetRaceInitialLevel(Race race, Feature feature)
		{
			return HardcodedValuesForRaces[race][feature];
		}

		/// <summary>
		/// The research areas the faction board shows at level 1, in the order of the board: none, one, or for the Darkanians
		/// two, Navigation and Economy (LF art Races/Boards_original/Darkanians.webp).
		/// </summary>
		public static IReadOnlyList<ResearchTrackType> GetInitialResearchSteps(Race race)
		{
			var raceValues = HardcodedValuesForRaces[race];
			return StartingLevelFeatures.Where(f => raceValues[f.Feature] == 1).Select(f => f.Track).ToList();
		}

		private static readonly (Feature Feature, ResearchTrackType Track)[] StartingLevelFeatures =
		{
			(Feature.InitialTerraformationSteps, ResearchTrackType.Terraformation),
			(Feature.InitialNavigationSteps, ResearchTrackType.Navigation),
			(Feature.InitialArtificialIntelligenceSteps, ResearchTrackType.ArtificialIntelligence),
			(Feature.InitialGaiaformationSteps, ResearchTrackType.Gaiaformation),
			(Feature.InitialEconomySteps, ResearchTrackType.Economy),
			(Feature.InitialScienceSteps, ResearchTrackType.Science),
		};

		public static ActionInfo GetPlanetaryInstituteActionInfo(PlayerInGame player)
		{
			return player.RaceId switch
			{
				Race.Ambas => new ActionInfo { Id = ActionType.AmbasSwapPlanetaryInstituteAndMine, Name = "Swap" },
				Race.Firaks => new ActionInfo { Id = ActionType.FiraksDowngradeResearchLab, Name = "Downgrade" },
				Race.Ivits => new ActionInfo { Id = ActionType.IvitsPlaceSpaceStation, Name = "Space Station" },
				Race.Moweyds => new ActionInfo { Id = ActionType.MoweydsPlacePowerRing, Name = "Power Ring" },
				Race.Tinkeroids when player.State.CurrentTinkeringTile is { } tile
					=> new ActionInfo { Id = ActionType.TinkeroidsUseTinkeringTile, Name = $"Tinkering: {TinkeringTiles.Name(tile)}" },
				_ => null
			};
		}

		public static ActionInfo GetRightAcademyActionInfo(PlayerInGame player)
		{
			var isBaltak = player.RaceId == Race.BalTaks;
			return new ActionInfo
			{
				Id = ActionType.UseRightAcademy,
				Name = isBaltak ? "+4 Credits" : "+1 Qic"
			};
		}

		/// <summary>
		/// The faction's special action: the Bescods' of their faction board; the Gleens' of their Exploration board, which only
		/// a game with The Lost Fleet has (LF p.11); the Space Giants' of theirs, a mine with 2 free terraforming steps (LF p.11).
		/// Null for every other faction.
		/// </summary>
		public static ActionInfo GetRaceActionInfo(PlayerInGame player, GaiaProjectGame game)
		{
			return player.RaceId switch
			{
				Race.Bescods => new ActionInfo
				{
					Id = ActionType.BescodsResearchProgress,
					Name = "Research"
				},
				Race.Gleens when BaseFactionChanges.HoldIn(game) => new ActionInfo
				{
					Id = ActionType.GleensBoostRange,
					Name = "+2 Range"
				},
				Race.SpaceGiants => new ActionInfo
				{
					Id = ActionType.SpaceGiantsBuildMine,
					Name = "Mine with 2 free steps"
				},
				_ => null
			};
		}

		public enum Feature
		{
			InitialTerraformingCost,
			InitialNavigationRange,
			InitialTerraformationSteps,
			InitialNavigationSteps,
			InitialArtificialIntelligenceSteps,
			InitialGaiaformationSteps,
			InitialEconomySteps,
			InitialScienceSteps,
			InitialCredits,
			InitialOres,
			InitialKnowledge,
			InitialQic,
			InitialPowerBowl1,
			InitialPowerBowl2,
			InitialPowerBowl3,
			BaseCreditsIncome,
			BaseOresIncome,
			BaseKnowledgeIncome,
			BaseQicIncome,
			BasePowerIncome,
			BasePowerTokensIncome,
		}

		#region Race Data

		// TODO: get from file
		private static readonly Dictionary<Race, Dictionary<Feature, byte>> HardcodedValuesForRaces = new Dictionary<Race, Dictionary<Feature, byte>>
		{
			{
				Race.Terrans,
				new Dictionary<Feature, byte>
				{
					{ Feature.InitialTerraformingCost, 3 },
					{ Feature.InitialNavigationRange, 1 },
					{ Feature.InitialTerraformationSteps, 0 },
					{ Feature.InitialNavigationSteps, 0 },
					{ Feature.InitialArtificialIntelligenceSteps, 0 },
					{ Feature.InitialGaiaformationSteps, 1 },
					{ Feature.InitialEconomySteps, 0 },
					{ Feature.InitialScienceSteps, 0 },
					{ Feature.InitialCredits, 15 },
					{ Feature.InitialOres, 4 },
					{ Feature.InitialKnowledge, 3 },
					{ Feature.InitialQic, 1 },
					{ Feature.InitialPowerBowl1, 4 },
					{ Feature.InitialPowerBowl2, 4 },
					{ Feature.InitialPowerBowl3, 0 },
					{ Feature.BaseCreditsIncome, 0 },
					{ Feature.BaseOresIncome, 1 },
					{ Feature.BaseKnowledgeIncome, 1 },
					{ Feature.BaseQicIncome, 0 },
					{ Feature.BasePowerIncome, 0 },
					{ Feature.BasePowerTokensIncome, 0 },
				}
			},
			{
				Race.Lantids,
				new Dictionary<Feature, byte>
				{
					{ Feature.InitialTerraformingCost, 3 },
					{ Feature.InitialNavigationRange, 1 },
					{ Feature.InitialTerraformationSteps, 0 },
					{ Feature.InitialNavigationSteps, 0 },
					{ Feature.InitialArtificialIntelligenceSteps, 0 },
					{ Feature.InitialGaiaformationSteps, 0 },
					{ Feature.InitialEconomySteps, 0 },
					{ Feature.InitialScienceSteps, 0 },
					{ Feature.InitialCredits, 13 },
					{ Feature.InitialOres, 4 },
					{ Feature.InitialKnowledge, 3 },
					{ Feature.InitialQic, 1 },
					{ Feature.InitialPowerBowl1, 4 },
					{ Feature.InitialPowerBowl2, 0 },
					{ Feature.InitialPowerBowl3, 0 },
					{ Feature.BaseCreditsIncome, 0 },
					{ Feature.BaseOresIncome, 1 },
					{ Feature.BaseKnowledgeIncome, 1 },
					{ Feature.BaseQicIncome, 0 },
					{ Feature.BasePowerIncome, 0 },
					{ Feature.BasePowerTokensIncome, 0 },
				}
			},
			{
				Race.Taklons,
				new Dictionary<Feature, byte>
				{
					{ Feature.InitialTerraformingCost, 3 },
					{ Feature.InitialNavigationRange, 1 },
					{ Feature.InitialTerraformationSteps, 0 },
					{ Feature.InitialNavigationSteps, 0 },
					{ Feature.InitialArtificialIntelligenceSteps, 0 },
					{ Feature.InitialGaiaformationSteps, 0 },
					{ Feature.InitialEconomySteps, 0 },
					{ Feature.InitialScienceSteps, 0 },
					{ Feature.InitialCredits, 15 },
					{ Feature.InitialOres, 4 },
					{ Feature.InitialKnowledge, 3 },
					{ Feature.InitialQic, 1 },
					{ Feature.InitialPowerBowl1, 2 },
					{ Feature.InitialPowerBowl2, 4 },
					{ Feature.InitialPowerBowl3, 0 },
					{ Feature.BaseCreditsIncome, 0 },
					{ Feature.BaseOresIncome, 1 },
					{ Feature.BaseKnowledgeIncome, 1 },
					{ Feature.BaseQicIncome, 0 },
					{ Feature.BasePowerIncome, 0 },
					{ Feature.BasePowerTokensIncome, 0 },
				}
			},
			{
				Race.Ambas,
				new Dictionary<Feature, byte>
				{
					{ Feature.InitialTerraformingCost, 3 },
					{ Feature.InitialNavigationRange, 1 },
					{ Feature.InitialTerraformationSteps, 0 },
					{ Feature.InitialNavigationSteps, 1 },
					{ Feature.InitialArtificialIntelligenceSteps, 0 },
					{ Feature.InitialGaiaformationSteps, 0 },
					{ Feature.InitialEconomySteps, 0 },
					{ Feature.InitialScienceSteps, 0 },
					{ Feature.InitialCredits, 15 },
					{ Feature.InitialOres, 4 },
					{ Feature.InitialKnowledge, 3 },
					{ Feature.InitialQic, 1 },
					{ Feature.InitialPowerBowl1, 2 },
					{ Feature.InitialPowerBowl2, 4 },
					{ Feature.InitialPowerBowl3, 0 },
					{ Feature.BaseCreditsIncome, 0 },
					{ Feature.BaseOresIncome, 2 },
					{ Feature.BaseKnowledgeIncome, 1 },
					{ Feature.BaseQicIncome, 0 },
					{ Feature.BasePowerIncome, 0 },
					{ Feature.BasePowerTokensIncome, 0 },
				}
			},
			{
				Race.Gleens,
				new Dictionary<Feature, byte>
				{
					{ Feature.InitialTerraformingCost, 3 },
					{ Feature.InitialNavigationRange, 1 },
					{ Feature.InitialTerraformationSteps, 0 },
					{ Feature.InitialNavigationSteps, 1 },
					{ Feature.InitialArtificialIntelligenceSteps, 0 },
					{ Feature.InitialGaiaformationSteps, 0 },
					{ Feature.InitialEconomySteps, 0 },
					{ Feature.InitialScienceSteps, 0 },
					{ Feature.InitialCredits, 15 },
					{ Feature.InitialOres, 4 },
					{ Feature.InitialKnowledge, 3 },
					{ Feature.InitialQic, 0 },
					{ Feature.InitialPowerBowl1, 2 },
					{ Feature.InitialPowerBowl2, 4 },
					{ Feature.InitialPowerBowl3, 0 },
					{ Feature.BaseCreditsIncome, 0 },
					{ Feature.BaseOresIncome, 1 },
					{ Feature.BaseKnowledgeIncome, 1 },
					{ Feature.BaseQicIncome, 0 },
					{ Feature.BasePowerIncome, 0 },
					{ Feature.BasePowerTokensIncome, 0 },
				}
			},
			{
				Race.Xenos,
				new Dictionary<Feature, byte>
				{
					{ Feature.InitialTerraformingCost, 3 },
					{ Feature.InitialNavigationRange, 1 },
					{ Feature.InitialTerraformationSteps, 0 },
					{ Feature.InitialNavigationSteps, 0 },
					{ Feature.InitialArtificialIntelligenceSteps, 1 },
					{ Feature.InitialGaiaformationSteps, 0 },
					{ Feature.InitialEconomySteps, 0 },
					{ Feature.InitialScienceSteps, 0 },
					{ Feature.InitialCredits, 15 },
					{ Feature.InitialOres, 4 },
					{ Feature.InitialKnowledge, 3 },
					{ Feature.InitialQic, 1 },
					{ Feature.InitialPowerBowl1, 2 },
					{ Feature.InitialPowerBowl2, 4 },
					{ Feature.InitialPowerBowl3, 0 },
					{ Feature.BaseCreditsIncome, 0 },
					{ Feature.BaseOresIncome, 1 },
					{ Feature.BaseKnowledgeIncome, 1 },
					{ Feature.BaseQicIncome, 0 },
					{ Feature.BasePowerIncome, 0 },
					{ Feature.BasePowerTokensIncome, 0 },
				}
			},
			{
				Race.Ivits,
				new Dictionary<Feature, byte>
				{
					{ Feature.InitialTerraformingCost, 3 },
					{ Feature.InitialNavigationRange, 1 },
					{ Feature.InitialTerraformationSteps, 0 },
					{ Feature.InitialNavigationSteps, 0 },
					{ Feature.InitialArtificialIntelligenceSteps, 0 },
					{ Feature.InitialGaiaformationSteps, 0 },
					{ Feature.InitialEconomySteps, 0 },
					{ Feature.InitialScienceSteps, 0 },
					{ Feature.InitialCredits, 15 },
					{ Feature.InitialOres, 4 },
					{ Feature.InitialKnowledge, 3 },
					{ Feature.InitialQic, 1 },
					{ Feature.InitialPowerBowl1, 2 },
					{ Feature.InitialPowerBowl2, 4 },
					{ Feature.InitialPowerBowl3, 0 },
					{ Feature.BaseCreditsIncome, 0 },
					{ Feature.BaseOresIncome, 1 },
					{ Feature.BaseKnowledgeIncome, 1 },
					{ Feature.BaseQicIncome, 1 },
					{ Feature.BasePowerIncome, 0 },
					{ Feature.BasePowerTokensIncome, 0 },
				}
			},
			{
				Race.HadschHallas,
				new Dictionary<Feature, byte>
				{
					{ Feature.InitialTerraformingCost, 3 },
					{ Feature.InitialNavigationRange, 1 },
					{ Feature.InitialTerraformationSteps, 0 },
					{ Feature.InitialNavigationSteps, 0 },
					{ Feature.InitialArtificialIntelligenceSteps, 0 },
					{ Feature.InitialGaiaformationSteps, 0 },
					{ Feature.InitialEconomySteps, 1 },
					{ Feature.InitialScienceSteps, 0 },
					{ Feature.InitialCredits, 15 },
					{ Feature.InitialOres, 4 },
					{ Feature.InitialKnowledge, 3 },
					{ Feature.InitialQic, 1 },
					{ Feature.InitialPowerBowl1, 2 },
					{ Feature.InitialPowerBowl2, 4 },
					{ Feature.InitialPowerBowl3, 0 },
					{ Feature.BaseCreditsIncome, 3 },
					{ Feature.BaseOresIncome, 1 },
					{ Feature.BaseKnowledgeIncome, 1 },
					{ Feature.BaseQicIncome, 0 },
					{ Feature.BasePowerIncome, 0 },
					{ Feature.BasePowerTokensIncome, 0 },
				}
			},
			{
				Race.Bescods,
				new Dictionary<Feature, byte>
				{
					{ Feature.InitialTerraformingCost, 3 },
					{ Feature.InitialNavigationRange, 1 },
					{ Feature.InitialTerraformationSteps, 0 },
					{ Feature.InitialNavigationSteps, 0 },
					{ Feature.InitialArtificialIntelligenceSteps, 0 },
					{ Feature.InitialGaiaformationSteps, 0 },
					{ Feature.InitialEconomySteps, 0 },
					{ Feature.InitialScienceSteps, 0 },
					{ Feature.InitialCredits, 15 },
					{ Feature.InitialOres, 4 },
					{ Feature.InitialKnowledge, 1 },
					{ Feature.InitialQic, 1 },
					{ Feature.InitialPowerBowl1, 2 },
					{ Feature.InitialPowerBowl2, 4 },
					{ Feature.InitialPowerBowl3, 0 },
					{ Feature.BaseCreditsIncome, 0 },
					{ Feature.BaseOresIncome, 1 },
					{ Feature.BaseKnowledgeIncome, 0 },
					{ Feature.BaseQicIncome, 0 },
					{ Feature.BasePowerIncome, 0 },
					{ Feature.BasePowerTokensIncome, 0 },
				}
			},
			{
				Race.Firaks,
				new Dictionary<Feature, byte>
				{
					{ Feature.InitialTerraformingCost, 3 },
					{ Feature.InitialNavigationRange, 1 },
					{ Feature.InitialTerraformationSteps, 0 },
					{ Feature.InitialNavigationSteps, 0 },
					{ Feature.InitialArtificialIntelligenceSteps, 0 },
					{ Feature.InitialGaiaformationSteps, 0 },
					{ Feature.InitialEconomySteps, 0 },
					{ Feature.InitialScienceSteps, 0 },
					{ Feature.InitialCredits, 15 },
					{ Feature.InitialOres, 3 },
					{ Feature.InitialKnowledge, 2 },
					{ Feature.InitialQic, 1 },
					{ Feature.InitialPowerBowl1, 2 },
					{ Feature.InitialPowerBowl2, 4 },
					{ Feature.InitialPowerBowl3, 0 },
					{ Feature.BaseCreditsIncome, 0 },
					{ Feature.BaseOresIncome, 1 },
					{ Feature.BaseKnowledgeIncome, 2 },
					{ Feature.BaseQicIncome, 0 },
					{ Feature.BasePowerIncome, 0 },
					{ Feature.BasePowerTokensIncome, 0 },
				}
			},
			{
				Race.Geodens,
				new Dictionary<Feature, byte>
				{
					{ Feature.InitialTerraformingCost, 3 },
					{ Feature.InitialNavigationRange, 1 },
					{ Feature.InitialTerraformationSteps, 1 },
					{ Feature.InitialNavigationSteps, 0 },
					{ Feature.InitialArtificialIntelligenceSteps, 0 },
					{ Feature.InitialGaiaformationSteps, 0 },
					{ Feature.InitialEconomySteps, 0 },
					{ Feature.InitialScienceSteps, 0 },
					{ Feature.InitialCredits, 15 },
					{ Feature.InitialOres, 4 },
					{ Feature.InitialKnowledge, 3 },
					{ Feature.InitialQic, 1 },
					{ Feature.InitialPowerBowl1, 2 },
					{ Feature.InitialPowerBowl2, 4 },
					{ Feature.InitialPowerBowl3, 0 },
					{ Feature.BaseCreditsIncome, 0 },
					{ Feature.BaseOresIncome, 1 },
					{ Feature.BaseKnowledgeIncome, 1 },
					{ Feature.BaseQicIncome, 0 },
					{ Feature.BasePowerIncome, 0 },
					{ Feature.BasePowerTokensIncome, 0 },
				}
			},
			{
				Race.BalTaks,
				new Dictionary<Feature, byte>
				{
					{ Feature.InitialTerraformingCost, 3 },
					{ Feature.InitialNavigationRange, 1 },
					{ Feature.InitialTerraformationSteps, 0 },
					{ Feature.InitialNavigationSteps, 0 },
					{ Feature.InitialArtificialIntelligenceSteps, 0 },
					{ Feature.InitialGaiaformationSteps, 1 },
					{ Feature.InitialEconomySteps, 0 },
					{ Feature.InitialScienceSteps, 0 },
					{ Feature.InitialCredits, 15 },
					{ Feature.InitialOres, 4 },
					{ Feature.InitialKnowledge, 3 },
					{ Feature.InitialQic, 0 },
					{ Feature.InitialPowerBowl1, 2 },
					{ Feature.InitialPowerBowl2, 2 },
					{ Feature.InitialPowerBowl3, 0 },
					{ Feature.BaseCreditsIncome, 0 },
					{ Feature.BaseOresIncome, 1 },
					{ Feature.BaseKnowledgeIncome, 1 },
					{ Feature.BaseQicIncome, 0 },
					{ Feature.BasePowerIncome, 0 },
					{ Feature.BasePowerTokensIncome, 0 },
				}
			},
			{
				Race.Nevlas,
				new Dictionary<Feature, byte>
				{
					{ Feature.InitialTerraformingCost, 3 },
					{ Feature.InitialNavigationRange, 1 },
					{ Feature.InitialTerraformationSteps, 0 },
					{ Feature.InitialNavigationSteps, 0 },
					{ Feature.InitialArtificialIntelligenceSteps, 0 },
					{ Feature.InitialGaiaformationSteps, 0 },
					{ Feature.InitialEconomySteps, 0 },
					{ Feature.InitialScienceSteps, 1 },
					{ Feature.InitialCredits, 15 },
					{ Feature.InitialOres, 4 },
					{ Feature.InitialKnowledge, 2 },
					{ Feature.InitialQic, 1 },
					{ Feature.InitialPowerBowl1, 2 },
					{ Feature.InitialPowerBowl2, 4 },
					{ Feature.InitialPowerBowl3, 0 },
					{ Feature.BaseCreditsIncome, 0 },
					{ Feature.BaseOresIncome, 1 },
					{ Feature.BaseKnowledgeIncome, 1 },
					{ Feature.BaseQicIncome, 0 },
					{ Feature.BasePowerIncome, 0 },
					{ Feature.BasePowerTokensIncome, 0 },
				}
			},
			{
				Race.Itars,
				new Dictionary<Feature, byte>
				{
					{ Feature.InitialTerraformingCost, 3 },
					{ Feature.InitialNavigationRange, 1 },
					{ Feature.InitialTerraformationSteps, 0 },
					{ Feature.InitialNavigationSteps, 0 },
					{ Feature.InitialArtificialIntelligenceSteps, 0 },
					{ Feature.InitialGaiaformationSteps, 0 },
					{ Feature.InitialEconomySteps, 0 },
					{ Feature.InitialScienceSteps, 0 },
					{ Feature.InitialCredits, 15 },
					{ Feature.InitialOres, 5 },
					{ Feature.InitialKnowledge, 3 },
					{ Feature.InitialQic, 1 },
					{ Feature.InitialPowerBowl1, 4 },
					{ Feature.InitialPowerBowl2, 4 },
					{ Feature.InitialPowerBowl3, 0 },
					{ Feature.BaseCreditsIncome, 0 },
					{ Feature.BaseOresIncome, 1 },
					{ Feature.BaseKnowledgeIncome, 1 },
					{ Feature.BaseQicIncome, 0 },
					{ Feature.BasePowerIncome, 0 },
					{ Feature.BasePowerTokensIncome, 1 },
				}
			},
			// LF art Races/Boards_original/Darkanians.webp: BGA's picture of the board is cut above the resource track (the track
			// drawn above it carries no marks), so the credits, ore and knowledge are the other implementation's, for the
			// owner to confirm
			{
				Race.Darkanians,
				new Dictionary<Feature, byte>
				{
					{ Feature.InitialTerraformingCost, 3 },
					{ Feature.InitialNavigationRange, 1 },
					{ Feature.InitialTerraformationSteps, 0 },
					{ Feature.InitialNavigationSteps, 1 },
					{ Feature.InitialArtificialIntelligenceSteps, 0 },
					{ Feature.InitialGaiaformationSteps, 0 },
					{ Feature.InitialEconomySteps, 1 },
					{ Feature.InitialScienceSteps, 0 },
					{ Feature.InitialCredits, 15 },
					{ Feature.InitialOres, 7 },
					{ Feature.InitialKnowledge, 3 },
					{ Feature.InitialQic, 1 },
					{ Feature.InitialPowerBowl1, 4 },
					{ Feature.InitialPowerBowl2, 2 },
					{ Feature.InitialPowerBowl3, 0 },
					{ Feature.BaseCreditsIncome, 0 },
					{ Feature.BaseOresIncome, 1 },
					{ Feature.BaseKnowledgeIncome, 1 },
					{ Feature.BaseQicIncome, 0 },
					{ Feature.BasePowerIncome, 0 },
					{ Feature.BasePowerTokensIncome, 0 },
				}
			},
			// LF art Races/Boards_original/Tinkeroids.webp
			{
				Race.Tinkeroids,
				new Dictionary<Feature, byte>
				{
					{ Feature.InitialTerraformingCost, 3 },
					{ Feature.InitialNavigationRange, 1 },
					{ Feature.InitialTerraformationSteps, 0 },
					{ Feature.InitialNavigationSteps, 0 },
					{ Feature.InitialArtificialIntelligenceSteps, 0 },
					{ Feature.InitialGaiaformationSteps, 0 },
					{ Feature.InitialEconomySteps, 0 },
					{ Feature.InitialScienceSteps, 1 },
					{ Feature.InitialCredits, 15 },
					{ Feature.InitialOres, 4 },
					{ Feature.InitialKnowledge, 2 },
					{ Feature.InitialQic, 1 },
					{ Feature.InitialPowerBowl1, 4 },
					{ Feature.InitialPowerBowl2, 2 },
					{ Feature.InitialPowerBowl3, 0 },
					{ Feature.BaseCreditsIncome, 0 },
					{ Feature.BaseOresIncome, 1 },
					{ Feature.BaseKnowledgeIncome, 1 },
					{ Feature.BaseQicIncome, 0 },
					{ Feature.BasePowerIncome, 0 },
					{ Feature.BasePowerTokensIncome, 0 },
				}
			},
			// LF art Races/Boards_original/Moweyds.webp: BGA's picture of the board is cut above the resource track (the track
			// drawn above it carries no marks), so the credits, ore and knowledge are the other implementation's, for the
			// owner to confirm
			{
				Race.Moweyds,
				new Dictionary<Feature, byte>
				{
					{ Feature.InitialTerraformingCost, 3 },
					{ Feature.InitialNavigationRange, 1 },
					{ Feature.InitialTerraformationSteps, 0 },
					{ Feature.InitialNavigationSteps, 0 },
					{ Feature.InitialArtificialIntelligenceSteps, 0 },
					{ Feature.InitialGaiaformationSteps, 1 },
					{ Feature.InitialEconomySteps, 0 },
					{ Feature.InitialScienceSteps, 0 },
					{ Feature.InitialCredits, 15 },
					{ Feature.InitialOres, 6 },
					{ Feature.InitialKnowledge, 5 },
					{ Feature.InitialQic, 2 },
					{ Feature.InitialPowerBowl1, 4 },
					{ Feature.InitialPowerBowl2, 4 },
					{ Feature.InitialPowerBowl3, 0 },
					{ Feature.BaseCreditsIncome, 0 },
					{ Feature.BaseOresIncome, 1 },
					{ Feature.BaseKnowledgeIncome, 1 },
					{ Feature.BaseQicIncome, 0 },
					{ Feature.BasePowerIncome, 0 },
					{ Feature.BasePowerTokensIncome, 0 },
				}
			},
			// LF art Races/Boards_original/SpaceGiants.webp
			{
				Race.SpaceGiants,
				new Dictionary<Feature, byte>
				{
					{ Feature.InitialTerraformingCost, 3 },
					{ Feature.InitialNavigationRange, 1 },
					{ Feature.InitialTerraformationSteps, 0 },
					{ Feature.InitialNavigationSteps, 1 },
					{ Feature.InitialArtificialIntelligenceSteps, 0 },
					{ Feature.InitialGaiaformationSteps, 0 },
					{ Feature.InitialEconomySteps, 0 },
					{ Feature.InitialScienceSteps, 0 },
					{ Feature.InitialCredits, 15 },
					{ Feature.InitialOres, 6 },
					{ Feature.InitialKnowledge, 3 },
					{ Feature.InitialQic, 1 },
					{ Feature.InitialPowerBowl1, 4 },
					{ Feature.InitialPowerBowl2, 4 },
					{ Feature.InitialPowerBowl3, 0 },
					{ Feature.BaseCreditsIncome, 0 },
					{ Feature.BaseOresIncome, 1 },
					{ Feature.BaseKnowledgeIncome, 1 },
					{ Feature.BaseQicIncome, 0 },
					{ Feature.BasePowerIncome, 0 },
					{ Feature.BasePowerTokensIncome, 0 },
				}
			},
		};

		#endregion
	}
}