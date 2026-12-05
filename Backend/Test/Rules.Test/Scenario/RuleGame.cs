using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GaiaProject.Core.Logic;
using GaiaProject.Engine.Commands;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Decisions;
using GaiaProject.Engine.Model.Players;
using Microsoft.Extensions.Logging.Abstractions;

namespace Rules.Test.Scenario
{
	/// <summary>
	/// A game for a rule test: started on a fixed board, stored in memory, played through the server's own path
	/// (GameManager.HandleAction). Moves are played by the engine's rules; the shortcuts (Edit, EditGame, PlaceBuilding,
	/// GiveTechnologyTile) only arrange a position and run no rule.
	/// </summary>
	public class RuleGame
	{
		private const int MaxSkippedMoves = 500;

		private readonly InMemoryGameData _store;
		private readonly GameManager _manager;
		private readonly string _gameId;
		private readonly List<string> _moves = new();

		private RuleGame(InMemoryGameData store, GameManager manager, string gameId)
		{
			_store = store;
			_manager = manager;
			_gameId = gameId;
		}

		/// <summary>The id of the player in a seat, 1-based: "P1".."P4".</summary>
		public static string SeatId(int seat) => $"P{seat}";

		#region Starting a game

		/// <summary>
		/// A game on the introductory board with these races in this turn order, in the initial placement of the setup.
		/// Races and player states are made as GameManager.CreateGame makes them once it has drawn the races.
		/// </summary>
		public static RuleGame Start(params Race[] racesInTurnOrder)
		{
			var nPlayers = racesInTurnOrder.Length;
			if (nPlayers is < 2 or > 4)
			{
				throw new ArgumentException("A rule test plays with 2 to 4 races", nameof(racesInTurnOrder));
			}
			if (racesInTurnOrder.Distinct().Count() != nPlayers)
			{
				throw new ArgumentException("Every race plays once", nameof(racesInTurnOrder));
			}
			var options = new GameOptions
			{
				GameName = "Rule test",
				MapShape = Boards.IntroductoryShape(nPlayers),
				FactionSelectionMode = RaceSelectionMode.Random,
				Auction = false,
				RotateSectorsInSetup = false,
				StartingVPs = 10,
			};
			var players = NewPlayers(nPlayers);
			for (var i = 0; i < nPlayers; i++)
			{
				players[i].RaceId = racesInTurnOrder[i];
			}
			var game = NewGame(players, options);
			var turnOrder = 0;
			foreach (var player in game.Players)
			{
				player.State = Factory.InitialPlayerState(player.RaceId!.Value, ++turnOrder);
			}
			return Store(game);
		}

		/// <summary>
		/// A Lost Fleet game of 2 to 4 players on the board of Boards.LostFleet for that many, made by GameManager.CreateGame
		/// with these races in this turn order, in the initial placement of the setup. The ships hold the pieces of
		/// Boards.LostFleetShips, the Twilight the artifacts of Boards.LostFleetArtifactsFor, the Economy tile shows the side of
		/// Boards.LostFleetEconomyTile and the scoring board extension holds Boards.LostFleetExtensionTile. The round scoring
		/// tiles, the final scoring tiles and the round boosters are those of Boards.LostFleetRoundTiles,
		/// Boards.LostFleetFinalTiles and Boards.LostFleetBoostersFor; the advanced tech tiles are drawn.
		/// </summary>
		public static RuleGame StartLostFleet(params Race[] racesInTurnOrder)
		{
			return StartLostFleet(_ => { }, racesInTurnOrder);
		}

		/// <summary>StartLostFleet with the pieces on the ships the test names.</summary>
		public static RuleGame StartLostFleet(DictatedShip[] ships, params Race[] racesInTurnOrder)
		{
			return StartLostFleet(setup => setup.Ships = ships, racesInTurnOrder);
		}

		/// <summary>
		/// StartLostFleet with more of the setup named, for 2 to 4 races: dictate changes the setup the helper would send (the
		/// factions, the map of Boards.LostFleet(n), Boards.LostFleetShips(n), Boards.LostFleetEconomyTile,
		/// Boards.LostFleetExtensionTile, Boards.LostFleetArtifactsFor(n), Boards.LostFleetRoundTiles,
		/// Boards.LostFleetFinalTiles, Boards.LostFleetBoostersFor(n), where n is the number of races) before the game is
		/// created.
		/// </summary>
		public static RuleGame StartLostFleet(Action<DictatedSetup> dictate, params Race[] racesInTurnOrder)
		{
			var players = racesInTurnOrder.Length;
			if (players is < 2 or > 4)
			{
				throw new ArgumentException("The Lost Fleet boards of the rule tests are for 2 to 4 players", nameof(racesInTurnOrder));
			}
			var options = new GameOptions
			{
				GameName = "Rule test",
				Expansion = Expansion.LostFleet,
				TurnOrderSelectionMode = TurnOrderSelectionMode.Assigned,
				FactionSelectionMode = RaceSelectionMode.Random,
				Auction = false,
				RotateSectorsInSetup = false,
				StartingVPs = 10,
			};
			var command = new CreateGameCommand
			{
				PlayerIds = Enumerable.Range(2, players - 1).Select(SeatId).ToArray(),
				Options = options,
				Setup = new DictatedSetup
				{
					Factions = racesInTurnOrder,
					Map = Boards.LostFleet(players),
					Ships = Boards.LostFleetShips(players),
					EconomyTile = Boards.LostFleetEconomyTile,
					ExtraAdvancedTile = Boards.LostFleetExtensionTile,
					Artifacts = Boards.LostFleetArtifactsFor(players),
					RoundScoringTiles = Boards.LostFleetRoundTiles,
					FinalScoringTiles = Boards.LostFleetFinalTiles,
					RoundBoosters = Boards.LostFleetBoostersFor(players),
				},
			};
			dictate(command.Setup);
			return Create(command, SeatId(1));
		}

		/// <summary>
		/// A solo Lost Fleet game on the solo board of Boards.LostFleet, made by GameManager.CreateGame with the person's
		/// faction dictated and the Automa (level Automa) playing the faction named, in the state creation leaves it: the
		/// initial placement of the setup, with the Automa's own moves played while it is the active player. The Automa's
		/// faction cannot have the person's colour. The Automa's shuttle stands on space 1 of automaShip, so that every rule test
		/// knows where it is. The ships hold the pieces named, or those of Boards.LostFleetShips when none are; the Economy tile,
		/// the scoring board extension, the round and final scoring tiles and the round boosters (five: the Automa counts as a
		/// player) are those of StartLostFleet.
		/// </summary>
		public static RuleGame StartLostFleetSolo(Race person, Race automa, Spaceship automaShip = Spaceship.Eclipse, DictatedShip[]? ships = null)
		{
			return StartLostFleetSolo(setup =>
			{
				setup.AutomaShip = automaShip;
				setup.Ships = ships ?? Boards.LostFleetShips(1);
			}, person, automa);
		}

		/// <summary>
		/// StartLostFleetSolo with more of the setup named: dictate changes the setup the helper would send (the person's
		/// faction, the map of Boards.LostFleet(1), the Eclipse for the Automa, Boards.LostFleetShips(1), and the pieces of
		/// StartLostFleet but the artifacts) before the game is created. The Automa plays at the level named.
		/// </summary>
		public static RuleGame StartLostFleetSolo(Action<DictatedSetup> dictate, Race person, Race automa, AutomaDifficulty difficulty = AutomaDifficulty.Automa)
		{
			var options = new GameOptions
			{
				GameName = "Rule test",
				Expansion = Expansion.LostFleet,
				// Factions are dictated only when they are dealt at random
				FactionSelectionMode = RaceSelectionMode.Random,
				Auction = false,
				RotateSectorsInSetup = false,
				StartingVPs = 10,
				Automa = new AutomaOptions { Faction = automa, Difficulty = difficulty },
			};
			var command = new CreateGameCommand
			{
				PlayerIds = Array.Empty<string>(),
				Options = options,
				Setup = new DictatedSetup
				{
					Factions = new[] { person },
					Map = Boards.LostFleet(1),
					AutomaShip = Spaceship.Eclipse,
					Ships = Boards.LostFleetShips(1),
					EconomyTile = Boards.LostFleetEconomyTile,
					ExtraAdvancedTile = Boards.LostFleetExtensionTile,
					RoundScoringTiles = Boards.LostFleetRoundTiles,
					FinalScoringTiles = Boards.LostFleetFinalTiles,
					RoundBoosters = Boards.LostFleetBoosters,
				},
			};
			dictate(command.Setup);
			return Create(command, SeatId(1));
		}

		/// <summary>
		/// A game on the introductory board whose players have no race and no player state yet: the options decide the
		/// first setup step (race selection, auction or map assembly), whose own effects make the player states.
		/// </summary>
		public static RuleGame StartWithoutRaces(int players, GameOptions options)
		{
			if (players is < 2 or > 4)
			{
				throw new ArgumentException("A rule test plays with 2 to 4 players", nameof(players));
			}
			return Store(NewGame(NewPlayers(players), options));
		}

		/// <summary>
		/// A game made by GameManager.CreateGame itself, with its random turn order, races and board: a test using it checks
		/// properties only, never hexes or tiles.
		/// </summary>
		public static RuleGame Create(CreateGameCommand command, string createdBy)
		{
			var store = new InMemoryGameData();
			var manager = NewManager(store);
			var game = manager.CreateGame(command, createdBy).GetAwaiter().GetResult();
			return new RuleGame(store, manager, game.Id);
		}

		/// <summary>Create for players "P1".."Pn", "P1" creating the game and inviting the others.</summary>
		public static RuleGame Create(int players, GameOptions options)
		{
			var invited = Enumerable.Range(2, players - 1).Select(SeatId).ToArray();
			return Create(new CreateGameCommand { PlayerIds = invited, Options = options }, SeatId(1));
		}

		/// <summary>The game of Snapshots/&lt;name&gt;.json, in GameDocumentSerializer's format.</summary>
		public static RuleGame FromSnapshot(string name)
		{
			var path = Path.Combine(AppContext.BaseDirectory, "Snapshots", $"{name}.json");
			var game = GameDocumentSerializer.FromJson<GaiaProjectGame>(File.ReadAllText(path));
			var store = new InMemoryGameData();
			store.Put(game);
			return new RuleGame(store, NewManager(store), game.Id);
		}

		private static List<PlayerInGame> NewPlayers(int count)
		{
			return Enumerable.Range(1, count)
				.Select(seat => new PlayerInGame
				{
					Id = SeatId(seat),
					Username = SeatId(seat),
					InitialOrder = seat,
					IsWinner = false,
					Actions = new ActionState(),
				})
				.ToList();
		}

		private static GaiaProjectGame NewGame(List<PlayerInGame> players, GameOptions options)
		{
			var game = new GaiaProjectGame
			{
				Name = options.GameName,
				CreatedBy = players[0].Id,
				Created = DateTime.UtcNow,
				CurrentPhaseId = GamePhase.Setup,
				BoardState = Boards.Introductory(players.Count),
				Players = players,
				Setup = Factory.InitialSetupPhase(players[0].Id, players, options),
				Options = options,
				GameLogs = new List<GameLog>(),
			};
			game.LogSystemMessage(game.Setup.SubPhase.ToDescription(), true);
			return game;
		}

		private static RuleGame Store(GaiaProjectGame game)
		{
			var store = new InMemoryGameData();
			var id = store.CreateGame(game).GetAwaiter().GetResult();
			return new RuleGame(store, NewManager(store), id);
		}

		private static GameManager NewManager(InMemoryGameData store)
		{
			return new GameManager(NullLogger<GameManager>.Instance, store, new UserManager(new NoUsers()));
		}

		#endregion

		#region Skipping ahead, by playing

		/// <summary>
		/// Plays the setup's placements and booster picks in the order the engine asks for them, each race placing on its
		/// hexes in the order given and taking its booster, then answers round 1's income decisions as SkipToRound does.
		/// </summary>
		public RuleGame SkipSetup(IReadOnlyDictionary<Race, string[]> startingHexIds, IReadOnlyDictionary<Race, RoundBoosterType> boosters)
		{
			var placed = new Dictionary<Race, int>();
			return PlaySetup(
				race =>
				{
					var hexes = startingHexIds.TryGetValue(race, out var ids) ? ids : throw Failure($"SkipSetup has no starting hexes for {race}");
					var k = placed.GetValueOrDefault(race);
					if (k >= hexes.Length)
					{
						throw Failure($"{race} places structure {k + 1} but SkipSetup lists {hexes.Length} hexes for it");
					}
					placed[race] = k + 1;
					return hexes[k];
				},
				race => boosters.TryGetValue(race, out var booster) ? booster : throw Failure($"SkipSetup has no round booster for {race}"))
				.SkipToRound(1);
		}

		/// <summary>
		/// SkipSetup with the defaults of Boards, chosen by seat: each placement takes the next default hex of the race's
		/// starting planet type still free, each booster pick the first booster still free.
		/// </summary>
		public RuleGame SkipSetupWithDefaults()
		{
			return PlayDefaultSetup().SkipToRound(1);
		}

		/// <summary>
		/// SkipSetupWithDefaults, stopping in round 1 at the first decision of the type (SkipToDecision) instead of at the
		/// action phase.
		/// </summary>
		public RuleGame SkipSetupWithDefaultsUntil(PendingDecisionType type)
		{
			return PlayDefaultSetup().SkipToDecision(type, 1);
		}

		private RuleGame PlayDefaultSetup()
		{
			var nPlayers = Game.Players.Count;
			var taken = new Dictionary<PlanetType, int>();
			return PlaySetup(
				race =>
				{
					var type = FactionBoards.StartingPlanet(race);
					var hexes = Boards.DefaultStartingHexes(nPlayers, type);
					var k = taken.GetValueOrDefault(type);
					if (k >= hexes.Count)
					{
						throw Failure($"{race} needs default {type} hex {k + 1}, the {nPlayers}-player board lists {hexes.Count}");
					}
					taken[type] = k + 1;
					return hexes[k];
				},
				_ => FirstFreeBooster(Game));
		}

		/// <summary>
		/// Plays to the action phase of a round: each player passes with the first free booster, a decision is answered
		/// with DefaultAnswer. Income and Gaia phases run by the engine's own rules on the way.
		/// </summary>
		public RuleGame SkipToRound(int round)
		{
			if (round is < 1 or > GaiaProjectGame.LastRound)
			{
				throw new ArgumentOutOfRangeException(nameof(round), round, "A game has rounds 1 to 6");
			}
			for (var played = 0; ; played++)
			{
				var game = Game;
				if (game.CurrentPhaseId != GamePhase.Rounds || game.Ended.HasValue)
				{
					throw Failure($"SkipToRound({round}) needs a game in its rounds: skip the setup first");
				}
				if (game.Rounds.CurrentRound > round)
				{
					throw Failure($"SkipToRound({round}): the game is already in round {game.Rounds.CurrentRound}");
				}
				if (game.Rounds.CurrentRound == round && game.Rounds.SubPhase == RoundSubPhase.Actions)
				{
					return this;
				}
				if (played == MaxSkippedMoves)
				{
					throw Failure($"SkipToRound({round}) played {played} moves without reaching it");
				}
				var player = game.ActivePlayer ?? throw Failure($"SkipToRound({round}): nobody is the active player");
				var race = RaceOf(player);
				var decision = player.Actions.PendingDecision;
				Play(race, decision != null ? DefaultAnswer(race, decision) : new PassAction { SelectedRoundBooster = FirstFreeBooster(game) });
			}
		}

		/// <summary>
		/// Plays as SkipToRound does, and stops in the round when the active player's pending decision is of the type; at once
		/// when it already is. Reaching the round's action phase without that decision fails the test.
		/// </summary>
		public RuleGame SkipToDecision(PendingDecisionType type, int round)
		{
			if (round is < 1 or > GaiaProjectGame.LastRound)
			{
				throw new ArgumentOutOfRangeException(nameof(round), round, "A game has rounds 1 to 6");
			}
			for (var played = 0; ; played++)
			{
				var game = Game;
				if (game.CurrentPhaseId != GamePhase.Rounds || game.Ended.HasValue)
				{
					throw Failure($"SkipToDecision({type}, {round}) needs a game in its rounds: skip the setup first");
				}
				if (game.Rounds.CurrentRound > round)
				{
					throw Failure($"SkipToDecision({type}, {round}): the game is already in round {game.Rounds.CurrentRound}");
				}
				var player = game.ActivePlayer ?? throw Failure($"SkipToDecision({type}, {round}): nobody is the active player");
				var race = RaceOf(player);
				var decision = player.Actions.PendingDecision;
				if (game.Rounds.CurrentRound == round)
				{
					if (decision?.Type == type)
					{
						return this;
					}
					if (game.Rounds.SubPhase == RoundSubPhase.Actions)
					{
						throw Failure($"SkipToDecision({type}, {round}) reached the round's action phase without that decision");
					}
				}
				if (played == MaxSkippedMoves)
				{
					throw Failure($"SkipToDecision({type}, {round}) played {played} moves without reaching it");
				}
				Play(race, decision != null ? DefaultAnswer(race, decision) : new PassAction { SelectedRoundBooster = FirstFreeBooster(game) });
			}
		}

		/// <summary>
		/// Plays to the end of the game: SkipToRound(6), then every player passes, a decision answered with DefaultAnswer.
		/// The final scoring runs by the engine's own rules.
		/// </summary>
		public RuleGame SkipToGameEnd()
		{
			SkipToRound(GaiaProjectGame.LastRound);
			for (var played = 0; ; played++)
			{
				var game = Game;
				if (game.Ended.HasValue)
				{
					return this;
				}
				if (played == MaxSkippedMoves)
				{
					throw Failure($"SkipToGameEnd played {played} moves without ending the game");
				}
				var player = game.ActivePlayer ?? throw Failure("SkipToGameEnd: nobody is the active player");
				var race = RaceOf(player);
				var decision = player.Actions.PendingDecision;
				Play(race, decision != null ? DefaultAnswer(race, decision) : new PassAction());
			}
		}

		private RuleGame PlaySetup(Func<Race, string> nextHex, Func<Race, RoundBoosterType> booster)
		{
			for (var played = 0; ; played++)
			{
				var game = Game;
				if (game.CurrentPhaseId != GamePhase.Setup)
				{
					// The income of round 1 may ask for decisions before its action phase: the caller plays them
					return this;
				}
				if (played == MaxSkippedMoves)
				{
					throw Failure($"The setup did not end after {played} moves");
				}
				var player = game.ActivePlayer ?? throw Failure("Nobody is the active player of the setup");
				var race = RaceOf(player);
				var possible = player.Actions.PossibleActions;
				if (possible.Contains(ActionType.PlaceInitialStructure))
				{
					Play(race, new PlaceInitialStructureAction { TargetHexId = nextHex(race) });
				}
				else if (possible.Contains(ActionType.SelectStartingRoundBooster))
				{
					Play(race, new SelectStartingRoundBoosterAction { Booster = booster(race) });
				}
				else
				{
					throw Failure($"The setup asks {race} for {string.Join(", ", possible)}, which SkipSetup does not play");
				}
			}
		}

		/// <summary>
		/// The first option of a decision: the incomes in the order listed, no to every yes-or-no question, no resources for
		/// the Terrans' returning power, ending the turn after a main action, the first tinkering tile offered.
		/// </summary>
		private PlayerAction DefaultAnswer(Race race, PendingDecision decision)
		{
			return decision switch
			{
				SortIncomesDecision sort => new SortIncomesAction
				{
					SortedIncomes = Enumerable.Range(0, sort.PowerIncomes.Count + sort.PowerTokenIncomes.Count).ToList(),
				},
				ChargePowerDecision => new ChargePowerAction { Accepted = false },
				TaklonsLeechDecision => new TaklonsLeechAction { Accepted = false },
				TerransDecideIncomeDecision => new TerransDecideIncomeAction(),
				ItarsBurnPowerForTechnologyTileDecision => new ItarsBurnPowerForTechnologyTileAction { Accepted = false },
				AcceptOrDeclineLastStepDecision lastStep => new AcceptOrDeclineLastStepAction { Accepted = false, Track = lastStep.Track },
				PerformConversionOrPassTurnDecision => new PassTurnAction(),
				ChooseTinkeringTileDecision choose => new ChooseTinkeringTileAction { Tile = choose.Tiles.First() },
				_ => throw Failure($"SkipToRound has no answer to {race}'s {decision.Type} decision"),
			};
		}

		private static RoundBoosterType FirstFreeBooster(GaiaProjectGame game)
		{
			return game.BoardState.RoundBoosters.AvailableRoundBooster.First(b => !b.IsTaken).Id;
		}

		#endregion

		#region Shortcuts: no rule runs

		/// <summary>Changes a player's state as it is stored. No rule runs.</summary>
		public RuleGame Edit(Race race, Action<PlayerState> change)
		{
			return EditGame(game => change(PlayerIn(game, race).State));
		}

		/// <summary>Changes the stored game. No rule runs.</summary>
		public RuleGame EditGame(Action<GaiaProjectGame> change)
		{
			var game = Game;
			change(game);
			_store.Put(game);
			return this;
		}

		/// <summary>
		/// Puts a structure on a planet, replacing the player's own structure there, and keeps what the engine derives from
		/// it consistent: the counts of deployed buildings, the known planet types, the colonized sectors and the incomes.
		/// </summary>
		public RuleGame PlaceBuilding(Race race, string hexId, BuildingType type)
		{
			return EditGame(game =>
			{
				var player = PlayerIn(game, race);
				var hex = HexIn(game, hexId);
				if (!hex.PlanetType.HasValue)
				{
					throw new ArgumentException($"Hex {hexId} is empty space", nameof(hexId));
				}
				if (hex.Buildings.Any(b => b.PlayerId != player.Id))
				{
					throw new ArgumentException($"Hex {hexId} holds another player's structure", nameof(hexId));
				}
				var previous = hex.Buildings.SingleOrDefault();
				if (previous != null)
				{
					CountBuilding(player.State.Buildings, previous.Type, -1);
					hex.Buildings.Remove(previous);
				}
				else
				{
					new HexColonizedEffect(hex.ActualPlanetType, hex.SectorId) { PlayerId = player.Id }.ApplyTo(game);
				}
				hex.Buildings.Add(Building.Factory.Create(type, player, hex.Id, hex.PlanetType));
				CountBuilding(player.State.Buildings, type, +1);
				new IncomeVariationEffect(IncomeSource.Buildings) { PlayerId = player.Id }.ApplyTo(game);
			});
		}

		/// <summary>Gives a player a technology tile, through the engine's own effect, and updates the incomes it brings.</summary>
		public RuleGame GiveTechnologyTile(Race race, int tileId, bool advanced, StandardTechnologyTileType? covered = null)
		{
			return EditGame(game =>
			{
				var playerId = PlayerIn(game, race).Id;
				new AcquireTechnologyTileEffect(tileId, advanced, covered) { PlayerId = playerId }.ApplyTo(game);
				new IncomeVariationEffect(IncomeSource.StandardTechnologyTile) { PlayerId = playerId }.ApplyTo(game);
			});
		}

		private static void CountBuilding(DeployedBuildings buildings, BuildingType type, int delta)
		{
			switch (type)
			{
				case BuildingType.Mine:
					buildings.Mines += delta;
					break;
				case BuildingType.TradingStation:
					buildings.TradingStations += delta;
					break;
				case BuildingType.ResearchLab:
					buildings.ResearchLabs += delta;
					break;
				case BuildingType.PlanetaryInstitute:
					buildings.PlanetaryInstitute = delta > 0;
					break;
				case BuildingType.AcademyLeft:
					buildings.AcademyLeft = delta > 0;
					break;
				case BuildingType.AcademyRight:
					buildings.AcademyRight = delta > 0;
					break;
				default:
					throw new NotSupportedException($"PlaceBuilding places structures, not a {type}");
			}
		}

		#endregion

		#region Playing and checking

		/// <summary>Plays a move as the race through GameManager.HandleAction; a refusal or an exception fails the test.</summary>
		public HandleActionResult Play(Race race, PlayerAction action)
		{
			var active = ActiveRace;
			if (active != race)
			{
				throw Failure($"{race} is not the active player ({active} is): it cannot play {Describe(action)}");
			}
			return Submit(race.ToString(), Player(race).Id, action);
		}

		/// <summary>
		/// Play for a player named by id, who may have no race yet: the setup's race selection, auction and sector
		/// rotation are played before the races are known.
		/// </summary>
		public HandleActionResult PlayAs(string playerId, PlayerAction action)
		{
			var active = Game.ActivePlayerId;
			if (active != playerId)
			{
				throw Failure($"{playerId} is not the active player ({active} is): it cannot play {Describe(action)}");
			}
			return Submit(playerId, playerId, action);
		}

		private HandleActionResult Submit(string who, string playerId, PlayerAction action)
		{
			action.PlayerId = playerId;
			HandleActionResult result;
			try
			{
				result = _manager.HandleAction(_gameId, action).GetAwaiter().GetResult();
			}
			catch (Exception ex)
			{
				throw Failure($"{who} plays {Describe(action)}: the engine threw {ex.GetType().Name}: {ex.Message}");
			}
			if (!result.Handled)
			{
				throw Failure($"{who} plays {Describe(action)}: the engine refused it: {result.ErrorMessage}");
			}
			_moves.Add($"{who} {Describe(action)}");
			return result;
		}

		/// <summary>
		/// Passes when the engine refuses the active race's move, with a failure or an exception, and the stored game is
		/// unchanged; the refusal's message must contain messageContains when given.
		/// </summary>
		public Refusal Refuses(Race race, PlayerAction action, string? messageContains = null)
		{
			var active = ActiveRace;
			if (active != race)
			{
				throw Failure($"{race} is not the active player ({active} is): a refusal of its move would prove nothing");
			}
			return Attempt(race.ToString(), Player(race).Id, action, messageContains);
		}

		/// <summary>Refuses for a player named by id, who may have no race yet.</summary>
		public Refusal RefusesAs(string playerId, PlayerAction action, string? messageContains = null)
		{
			var active = Game.ActivePlayerId;
			if (active != playerId)
			{
				throw Failure($"{playerId} is not the active player ({active} is): a refusal of its move would prove nothing");
			}
			return Attempt(playerId, playerId, action, messageContains);
		}

		/// <summary>Passes when the engine refuses a move of a race whose turn it is not, leaving the stored game unchanged.</summary>
		public Refusal RefusesOutOfTurn(Race race, PlayerAction action)
		{
			if (ActiveRace == race)
			{
				throw Failure($"{race} is the active player: RefusesOutOfTurn needs a race whose turn it is not");
			}
			return Attempt(race.ToString(), Player(race).Id, action, null);
		}

		/// <summary>RefusesOutOfTurn for a player named by id, who may have no race yet.</summary>
		public Refusal RefusesOutOfTurnAs(string playerId, PlayerAction action)
		{
			if (Game.ActivePlayerId == playerId)
			{
				throw Failure($"{playerId} is the active player: RefusesOutOfTurnAs needs a player whose turn it is not");
			}
			return Attempt(playerId, playerId, action, null);
		}

		private Refusal Attempt(string who, string playerId, PlayerAction action, string? messageContains)
		{
			action.PlayerId = playerId;
			var before = GameDocumentSerializer.ToJson(Game);
			Refusal? refusal;
			try
			{
				var result = _manager.HandleAction(_gameId, action).GetAwaiter().GetResult();
				refusal = result.Handled ? null : new Refusal(true, result.ErrorMessage, null);
			}
			catch (Exception ex)
			{
				refusal = new Refusal(false, ex.Message, ex.GetType());
			}
			if (refusal == null)
			{
				_moves.Add($"{who} {Describe(action)}");
				throw Failure($"{who} {Describe(action)}: the engine accepted the move");
			}
			if (GameDocumentSerializer.ToJson(Game) != before)
			{
				throw Failure($"{who} {Describe(action)}: the engine refused the move (\"{refusal.Message}\") but changed the stored game");
			}
			if (messageContains != null && !refusal.Message.Contains(messageContains, StringComparison.OrdinalIgnoreCase))
			{
				throw Failure($"{who} {Describe(action)}: the engine refused the move with \"{refusal.Message}\", which does not say \"{messageContains}\"");
			}
			return refusal;
		}

		/// <summary>Fails the test unless the actual value is the expected one.</summary>
		public void Expect<T>(string what, T expected, T actual)
		{
			if (!EqualityComparer<T>.Default.Equals(expected, actual))
			{
				throw RuleCheckException.Mismatch(what, expected, actual, _moves);
			}
		}

		#endregion

		#region Reading

		/// <summary>The game as it is stored now, loaded afresh.</summary>
		public GaiaProjectGame Game => _store.GetGame(_gameId).GetAwaiter().GetResult();

		public PlayerInGame Player(Race race) => PlayerIn(Game, race);

		/// <summary>A player by id, for the setup moves made before the races are known.</summary>
		public PlayerInGame PlayerById(string playerId)
		{
			return Game.Players.SingleOrDefault(p => p.Id == playerId)
				?? throw new ArgumentException($"No player has the id {playerId}", nameof(playerId));
		}

		public Hex Hex(string hexId) => HexIn(Game, hexId);

		/// <summary>
		/// The game as the server's rollback rebuilds it at an action (GameManager.GetGameAtAction): the stored moves replayed
		/// from the game's start without validation. Nothing is saved, and the shortcuts' arrangements are not in it.
		/// </summary>
		public GaiaProjectGame GameAtAction(int actionId) => _manager.GetGameAtAction(_gameId, actionId).GetAwaiter().GetResult();

		public Race ActiveRace
		{
			get
			{
				var player = Game.ActivePlayer ?? throw Failure("Nobody is the active player");
				return RaceOf(player);
			}
		}

		/// <summary>Writes the game in GameDocumentSerializer's format, the format FromSnapshot reads.</summary>
		public void SaveSnapshot(string path)
		{
			File.WriteAllText(path, GameDocumentSerializer.ToJson(Game));
		}

		private static PlayerInGame PlayerIn(GaiaProjectGame game, Race race)
		{
			return game.Players.SingleOrDefault(p => p.RaceId == race)
				?? throw new ArgumentException($"No player plays {race}", nameof(race));
		}

		private static Hex HexIn(GaiaProjectGame game, string hexId)
		{
			return game.BoardState.Map.Hexes.SingleOrDefault(h => h.Id == hexId)
				?? throw new ArgumentException($"The map has no hex {hexId}", nameof(hexId));
		}

		private Race RaceOf(PlayerInGame player)
		{
			return player.RaceId ?? throw Failure($"Player {player.Id} has no race yet");
		}

		private static string Describe(PlayerAction action) => $"{action.GetType().Name} ({action})";

		private RuleCheckException Failure(string message) => new(message, _moves);

		#endregion
	}

	/// <summary>
	/// How the engine refused a move: Clean when it answered with a failure (an InvalidActionException), otherwise the
	/// type of the exception that escaped.
	/// </summary>
	public record Refusal(bool Clean, string Message, Type? ExceptionType);
}
