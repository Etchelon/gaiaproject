using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Common;
using GaiaProject.Common.Extensions;
using GaiaProject.Common.Utils;
using GaiaProject.Engine.Commands;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.Catalog;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;

namespace GaiaProject.Engine.Logic.Board
{
	public class BoardRandomizer
	{
		private readonly string[] _playerIds;
		private readonly int _nPlayers;
		private readonly MapShape _mapShape;
		private readonly bool _soloAgainstAutoma;
		private readonly Expansion _expansion;
		private readonly DictatedSetup _setup;
		private const int NumberOfRounds = 6;
		private const int NumberOfFinalScoringTiles = 2;
		private const int NumberOfFreeStandardTechnologyTiles = 3;
		private const int NumberOfFederationTokensPerType = 3;

		public BoardState Board { get; private set; }

		public BoardRandomizer(IEnumerable<string> playerIds, GameOptions options, DictatedSetup setup = null)
		{
			_setup = setup;
			_playerIds = playerIds.ToArray();
			_nPlayers = _playerIds.Length;
			_soloAgainstAutoma = options.Automa != null;
			_expansion = options.Expansion;
			// The shape comes from the seats, the Automa's included: the website sends a MapShape the engine has always ignored
			_mapShape = (MapShape)_nPlayers;
		}

		public void Randomize()
		{
			Board = new BoardState();
			// The scoring tiles first: the final tile for the most asteroids asks the map for at least 6 asteroids (LF p.4)
			RandomizeRounds();
			RandomizeMap();
			RandomizeResearchBoard();
			RandomizeRoundBoosters();
			RandomizeFederations();
			RandomizeShips();
			LayExtensionAndEconomyTile();
			LayTerraformingRow();
		}

		/// <summary>
		/// The terraforming board's row of the seven standard colours, dictated or laid at random before anyone chooses a
		/// faction (LF p.8), in every Lost Fleet game: it is stored whether or not the Moweyds or the Tinkeroids play.
		/// </summary>
		private void LayTerraformingRow()
		{
			if (Board.LostFleet == null)
			{
				return;
			}
			Board.LostFleet.TerraformingRow = _setup?.TerraformingRow?.ToList() ?? Shuffled(TerraformingBoard.StandardTypes);
		}

		/// <summary>
		/// The scoring board extension with one more advanced tech tile (LF p.5), and the adjusted Economy tile with a side up
		/// (LF p.6), both dictated or drawn at random, on a board with ships (a Lost Fleet game) only. The extension's tile is
		/// none of the six above the research areas: the seven are different tiles.
		/// </summary>
		private void LayExtensionAndEconomyTile()
		{
			if (Board.LostFleet == null)
			{
				return;
			}
			var onResearchBoard = Board.ResearchBoard.Tracks.Select(t => t.AdvancedTileType).ToHashSet();
			var left = GameCatalog.InPlay<AdvancedTechnologyTileType>(_expansion).Where(t => !onResearchBoard.Contains(t)).ToList();
			Board.LostFleet.Extension = new ScoringBoardExtension
			{
				Side = _setup?.ExtensionSide ?? DrawExtensionSide(),
				AdvancedTile = _setup?.ExtraAdvancedTile ?? left[ThreadSafeRandom.ThisThreadsRandom.Next(left.Count)],
				IsAdvancedTileAvailable = true,
			};
			var sides = Enum.GetValues<EconomyTileSide>();
			Board.LostFleet.EconomyTile = _setup?.EconomyTile ?? sides[ThreadSafeRandom.ThisThreadsRandom.Next(sides.Length)];
		}

		// Named one by one, so that a member added to the enum later is never drawn by accident
		private static readonly ExtensionSide[] ExtensionSides = { ExtensionSide.VictoryPoints, ExtensionSide.Shuttles };

		/// <summary>
		/// The side of the scoring board extension (LF p.5): always the 25 VP side with 2 players and in the solo game, which
		/// uses the 2-player setup (LF p.11); with 3 or 4 a random side in every game (owner ruling, 2026-12-02). A solo game
		/// counts the Automa's seat, so it is told apart by the Automa itself.
		/// </summary>
		private ExtensionSide DrawExtensionSide()
		{
			if (_nPlayers < 3 || _soloAgainstAutoma)
			{
				return ExtensionSide.VictoryPoints;
			}
			return ExtensionSides[ThreadSafeRandom.ThisThreadsRandom.Next(ExtensionSides.Length)];
		}

		/// <summary>
		/// One board for each ship on the map, none for a map without ships (a base game). Each ship holds one of the new
		/// federation tokens, and each ship with a place for one a stack of one kind of the new standard tech tiles, all
		/// dictated or dealt at random (LF p.6, p.11), and the Twilight as many artifacts as players. In the solo game the
		/// Automa has already explored one ship, dictated or drawn at random (LF p.11): its shuttle stands on that ship's
		/// first space.
		/// </summary>
		private void RandomizeShips()
		{
			var ships = Board.Map.Hexes.Where(h => h.Spaceship.HasValue).Select(h => h.Spaceship.Value).OrderBy(s => s).ToList();
			if (!ships.Any())
			{
				return;
			}
			Board.LostFleet = new LostFleetState { Ships = ships.Select(s => new ShipState { Id = s }).ToList() };
			if (_setup?.Ships != null)
			{
				foreach (var dictated in _setup.Ships)
				{
					var ship = Board.LostFleet.Ships.Single(s => s.Id == dictated.Ship);
					ship.TechTiles = dictated.TechTile.HasValue ? NewStack(dictated.TechTile.Value) : null;
					ship.FederationToken = dictated.FederationToken;
				}
			}
			else
			{
				// With 2 players only 2 ships have a place: the third kind goes back to the box; with 3 or 4 players all three kinds are dealt
				var tiles = new Queue<StandardTechnologyTileType>(Shuffled(GameCatalog.OnShips<StandardTechnologyTileType>(_expansion)));
				var tokens = new Queue<FederationTokenType>(Shuffled(GameCatalog.OnShips<FederationTokenType>(_expansion)));
				foreach (var ship in Board.LostFleet.Ships)
				{
					ship.TechTiles = LostFleetRules.HasATechTilePlace(ship.Id) ? NewStack(tiles.Dequeue()) : null;
					ship.FederationToken = tokens.Dequeue();
				}
			}
			// As many artifacts as players on the Twilight, the others back to the box (LF p.6); the solo board has no Twilight (LF p.11)
			var twilight = Board.LostFleet.Ships.SingleOrDefault(s => s.Id == Spaceship.Twilight);
			if (twilight != null)
			{
				var artifacts = _setup?.Artifacts ?? Shuffled(GameCatalog.OnShips<ArtifactType>(_expansion)).Take(_nPlayers).ToArray();
				twilight.Artifacts = artifacts.Select(a => (ArtifactType?)a).ToList();
			}
			if (_soloAgainstAutoma)
			{
				var explored = _setup?.AutomaShip ?? ships[ThreadSafeRandom.ThisThreadsRandom.Next(ships.Count)];
				Board.LostFleet.Ships.Single(s => s.Id == explored).Shuttles.Add(new ShuttleOnShip { PlayerId = PlayerInGame.AutomaId, Space = 1 });
			}
		}

		private void RandomizeMap()
		{
			var finalTiles = new[] { Board.ScoringBoard.FinalScoring1.Id, Board.ScoringBoard.FinalScoring2.Id };
			var mapService = new MapService(_nPlayers, MapShapeOfTheGame(), _setup?.Map, finalTiles.Contains(FinalScoringTileType.Asteroids));
			Board.Map = mapService.Map;
		}

		/// <summary>
		/// A Lost Fleet game has its own board for each player count (LF p.4, p.5); the solo one (LF p.11) has the 2-player
		/// spaces with other interspace tiles.
		/// </summary>
		private MapShape MapShapeOfTheGame()
		{
			if (_expansion != Expansion.LostFleet)
			{
				return _mapShape;
			}
			if (_soloAgainstAutoma)
			{
				return MapShape.LostFleet1P;
			}
			return _nPlayers switch
			{
				2 => MapShape.LostFleet2P,
				3 => MapShape.LostFleet3P,
				4 => MapShape.LostFleet4P,
				_ => throw new InvalidOperationException($"The Lost Fleet has no board for {_nPlayers} seats."),
			};
		}

		private void RandomizeRounds()
		{
			var scoringTiles = _setup?.RoundScoringTiles ?? Draw<RoundScoringTileType>(NumberOfRounds);
			int roundNo = 0;

			var finalScoringTiles = _setup?.FinalScoringTiles ?? DrawFinalScoringTiles();

			var random = new Random();
			Board.ScoringBoard = new ScoringBoard
			{
				ScoringTiles = scoringTiles.Select(scoringTile => new ScoringTile
				{
					Id = scoringTile,
					RoundNumber = ++roundNo
				})
				.ToArray(),
				FinalScoring1 = new FinalScoringState
				{
					Id = finalScoringTiles[0],
					Players = _playerIds.Select(playerId => new FinalScoringState.PlayerState { Count = 0, PlayerId = playerId }).ToList()
				},
				FinalScoring2 = new FinalScoringState
				{
					Id = finalScoringTiles[1],
					Players = _playerIds.Select(playerId => new FinalScoringState.PlayerState { Count = 0, PlayerId = playerId }).ToList()
				}
			};
		}

		/// <summary>
		/// The two final scoring tiles at random. A dictated map is never turned over for asteroids, so with fewer than 6 the
		/// tile for the most asteroids stays out of the draw (LF p.4).
		/// </summary>
		private FinalScoringTileType[] DrawFinalScoringTiles()
		{
			var map = _setup?.Map;
			if (map == null || MapService.AsteroidsOf(MapShapeOfTheGame(), map) >= LostFleetMapBuilder.MinimumAsteroids)
			{
				return Draw<FinalScoringTileType>(NumberOfFinalScoringTiles);
			}
			return Shuffled(GameCatalog.InPlay<FinalScoringTileType>(_expansion).Where(t => t != FinalScoringTileType.Asteroids))
				.Take(NumberOfFinalScoringTiles)
				.ToArray();
		}

		private void RandomizeResearchBoard()
		{
			var researchTrackTypes = Enum.GetValues(typeof(ResearchTrackType)).Cast<int>().ToList();

			var allStandardTechnologyTiles = _setup?.StandardTiles ?? Draw<StandardTechnologyTileType>(researchTrackTypes.Count + NumberOfFreeStandardTechnologyTiles);
			// A dictated tile of the scoring board extension (a Lost Fleet game only) never lies above a research area too
			var allAdvancedTechnologyTiles = _setup?.AdvancedTiles
				?? Shuffled(GameCatalog.InPlay<AdvancedTechnologyTileType>(_expansion).Where(t => t != _setup?.ExtraAdvancedTile)).Take(researchTrackTypes.Count).ToArray();

			var tracks = Enumerable.Range(0, researchTrackTypes.Count).Select(n => new ResearchTrack
			{
				Id = (ResearchTrackType)n,
				AdvancedTileType = allAdvancedTechnologyTiles[n],
				IsAdvancedTileAvailable = true,
				StandardTiles = new TechnologyTilePile { Type = allStandardTechnologyTiles[n], Total = _nPlayers, Remaining = _nPlayers },
				IsLostPlanetAvailable = (ResearchTrackType)n == ResearchTrackType.Navigation
			}).ToArray();
			Board.ResearchBoard = new ResearchBoard
			{
				Tracks = tracks,
				FreeStandardTiles = allStandardTechnologyTiles.Skip(tracks.Length).Take(NumberOfFreeStandardTechnologyTiles).Select(standardTile => new TechnologyTilePile
				{
					Type = standardTile,
					Total = _nPlayers,
					Remaining = _nPlayers,
				}).ToArray(),
				PowerActions = GameCatalog.InPlay<PowerActionType>(_expansion).Select(type => new PowerActionSpace { Type = type, IsAvailable = true }).ToArray(),
				QicActions = GameCatalog.InPlay<QicActionType>(_expansion).Select(type => new QicActionSpace { Type = type, IsAvailable = true }).ToArray()
			};
		}

		private void RandomizeRoundBoosters()
		{
			var numberOfRoundBoosters = _nPlayers + 3;
			var roundBoosters = _setup?.RoundBoosters ?? Draw<RoundBoosterType>(numberOfRoundBoosters);
			Board.RoundBoosters = new RoundBoosters
			{
				AvailableRoundBooster = roundBoosters.Select(roundBooster => new RoundBoosters.RoundBoosterTile
				{
					Id = roundBooster,
					PlayerId = null
				})
				.ToArray()
			};
		}

		/// <summary>The first count members of a shuffle of those in play, for a list the setup does not dictate.</summary>
		private T[] Draw<T>(int count) where T : struct, Enum
		{
			return Shuffled(GameCatalog.InPlay<T>(_expansion)).Take(count).ToArray();
		}

		private static List<T> Shuffled<T>(IEnumerable<T> members)
		{
			var all = members.ToList();
			all.Shuffle();
			return all;
		}

		private static TechnologyTilePile NewStack(StandardTechnologyTileType type)
		{
			return new TechnologyTilePile { Type = type, Total = LostFleetRules.TechTilesOfAStack, Remaining = LostFleetRules.TechTilesOfAStack };
		}

		private void RandomizeFederations()
		{
			var allFederationTokens = GameCatalog.InPlay<FederationTokenType>(_expansion)
				.Where(t => t != FederationTokenType.Gleens)
				.ToList();
			allFederationTokens.Shuffle();
			var tokenForTerraformingTrack = allFederationTokens.First();
			int tokenNo = 0;
			// The Automa takes no federation token: each pile holds one fewer
			var soloReduction = _soloAgainstAutoma ? 1 : 0;
			var track = Board.ResearchBoard.Tracks.First(t => t.Id == ResearchTrackType.Terraformation);
			track.Federation = tokenForTerraformingTrack;
			track.IsFederationTokenAvailable = true;
			Board.Federations = new Federations
			{
				Tokens = allFederationTokens.Select(tokenType =>
				{
					var qty = NumberOfFederationTokensPerType - soloReduction - (tokenNo++ == 0 ? 1 : 0);
					return new Federations.FederationTokenPile
					{
						Type = tokenType,
						InitialQuantity = qty,
						Remaining = qty
					};
				})
				.ToList()
			};
		}
	}
}
