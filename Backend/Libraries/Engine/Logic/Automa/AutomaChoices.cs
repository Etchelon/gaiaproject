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
				MineTieBreak.NearestToPerson => AutomaSelection.Fewest(candidates, h => DistanceToNearest(h, personPlanets)),
				_ => candidates
			};
			candidates = PreferForFinalTile(game, support.FinalTile, candidates, automa, automaPlanets);
			candidates = AutomaSelection.Fewest(candidates, h => TerraformingSteps(automa.RaceId!.Value, h.PlanetType!.Value));
			candidates = AutomaSelection.Fewest(candidates, h => DistanceToNearest(h, personPlanets));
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
				candidates = PreferForDistanceTile(game, automa, from, to, candidates);
				candidates = AutomaSelection.Fewest(candidates, h => DistanceToNearest(h, personPlanets));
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
				// LF p.12's table: (i) the asteroids, then (ii) the planets closest to an uncolonized asteroid
				FinalScoringTileType.Asteroids => NearestTo(
					AutomaSelection.Prefer(candidates, h => h.PlanetType == PlanetType.Asteroids),
					UncolonizedPlanets(game, h => h.PlanetType == PlanetType.Asteroids)),
				FinalScoringTileType.DeepSpaceSectors => PreferOpenDeepSpace(game, candidates),
				// The distance from the institute to an academy adds nothing here (LF p.12's table names only the two tiles
				// above): it acts on the Automa's upgrades
				_ => candidates
			};
		}

		/// <summary>
		/// LF p.12: with the tile "longest distance between your planetary institute and one of your academies" in play, a
		/// mine upgraded to a trading station (2b, once the institute is built and neither academy yet) and a trading station
		/// upgraded to a research lab (2d) are the ones furthest from the Automa's institute, before the base tiebreaks.
		/// "In play" is either slot, whatever the support card names (the author's call 5). The Firaks' list upgrades the same
		/// way, so it is narrowed too (call 3). With no institute on the map nothing is narrowed (LF p.12's 2b condition; for
		/// 2d, the author's call 4).
		/// </summary>
		private static IReadOnlyList<Hex> PreferForDistanceTile(GaiaProjectGame game, PlayerInGame automa, BuildingType from, BuildingType to, IReadOnlyList<Hex> candidates)
		{
			var scoring = game.BoardState.ScoringBoard;
			var inPlay = scoring.FinalScoring1.Id == FinalScoringTileType.InstituteToAcademyDistance
				|| scoring.FinalScoring2.Id == FinalScoringTileType.InstituteToAcademyDistance;
			var buildings = automa.State.Buildings;
			var applies = (from, to) switch
			{
				(BuildingType.Mine, BuildingType.TradingStation) => !buildings.AcademyLeft && !buildings.AcademyRight,
				(BuildingType.TradingStation, BuildingType.ResearchLab) => true,
				_ => false
			};
			if (!inPlay || !applies)
			{
				return candidates;
			}
			var institute = game.BoardState.Map.Hexes
				.FirstOrDefault(h => h.Buildings.Any(b => b.PlayerId == automa.Id && b.Type == BuildingType.PlanetaryInstitute));
			return institute == null ? candidates : AutomaSelection.Most(candidates, h => AutomaSelection.Distance(institute, h));
		}

		/// <summary>
		/// LF p.12's table for "most deep space sectors": (i) the planets in deep space sectors where the Automa has no
		/// colonized planet yet, then (ii) the planets closest to an uncolonized planet in such a sector.
		/// </summary>
		private static IReadOnlyList<Hex> PreferOpenDeepSpace(GaiaProjectGame game, IReadOnlyList<Hex> candidates)
		{
			var automaSectors = LostFleetRules.DeepSpaceSectorsOf(game, PlayerInGame.AutomaId);
			bool Open(Hex h) => h.TileKind == TileKind.DeepSpace && !automaSectors.Contains(h.SectorId);
			return NearestTo(AutomaSelection.Prefer(candidates, Open), UncolonizedPlanets(game, Open));
		}

		/// <summary>
		/// The planet hexes with no building at all that the predicate keeps, anywhere on the map: the Automa's "empty"
		/// (Automa spec §5). A planet holding a Gaiaformer is not one, since the Automa could not build there.
		/// </summary>
		private static IReadOnlyList<Hex> UncolonizedPlanets(GaiaProjectGame game, Func<Hex, bool> where) =>
			game.BoardState.Map.Hexes
				.Where(h => h.PlanetType.HasValue && h.Buildings.Count == 0 && where(h))
				.ToList();

		// (ii) decides only when (i) kept nothing: a candidate that meets (i) is a target itself, at distance 0. With no
		// target on the map it narrows nothing
		private static IReadOnlyList<Hex> NearestTo(IReadOnlyList<Hex> candidates, IReadOnlyList<Hex> targets) =>
			AutomaSelection.Fewest(candidates, h => DistanceToNearest(h, targets));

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

		private static int? DistanceToNearest(Hex hex, IReadOnlyList<Hex> targets) =>
			targets.Count == 0 ? null : targets.Min(t => AutomaSelection.Distance(hex, t));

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
