using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Players;
using GaiaProject.ViewModels.Players;

namespace GaiaProject.Server.Games.Views;

public static partial class GameViews
{
	private static PlayerInGameViewModel PlayerInGame(PlayerInGame player, GaiaProjectGame game)
	{
		return new PlayerInGameViewModel
		{
			Id = player.Id,
			Username = player.Username,
			RaceId = player.RaceId,
			IsActive = game.ActivePlayerId == player.Id,
			Placement = player.Placement,
			// A player who has not picked a faction yet has no state
			State = player.State != null ? PlayerState(player, game) : null,
			Automa = player.IsAutoma ? Automa(player, game) : null,
		};
	}

	/// <summary>
	/// The Automa's panel. After its pass it shows the next round's deck (from round 6 there is none, so round 6's).
	/// </summary>
	private static AutomaViewModel Automa(PlayerInGame automa, GaiaProjectGame game)
	{
		var round = game.Rounds?.CurrentRound ?? 1;
		if (automa.HasPassed && round < GaiaProjectGame.LastRound)
		{
			round++;
		}
		var (action, support, discard, cardsLeft) = AutomaDeck.Shown(automa.Automa, round);
		return new AutomaViewModel
		{
			Difficulty = game.Options.Automa.Difficulty,
			CardsLeft = cardsLeft,
			Discard = discard.ToList(),
			ActionCard = action is { } actionCard ? new AutomaCardViewModel { Number = actionCard, Text = ActionCardText(actionCard, automa) } : null,
			SupportCard = support is { } supportCard ? new AutomaCardViewModel { Number = supportCard, Text = SupportCardText(supportCard) } : null,
		};
	}

	/// <summary>"Build a mine · 3 VP"; a faction-action card names the VP of the Automa's faction.</summary>
	private static string ActionCardText(int number, PlayerInGame automa)
	{
		var card = AutomaCards.Get(number);
		var words = card.Action switch
		{
			AutomaAction.Upgrade => "Upgrade",
			AutomaAction.BuildMine => "Build a mine",
			AutomaAction.PowerQic => "Power/Q.I.C.",
			AutomaAction.ResearchHighest => "Research highest",
			AutomaAction.ResearchRandom => "Research random",
			AutomaAction.FactionAction => "Faction action",
			_ => throw new ArgumentOutOfRangeException(nameof(number), card.Action, "Unknown Automa action"),
		};
		var vp = card.Action == AutomaAction.FactionAction ? AutomaFactions.Get(automa.RaceId!.Value).Vp : card.Vp;
		return $"{words} · {vp} VP";
	}

	/// <summary>"range 2 · dir left · 4 left".</summary>
	private static string SupportCardText(int number)
	{
		var card = AutomaCards.Get(number);
		return $"range {card.Range} · dir {Side(card.Direction)} · {card.Count} {Side(card.CountDirection)}";
	}

	private static string Side(AutomaDirection direction) => direction == AutomaDirection.Left ? "left" : "right";

	private static PlayerStateViewModel PlayerState(PlayerInGame player, GaiaProjectGame game)
	{
		var state = player.State;
		return new PlayerStateViewModel
		{
			CurrentRoundTurnOrder = state.CurrentRoundTurnOrder,
			NextRoundTurnOrder = state.NextRoundTurnOrder,
			HasPassed = player.HasPassed,
			Points = state.Points,
			AuctionPoints = state.AuctionPoints,
			TerraformingCost = state.TerraformingCost,
			TempTerraformingSteps = state.TempTerraformationSteps,
			// The basic range (the range tile of a spaceship included), not the source's NavigationRange (which adds the
			// range boost)
			NavigationRange = state.BasicRange,
			RangeBoost = state.RangeBoost,
			ResearchAdvancements = ResearchAdvancements(state),
			AvailableGaiaformers = Caught(() => state.Gaiaformers.Where(g => g.Unlocked))?.Select(Gaiaformer).ToList() ?? [],
			Resources = state.Resources is { } resources ? Resources(resources) : null,
			Income = Income(player),
			Buildings = state.Buildings is { } buildings ? DeployedBuildings(buildings) : null,
			TechnologyTiles = Caught(() => TechnologyTiles(state)) ?? [],
			RoundBooster = state.RoundBooster is { } booster ? new RoundBoosterViewModel { Id = booster.Id, Used = booster.Used } : null,
			PlanetaryInstituteActionSpace = PlanetaryInstituteActionSpace(player, game),
			RightAcademyActionSpace = RightAcademyActionSpace(player),
			RaceActionSpace = RaceActionSpace(player, game),
			FederationTokens = (state.FederationTokens ?? [])
				.Select(t => new FederationTokenViewModel { Id = t.Type, UsedForTechOrAdvancedTile = t.UsedForTechOrAdvancedTile })
				.ToList(),
			KnownPlanetTypes = state.KnownPlanetTypes?.Count ?? 0,
			ColonizedSectors = state.ColonizedSectors?.Count ?? 0,
			GaiaPlanets = state.GaiaPlanets,
			AdditionalInfo = AdditionalInfo(player, game),
			ShuttlesLeft = game.BoardState?.LostFleet == null ? null : LostFleetRules.ShuttlesLeft(game, player),
			Artifacts = state.Artifacts is { Count: > 0 } artifacts ? artifacts.ToList() : null,
			LantidsInstituteTile = player.RaceId == Race.Lantids ? BaseFactionChanges.LantidsInstituteTile(game) : null,
			ThreeStepPlanetTypes = state.ThreeStepPlanetTypes?.ToList(),
			TinkeringTiles = state.TinkeringTiles?.ToList(),
			CurrentTinkeringTile = state.CurrentTinkeringTile,
		};
	}

	private static ResearchAdvancementsViewModel ResearchAdvancements(PlayerState state)
	{
		return new ResearchAdvancementsViewModel
		{
			Terraformation = state.ResearchAdvancements.First(rad => rad.Track == ResearchTrackType.Terraformation).Steps,
			Navigation = state.ResearchAdvancements.First(rad => rad.Track == ResearchTrackType.Navigation).Steps,
			ArtificialIntelligence = state.ResearchAdvancements.First(rad => rad.Track == ResearchTrackType.ArtificialIntelligence).Steps,
			Gaiaformation = state.ResearchAdvancements.First(rad => rad.Track == ResearchTrackType.Gaiaformation).Steps,
			Economy = state.ResearchAdvancements.First(rad => rad.Track == ResearchTrackType.Economy).Steps,
			Science = state.ResearchAdvancements.First(rad => rad.Track == ResearchTrackType.Science).Steps,
		};
	}

	private static GaiaformerViewModel Gaiaformer(Gaiaformer gaiaformer)
	{
		return new GaiaformerViewModel
		{
			Id = gaiaformer.Id,
			Available = gaiaformer.Available,
			SpentInGaiaArea = gaiaformer.SpentInGaiaArea,
			OnHexId = gaiaformer.OnHexId,
			Retired = gaiaformer.Retired,
		};
	}

	private static ResourcesViewModel Resources(PlayerResources resources)
	{
		return new ResourcesViewModel
		{
			Credits = resources.Credits,
			Ores = resources.Ores,
			Knowledge = resources.Knowledge,
			Qic = resources.Qic,
			Power = resources.Power is { } power
				? new PowerPoolsViewModel
				{
					Bowl1 = power.Bowl1,
					Bowl2 = power.Bowl2,
					Bowl3 = power.Bowl3,
					GaiaArea = power.GaiaArea,
					Brainstone = power.Brainstone,
				}
				: null,
		};
	}

	private static IncomeViewModel Income(PlayerInGame player)
	{
		var incomes = player.State.Incomes;
		// Only show incomes from the round booster after the player has passed
		// During the round it would trick the player to think he has income from the round booster
		// as he would return it at the end of the round
		if (!player.HasPassed)
		{
			incomes = incomes.Where(inc => inc.SourceType != IncomeSource.RoundBooster).ToList();
		}
		var resourceIncomes = incomes.OfType<ResourceIncome>().ToArray();
		return new IncomeViewModel
		{
			Credits = resourceIncomes.Sum(income => income.Credits),
			Ores = resourceIncomes.Sum(income => income.Ores),
			Knowledge = resourceIncomes.Sum(income => income.Knowledge),
			Qic = resourceIncomes.Sum(income => income.Qic),
			Power = incomes.OfType<PowerIncome>().Sum(income => income.Power),
			PowerTokens = incomes.OfType<PowerTokenIncome>().Sum(income => income.PowerTokens),
			// Only the VP side of the Economy tile gives any: every other game leaves the key out
			Points = incomes.OfType<PointsIncome>().Sum(income => income.Points) is > 0 and var points ? points : null,
			// Only an artifact gives any: every other game leaves the key out
			AreaThreePowerTokens = incomes.OfType<AreaThreePowerTokenIncome>().Sum(income => income.PowerTokens) is > 0 and var tokens ? tokens : null,
		};
	}

	private static DeployedBuildingsViewModel DeployedBuildings(DeployedBuildings buildings)
	{
		return new DeployedBuildingsViewModel
		{
			Mines = buildings.Mines,
			TradingStations = buildings.TradingStations,
			ResearchLabs = buildings.ResearchLabs,
			PlanetaryInstitute = buildings.PlanetaryInstitute,
			AcademyLeft = buildings.AcademyLeft,
			AcademyRight = buildings.AcademyRight,
		};
	}

	private static List<TechnologyTileViewModel> TechnologyTiles(PlayerState state)
	{
		return state.StandardTechnologyTiles.Select(standardTile =>
		{
			var covered = standardTile.CoveredByAdvancedTile;
			var coveringAdvancedTile = covered ? state.AdvancedTechnologyTiles.Single(advancedTile => advancedTile.CoveredTile == standardTile.Id) : null;
			return new TechnologyTileViewModel
			{
				Id = standardTile.Id,
				CoveredByAdvancedTile = coveringAdvancedTile?.Id,
				Used = coveringAdvancedTile?.Used ?? standardTile.Used,
			};
		})
		.ToList();
	}

	private static SpecialActionSpaceViewModel? PlanetaryInstituteActionSpace(PlayerInGame player, GaiaProjectGame game)
	{
		if (player.IsAutoma || !player.State.Buildings.PlanetaryInstitute)
		{
			return null;
		}
		return player.RaceId switch
		{
			var t when t == Race.Ambas || t == Race.Firaks || t == Race.Ivits => new SpecialActionSpaceViewModel
			{
				Kind = "planetary-institute",
				Type = t.Value,
				IsAvailable = !player.Actions.HasUsedPlanetaryInstitute,
			},
			// Available only when the ring is offered: the same function as the offer and the engine's check, so the space never
			// reads available once the six rings are placed or every planet of theirs has one (LF p.2, p.13)
			Race.Moweyds => new SpecialActionSpaceViewModel
			{
				Kind = "planetary-institute",
				Type = Race.Moweyds,
				IsAvailable = !player.Actions.HasUsedPlanetaryInstitute
					&& game.BoardState.Map.Hexes.Any(h => NewFactions.PowerRingRefusal(player, h) is null),
			},
			// Only a state with tiles (call 3): a Tinkeroids game stored before them shows no space, as before. Available exactly
			// when the action is offered on the player's turn, through the same function as the offer. The refusal is read first
			// so that a view of a refused state, most of them, builds no map service
			Race.Tinkeroids when player.State.TinkeringTiles != null => new SpecialActionSpaceViewModel
			{
				Kind = "planetary-institute",
				Type = Race.Tinkeroids,
				IsAvailable = TinkeringTiles.ActionRefusal(player) is null
					&& ActivePlayerResolver.TinkeringTileActionOffered(player, new MapService(game.BoardState.Map)),
			},
			_ => null,
		};
	}

	private static SpecialActionSpaceViewModel? RightAcademyActionSpace(PlayerInGame player)
	{
		if (player.IsAutoma || !player.State.Buildings.AcademyRight)
		{
			return null;
		}
		return new SpecialActionSpaceViewModel
		{
			Kind = "right-academy",
			Type = player.RaceId!.Value,
			IsAvailable = !player.Actions.HasUsedRightAcademy,
		};
	}

	/// <summary>
	/// The Bescods' action space of their faction board; the Gleens' and the Space Giants' of their Exploration boards, in a game
	/// with The Lost Fleet (LF p.11).
	/// </summary>
	private static SpecialActionSpaceViewModel? RaceActionSpace(PlayerInGame player, GaiaProjectGame game)
	{
		if (player.IsAutoma || RaceUtils.GetRaceActionInfo(player, game) == null)
		{
			return null;
		}
		return new SpecialActionSpaceViewModel
		{
			Kind = "race",
			Type = player.RaceId!.Value,
			IsAvailable = !player.Actions.HasUsedRaceAction,
		};
	}

	/// <summary>
	/// For the Ivits only: "&lt;power of the federation&gt; - &lt;power of the buildings outside it&gt;". The second is
	/// counted on the map, as the federation's total is, so what the building tallies leave out (the lost planet) is in both.
	/// </summary>
	private static string? AdditionalInfo(PlayerInGame player, GaiaProjectGame game)
	{
		if (player.RaceId != Race.Ivits)
		{
			return null;
		}

		var federation = player.State.Federations.SingleOrDefault();
		var powerOfBuildingsOutsideFederation = game.BoardState.Map.Hexes
			.Where(h => federation == null || !federation.HexIds.Contains(h.Id))
			.SelectMany(h => h.Buildings)
			.Where(b => b.PlayerId == player.Id)
			.Sum(b => b.PowerValueInFederation);
		return $"{federation?.TotalPowerValue ?? 0} - {powerOfBuildingsOutsideFederation}";
	}
}
