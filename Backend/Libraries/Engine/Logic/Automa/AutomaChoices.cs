using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;

namespace GaiaProject.Engine.Logic.Automa
{
	public enum UpgradeList { Standard, Firaks }

	/// <summary>
	/// What each Automa action picks on the current board. Every choice is a pure function: it reads the game and never
	/// changes it, and returns null when its condition fails or nothing is valid.
	/// </summary>
	public static class AutomaChoices
	{
		private static readonly BuildingType[] PersonStructures =
		{
			BuildingType.Mine,
			BuildingType.TradingStation,
			BuildingType.ResearchLab,
			BuildingType.PlanetaryInstitute,
			BuildingType.AcademyLeft,
			BuildingType.AcademyRight,
			BuildingType.LostPlanet
		};

		// The academy entry is resolved to AcademyLeft while it is free, else AcademyRight.
		private static readonly (BuildingType From, BuildingType? To)[] StandardList =
		{
			(BuildingType.TradingStation, BuildingType.PlanetaryInstitute),
			(BuildingType.Mine, BuildingType.TradingStation),
			(BuildingType.ResearchLab, null),
			(BuildingType.TradingStation, BuildingType.ResearchLab)
		};

		private static readonly (BuildingType From, BuildingType? To)[] FiraksList =
		{
			(BuildingType.TradingStation, BuildingType.PlanetaryInstitute),
			(BuildingType.ResearchLab, BuildingType.TradingStation),
			(BuildingType.Mine, BuildingType.TradingStation),
			(BuildingType.ResearchLab, null),
			(BuildingType.TradingStation, BuildingType.ResearchLab)
		};

		public static BuildMineStep ChooseMine(GaiaProjectGame game, DecisionCard support, int? range = null, MineTieBreak tieBreak = MineTieBreak.None)
		{
			var automa = Automa(game);
			if (automa.State.Buildings.Mines >= BuildingUtils.NumMines)
			{
				return null;
			}
			var automaPlanets = AutomaPlanets(game);
			var personPlanets = PersonPlanets(game);
			var reach = range ?? support.Range;
			IReadOnlyList<Hex> candidates = game.BoardState.Map.Hexes
				.Where(h => h.PlanetType.HasValue && h.Buildings.Count == 0)
				.Where(h => automaPlanets.Any(a => AutomaSelection.Distance(a, h) <= reach))
				.ToList();
			if (candidates.Count == 0)
			{
				return null;
			}

			candidates = tieBreak switch
			{
				MineTieBreak.TransdimPlanet => AutomaSelection.Prefer(candidates, h => h.PlanetType == PlanetType.Transdim),
				MineTieBreak.NearestToPerson => AutomaSelection.Fewest(candidates, h => DistanceToPerson(h, personPlanets)),
				_ => candidates
			};
			candidates = PreferForFinalTile(game, support.FinalTile, candidates, automa, automaPlanets);
			candidates = AutomaSelection.Fewest(candidates, h => TerraformingSteps(automa.RaceId!.Value, h.PlanetType!.Value));
			candidates = AutomaSelection.Fewest(candidates, h => DistanceToPerson(h, personPlanets));
			var chosen = AutomaSelection.Directional(AutomaSelection.BoardOrder(candidates), support.Direction);
			return new BuildMineStep(chosen.Id);
		}

		public static UpgradeStep ChooseUpgrade(GaiaProjectGame game, DecisionCard support, UpgradeList list = UpgradeList.Standard)
		{
			var automa = Automa(game);
			var personPlanets = PersonPlanets(game);
			foreach (var (from, listedTo) in list == UpgradeList.Firaks ? FiraksList : StandardList)
			{
				var to = listedTo ?? (automa.State.Buildings.AcademyLeft ? BuildingType.AcademyRight : BuildingType.AcademyLeft);
				if (!BuildingUtils.HasSpareBuildingsOfType(to, automa))
				{
					continue;
				}
				IReadOnlyList<Hex> candidates = game.BoardState.Map.Hexes
					.Where(h => h.Buildings.Any(b => b.PlayerId == automa.Id && b.Type == from))
					.ToList();
				if (candidates.Count == 0)
				{
					continue;
				}
				candidates = AutomaSelection.Fewest(candidates, h => DistanceToPerson(h, personPlanets));
				var chosen = AutomaSelection.Directional(AutomaSelection.BoardOrder(candidates), support.Direction);
				return new UpgradeStep(chosen.Id, from, to);
			}
			return null;
		}

		/// <summary>
		/// The options are counted left to right as they lie (LF p.12): the free power actions, the board's free Q.I.C.
		/// actions, then the Automa's spaceship tiles in their order: a tile on its spaceship side is one option, each
		/// uncovered space of a tile on its action side another.
		/// </summary>
		public static AutomaStep ChoosePowerQic(GaiaProjectGame game, DecisionCard support)
		{
			var board = game.BoardState.ResearchBoard;
			var options = board.PowerActions
				.Where(a => a.IsAvailable)
				.OrderBy(a => a.Type)
				.Select(a => (AutomaStep)new PowerQicStep(a.Type, null))
				.Concat((board.QicActions ?? Array.Empty<QicActionSpace>())
					.Where(a => a.IsAvailable)
					.OrderBy(a => a.Type)
					.Select(a => new PowerQicStep(null, a.Type)))
				.Concat(AutomaShipTiles.Of(game).SelectMany(TileOptions))
				.ToList();
			var index = AutomaSelection.NumberedIndex(options.Count, support.Count, support.CountDirection);
			return index < 0 ? null : options[index];
		}

		private static IEnumerable<AutomaStep> TileOptions(AutomaShipTile tile)
		{
			if (!tile.ActionSide)
			{
				return new[] { new ExploreShipStep(tile.Ship) };
			}
			bool Free(int space) => space >= 1 && !tile.Marked.Contains(space);
			return Enumerable.Range(1, ShipActions.Spaces)
				.Where(Free)
				.Select(space => new ShipSpaceStep(tile.Ship, space, Free(space - 1) ? space - 1 : null));
		}

		public static ResearchStep ChooseResearch(GaiaProjectGame game, DecisionCard support, bool highest)
		{
			var automa = Automa(game);
			var valid = game.BoardState.ResearchBoard.Tracks
				.OrderBy(t => t.Id)
				.Where(t => CanResearch(game, t))
				.ToList();
			if (highest && valid.Count > 0)
			{
				var top = valid.Max(t => Level(automa, t.Id));
				valid = valid.Where(t => Level(automa, t.Id) == top).ToList();
			}
			var index = AutomaSelection.NumberedIndex(valid.Count, support.Count, support.CountDirection);
			return index < 0 ? null : Step(automa, valid[index]);
		}

		public static ResearchStep ResearchOn(GaiaProjectGame game, ResearchTrackType track)
		{
			var researchTrack = game.BoardState.ResearchBoard.Tracks.Single(t => t.Id == track);
			return CanResearch(game, researchTrack) ? Step(Automa(game), researchTrack) : null;
		}

		/// <summary>
		/// Planet hexes holding a person's structure (a Lantids mine on an Automa planet counts; a gaiaformer does not).
		/// </summary>
		public static IReadOnlyList<Hex> PersonPlanets(GaiaProjectGame game) =>
			game.BoardState.Map.Hexes
				.Where(h => h.PlanetType.HasValue && h.Buildings.Any(b => b.PlayerId != PlayerInGame.AutomaId && PersonStructures.Contains(b.Type)))
				.ToList();

		public static IReadOnlyList<Hex> AutomaPlanets(GaiaProjectGame game) =>
			game.BoardState.Map.Hexes
				.Where(h => h.PlanetType.HasValue && h.Buildings.Any(b => b.PlayerId == PlayerInGame.AutomaId))
				.ToList();

		private static PlayerInGame Automa(GaiaProjectGame game) => game.Players.Single(p => p.IsAutoma);

		private static IReadOnlyList<Hex> PreferForFinalTile(GaiaProjectGame game, AutomaFinalTile finalTile, IReadOnlyList<Hex> candidates, PlayerInGame automa, IReadOnlyList<Hex> automaPlanets)
		{
			var scoring = game.BoardState.ScoringBoard;
			var tile = finalTile switch
			{
				AutomaFinalTile.Top => scoring.FinalScoring1.Id,
				AutomaFinalTile.Bottom => scoring.FinalScoring2.Id,
				_ => (FinalScoringTileType?)null
			};
			return tile switch
			{
				// The base game's sectors are space sectors only: a deep space or interspace tile adds none
				FinalScoringTileType.Sectors => AutomaSelection.Prefer(candidates, h => h.TileKind == TileKind.SpaceSector && automaPlanets.All(a => a.SectorId != h.SectorId)),
				FinalScoringTileType.KnownPlanetTypes => AutomaSelection.Prefer(candidates, h => !automa.State.KnownPlanetTypes.Contains(AsColonized(h.PlanetType!.Value))),
				FinalScoringTileType.GaiaPlanets => AutomaSelection.Prefer(candidates, h => h.PlanetType is PlanetType.Gaia or PlanetType.Transdim),
				// The Lost Fleet's final tiles (asteroids, deep space sectors, the distance from the institute to an academy) add
				// their conditions to the Automa's tiebreaks in slice 8 (LF p.12): until then they prefer nothing
				_ => candidates
			};
		}

		private static PlanetType AsColonized(PlanetType type) => type == PlanetType.Transdim ? PlanetType.Gaia : type;

		private static int? TerraformingSteps(Race race, PlanetType type) => type switch
		{
			PlanetType.Gaia => 1,
			PlanetType.Transdim => 2,
			// LF p.12: the Automa's own count, the same for every faction (a person's mine on asteroids takes no step)
			PlanetType.Asteroids => 2,
			PlanetType.Protoplanet => 3,
			_ => (int)TerraformationUtils.GetBaseTerraformingCost(race, type)
		};

		private static int? DistanceToPerson(Hex hex, IReadOnlyList<Hex> personPlanets) =>
			personPlanets.Count == 0 ? null : personPlanets.Min(p => AutomaSelection.Distance(hex, p));

		private static int Level(PlayerInGame player, ResearchTrackType track) =>
			player.State.ResearchAdvancements.Single(a => a.Track == track).Steps;

		private static bool CanResearch(GaiaProjectGame game, ResearchTrack track)
		{
			var level = Level(Automa(game), track.Id);
			if (level < ResearchUtils.MaxSteps - 1)
			{
				return true;
			}
			if (level > ResearchUtils.MaxSteps - 1)
			{
				return false;
			}
			return track.IsAdvancedTileAvailable || game.Players.All(p => Level(p, track.Id) < ResearchUtils.MaxSteps);
		}

		private static ResearchStep Step(PlayerInGame automa, ResearchTrack track) =>
			new(track.Id, Level(automa, track.Id) == ResearchUtils.MaxSteps - 1 && track.IsAdvancedTileAvailable);
	}
}
