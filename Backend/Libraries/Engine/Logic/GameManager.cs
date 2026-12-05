using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using GaiaProject.Common.Extensions;
using GaiaProject.Common.Utils;
using GaiaProject.Common.Reflection;
using GaiaProject.Core.Logic;
using GaiaProject.Engine.Commands;
using GaiaProject.Engine.DataAccess.Abstractions;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Abstractions;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Logic.Board;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.Catalog;
using GaiaProject.Engine.Logic.Entities;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Logic.Entities.Effects.Gains;
using GaiaProject.Engine.Logic.FederationRules;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Decisions;
using GaiaProject.Engine.Model.Players;
using Microsoft.Extensions.Logging;

namespace GaiaProject.Engine.Logic
{
	public class GameManager
	{
		private readonly ILogger<GameManager> _logger;
		private readonly IProvideGameData _gameDataProvider;
		private readonly UserManager _userManager;

		public GameManager(ILogger<GameManager> logger, IProvideGameData gameDataProvider, UserManager userManager)
		{
			_logger = logger;
			_gameDataProvider = gameDataProvider;
			_userManager = userManager;
		}

		public async Task<GaiaProjectGame[]> GetUserGames(string userId)
		{
			var games = await _gameDataProvider.GetUserGames(userId, true);
			return games;
		}

		public async Task<GaiaProjectGame[]> GetUserFinishedGames(string userId)
		{
			var games = await _gameDataProvider.GetUserGames(userId, false);
			return games.Where(g => g.Ended.HasValue).ToArray();
		}

		public async Task<(GaiaProjectGame[] games, bool hasMore)> GetAllGames(bool active, int page, int pageSize)
		{
			var games = await _gameDataProvider.GetAllGames(active, page, pageSize);
			var totalCount = await _gameDataProvider.CountAllGames(active);
			var nFetched = page * pageSize + games.Length;
			var hasMore = nFetched < totalCount;
			return (games, hasMore);
		}

		public async Task<GaiaProjectGame> GetGame(string id)
		{
			var game = await _gameDataProvider.GetGame(id);
			return game;
		}

		public async Task<GaiaProjectGame> GetGameBySlug(string slug)
		{
			var game = await _gameDataProvider.GetGameBySlug(slug);
			return game;
		}

		public async Task<GaiaProjectGame> GetGameAtAction(string id, int actionId, bool persist = false)
		{
			var currentState = await _gameDataProvider.GetGame(id);
			if (currentState.Ended.HasValue)
			{
				throw new Exception("You can only backtrack active games");
			}

			var currentActionId = 0;
			try
			{
				var initialState = await _gameDataProvider.GetInitialGameState(id);
				var ret = new GaiaProjectGame
				{
					Id = currentState.Id,
					Name = currentState.Name,
					Slug = currentState.Slug,
					CreatedBy = currentState.CreatedBy,
					Created = currentState.Created,
					Ended = null,
					Options = currentState.Options,
					CurrentPhaseId = GamePhase.Setup,
					BoardState = initialState.BoardState,
					Players = initialState.Players,
					Setup = initialState.Setup
				};

				var actions = currentState.Actions
					.Where(a => a.Id <= actionId)
					.OrderBy(a => a.Id)
					.ToList();
				foreach (var action in actions)
				{
					currentActionId = action.Id;
					ret = HandleAction(ret, action, false);
				}

				var nextAction = currentState.Actions.FirstOrDefault(a => a.Id == actionId + 1);
				// If the player has then passed
				if (nextAction?.Type == ActionType.PassTurn ||
					// Or if the next action is a conversion before passing the turn
					(nextAction?.Type == ActionType.Conversions && currentState.Actions.FirstOrDefault(a => a.Id == actionId + 2)?.PlayerId != nextAction!.PlayerId))
				{
					ret = HandleAction(ret, nextAction, false);
				}

				ret = PlayAutoma(ret);
				if (persist)
				{
					await _gameDataProvider.SaveGame(ret);
				}
				return ret;
			}
			catch (Exception ex)
			{
				this._logger.LogError(ex, "Error trying to rollback game {Id} to action {ActionId}", id, actionId);
				throw;
			}
		}

		/// <summary>Judges a federation selection for the player without changing or saving anything.</summary>
		public async Task<(bool valid, string errorMessage)> CheckFederation(string gameId, string playerId, IEnumerable<string> selectedBuildings, IEnumerable<string> selectedSatellites)
		{
			var game = await GetGame(gameId);
			if (game.Ended.HasValue)
			{
				return (false, "The game is over.");
			}
			if (game.CurrentPhaseId != GamePhase.Rounds)
			{
				return (false, "The game is still in its setup.");
			}
			if (game.ActivePlayerId != playerId)
			{
				return (false, "You are not the active player.");
			}
			var judgement = new FederationFinder(game, playerId).Judge(selectedBuildings, selectedSatellites);
			return (judgement.IsLegal, judgement.Error);
		}

		private async Task<GaiaProjectGame> LoadGame(string id)
		{
			var game = await GetGame(id);
			if (!IsGameActive(game))
			{
				throw new Exception($"Game with id {id} is not active anymore.");
			}
			return game;
		}

		private (bool valid, string errorMessage) ValidateCreateGameCommand(CreateGameCommand command)
		{
			var valid = true;
			string errorMessage = null;
			var playerNo = command.PlayerIds?.Length ?? 0;
			var automa = command.Options?.Automa;
			if (playerNo == 0 && automa == null)
			{
				valid = false;
				errorMessage = "A game needs at least one other player, or the Automa.";
			}
			if (playerNo > 3)
			{
				valid = false;
				errorMessage = "You can only play Gaia Project with at most 3 other players.";
			}
			if (automa != null)
			{
				if (playerNo > 0)
				{
					valid = false;
					errorMessage = "The Automa only plays solo games.";
				}
				else if (automa.Faction.HasValue && !AutomaFactions.Plays(automa.Faction.Value))
				{
					valid = false;
					errorMessage = "The Automa can only play Terrans, Geodens, Hadsch Hallas, Xenos, Itars, Taklons or Firaks.";
				}
				else if (!Enum.IsDefined(automa.Difficulty))
				{
					valid = false;
					errorMessage = "Unknown Automa difficulty.";
				}
			}
			if (command.Options != null && !Enum.IsDefined(command.Options.Expansion))
			{
				valid = false;
				errorMessage = "Unknown expansion.";
			}
			// Only the boards for the solo game and for 2 players exist so far
			if (command.Options?.Expansion == Expansion.LostFleet && playerNo is 2 or 3)
			{
				valid = false;
				errorMessage = "The Lost Fleet is playable solo or with 2 players for now.";
			}
			// The engine's own reason comes first; a dictated setup is judged only on a command otherwise legal
			if (valid)
			{
				errorMessage = DictatedSetupValidator.Validate(command);
				valid = errorMessage == null;
			}
			return (valid, errorMessage);
		}

		public async Task<GaiaProjectGame> CreateGame(CreateGameCommand command, string createdBy)
		{
			var (valid, errorMessage) = ValidateCreateGameCommand(command);
			if (!valid)
			{
				throw new Exception($"Could not create a new game. Error: {errorMessage}");
			}

			var index = 0;
			var creatorUsername = await _userManager.GetUsername(createdBy);
			var players = new List<PlayerInGame>
			{
				new PlayerInGame
				{
					Id = createdBy,
					IsWinner = false,
					Username = creatorUsername,
					InitialOrder = ++index,
					Actions = new ActionState(),
					State = null
				}
			};
			var solo = command.Options.Automa;
			var dictatedFactions = command.Setup?.Factions;
			foreach (var id in command.PlayerIds ?? Array.Empty<string>())
			{
				var username = await _userManager.GetUsername(id);
				var playerInGame = new PlayerInGame
				{
					Id = id,
					IsWinner = false,
					Username = username,
					InitialOrder = ++index,
					Actions = new ActionState(),
					State = null
				};
				players.Add(playerInGame);
			}

			if (solo != null)
			{
				command.Options.Auction = false;
				var personFaction = dictatedFactions?[0];
				var faction = solo.Faction ?? DrawAutomaFaction(personFaction);
				players.Add(new PlayerInGame
				{
					Id = PlayerInGame.AutomaId,
					IsWinner = false,
					Username = PlayerInGame.AutomaId,
					InitialOrder = ++index,
					RaceId = faction,
					State = Factory.InitialAutomaState(faction, solo.Difficulty, command.Options.Expansion),
					Automa = AutomaDecks.Deal(solo.Difficulty, new Random(ThreadSafeRandom.ThisThreadsRandom.Next())),
					Actions = new ActionState()
				});
				if (personFaction.HasValue)
				{
					players[0].RaceId = personFaction;
				}
				else if (command.Options.FactionSelectionMode == RaceSelectionMode.Random)
				{
					var automaColor = RaceUtils.GetColor(faction);
					var candidates = GameCatalog.Factions(command.Options.Expansion).Where(r => RaceUtils.GetColor(r) != automaColor).ToList();
					players[0].RaceId = candidates[ThreadSafeRandom.ThisThreadsRandom.Next(candidates.Count)];
				}
			}
			else
			{
				// Dictated factions go by seat, so they are given before the turn order is shuffled
				for (var seat = 0; seat < (dictatedFactions?.Length ?? 0); seat++)
				{
					players[seat].RaceId = dictatedFactions[seat];
				}
				if (command.Options.TurnOrderSelectionMode == TurnOrderSelectionMode.Random)
				{
					RandomizePlayersOrder(players);
				}
				if (command.Options.FactionSelectionMode == RaceSelectionMode.Random && !command.Options.Auction && dictatedFactions == null)
				{
					players = RandomizeRaces(players, command.Options.Expansion);
				}
			}

			var boardRandomizer = new BoardRandomizer(players.Select(p => p.Id).ToArray(), command.Options, command.Setup);
			boardRandomizer.Randomize();
			var newGame = new GaiaProjectGame
			{
				Id = null,
				Name = command.Options.GameName,
				CreatedBy = createdBy,
				Created = DateTime.Now,
				CurrentPhaseId = GamePhase.Setup,
				BoardState = boardRandomizer.Board,
				Players = players.ToList(),
				Setup = Factory.InitialSetupPhase(players.First().Id, players, command.Options),
				Options = command.Options,
				GameLogs = new List<GameLog>()
			};
			newGame.LogSystemMessage(newGame.Setup.SubPhase.ToDescription(), true);

			var i = 0;
			foreach (var player in newGame.Players)
			{
				if (!player.RaceId.HasValue || player.IsAutoma)
				{
					continue;
				}
				player.State = Factory.InitialPlayerState(player.RaceId.Value, ++i, command.Options.StartingVPs, expansion: command.Options.Expansion);
			}
			// Factions drawn or dictated are known now; chosen or auctioned ones are assigned when the last is (LF p.8)
			TerraformingBoard.Assign(newGame);
			await _gameDataProvider.CreateGame(newGame);
			// A person dealt Ivits does not place first: the Automa may be the first to act
			var played = PlayAutoma(newGame);
			if (!ReferenceEquals(played, newGame))
			{
				await _gameDataProvider.SaveGame(played);
			}
			return played;
		}

		/// <summary>Any of the Automa's factions, or with the person's faction dictated, one of another colour than theirs.</summary>
		private static Race DrawAutomaFaction(Race? personFaction)
		{
			var candidates = AutomaFactions.All
				.Where(f => !personFaction.HasValue || RaceUtils.GetColor(f.Race) != RaceUtils.GetColor(personFaction.Value))
				.ToList();
			return candidates[ThreadSafeRandom.ThisThreadsRandom.Next(candidates.Count)].Race;
		}

		private void RandomizePlayersOrder(List<PlayerInGame> players)
		{
			var index = 0;
			players.Shuffle();
			players.ForEach(p => p.InitialOrder = ++index);
		}

		private List<PlayerInGame> RandomizeRaces(List<PlayerInGame> players, Expansion expansion)
		{
			return players
				.Zip(RaceUtils.RandomizeRaces(players.Count, expansion), (player, race) =>
				{
					player.RaceId = race;
					return player;
				})
				.ToList();
		}

		public async Task DeleteGame(string id)
		{
			var game = await GetGame(id);
			if (game.Ended.HasValue)
			{
				throw new Exception("You can only delete active games");
			}
			await _gameDataProvider.DeleteGame(id);
		}

		public async Task<HandleActionResult> HandleAction(string gameId, PlayerAction action)
		{
			var game = await LoadGame(gameId);
			try
			{
				var newState = HandleAction(game, action);
				// An AutomaTurnException is not a refused move: nothing is saved and the request fails
				newState = PlayAutoma(newState);
				await _gameDataProvider.SaveGame(newState);
				return HandleActionResult.Ok(newState);
			}
			catch (InvalidActionException ex)
			{
				return HandleActionResult.Failure(ex.Message);
			}
		}

		private GaiaProjectGame HandleAction(GaiaProjectGame game, PlayerAction action, bool doValidation = true)
		{
			try
			{
				// Generic validation
				if (game.ActivePlayerId != action.PlayerId)
				{
					throw new InvalidActionException("You are not the active player");
				}
				if (action.Type.HasAttributeOfType<RaceActionAttribute>())
				{
					var attr = action.Type.GetAttributeOfType<RaceActionAttribute>();
					var player = game.GetPlayer(action.PlayerId);
					if (attr.Race != player.RaceId)
					{
						throw new InvalidActionException($"You cannot take action {action.Type} as it is reserved for race {attr.Race}");
					}
				}

				if (doValidation)
				{
					CheckTheTurnAllowsTheAction(game, action);
				}

				HydrateActionId(action, game);
				var handler = GetActionHandler(action);
				handler.ToggleActionValidation(doValidation);
				var effects = handler.Handle(game, action);
				// Itars pick tiles in GaiaDecisions subphase, and they must not decide whether to pass or convert
				if (game.CurrentPhaseId == GamePhase.Rounds && game.Rounds.SubPhase != RoundSubPhase.Actions)
				{
					effects.RemoveAll(eff =>
						(eff as PendingDecisionEffect)?.Decision?.Type == PendingDecisionType.PerformConversionOrPassTurn);
				}
				var effectsApplier = new ActionEffectsApplier();
				var newState = effectsApplier.ApplyActionEffects(action, game, effects);
				// The mine a spaceship's piece gave comes when the player would be left with the end of the turn, whatever
				// decisions lay between: one rule for every move, replay and Automa turn
				GrantedMines.BecomeDue(newState, action.PlayerId);
				PerformUpkeep(newState, action.Id);
				newState.Actions.Add(action);
				return newState;
			}
			catch (Exception ex)
			{
				this._logger.LogError(ex, "Error trying to execute action {ActionId} in game {Id}", action.Id, game.Id);
				throw;
			}
		}

		/// <summary>
		/// A turn is a single action, with free actions before or after it (RB p.10, p.16). Once the turn's action is taken,
		/// only free actions and ending the turn are accepted; while an action waits for the mine (or Gaia project) it calls
		/// for, such as a terraforming power or Q.I.C. action or a booster's action (RB p.23), only that move and free actions
		/// are. The choice of a tinkering tile comes before any other move; decisions other than that and ending the turn are
		/// judged by their own handlers.
		/// </summary>
		private static void CheckTheTurnAllowsTheAction(GaiaProjectGame game, PlayerAction action)
		{
			if (game.CurrentPhaseId != GamePhase.Rounds)
			{
				return;
			}

			var actions = game.GetPlayer(action.PlayerId).Actions;
			var isFree = action.Type.HasAttributeOfType<FreeActionAttribute>();
			var decision = actions.PendingDecision;
			if (decision != null)
			{
				// The tinkering tile opens the Tinkeroids' round (LF p.13): no other move of theirs comes before it
				if (decision.Type == PendingDecisionType.ChooseTinkeringTile && action.Type != ActionType.ChooseTinkeringTile)
				{
					throw new InvalidActionException("You must first choose your tinkering tile");
				}
				if (decision.Type == PendingDecisionType.PerformConversionOrPassTurn && !isFree)
				{
					throw new InvalidActionException("You have already taken this turn's action: only free actions and ending the turn are left");
				}
				return;
			}

			var mandatory = actions.PossibleActions;
			if (mandatory.Any() && !mandatory.Contains(action.Type) && action.Type != ActionType.Conversions)
			{
				// Only the mine a spaceship's piece gave leaves the end of the turn among the moves (GrantedMines.BecomeDue), so
				// PassTurn here is read as "a given mine is due", as in GrantedMines.IsDue: a later forced move list that includes
				// PassTurn must revisit both
				if (mandatory.Contains(ActionType.PassTurn))
				{
					throw new InvalidActionException("Your action gives you a mine: build it or end your turn, with only free actions besides");
				}
				var what = mandatory.Contains(ActionType.UpgradeExistingStructure)
					? "make the upgrade"
					: mandatory.Contains(ActionType.ExploreSpaceship)
						? "build the mine, start the Gaia project or explore the spaceship"
						: mandatory.Contains(ActionType.StartGaiaProject)
							? mandatory.Contains(ActionType.ColonizePlanet) ? "build the mine or start the Gaia project" : "start the Gaia project"
							: "build the mine";
				throw new InvalidActionException($"Your action is not over: you must {what} it calls for, with only free actions besides");
			}
		}

		/// <summary>
		/// Plays the Automa for as long as it is the active player. Called once per request, never per stored action:
		/// the Automa's actions are stored, and a replay applies them as it applies the person's.
		/// </summary>
		private GaiaProjectGame PlayAutoma(GaiaProjectGame game)
		{
			const int maxActions = 200;
			var current = game;
			try
			{
				var applied = 0;
				while (current.Ended == null && current.ActivePlayer?.IsAutoma == true)
				{
					if (++applied > maxActions)
					{
						throw new InvalidOperationException($"The Automa took more than {maxActions} actions in a row.");
					}
					PlayerAction action = current.CurrentPhaseId == GamePhase.Setup
						? new AutomaSetupAction()
						: new AutomaTurnAction();
					action.PlayerId = PlayerInGame.AutomaId;
					action.PlayerUsername = PlayerInGame.AutomaId;
					current = HandleAction(current, action);
				}
				return current;
			}
			catch (Exception ex)
			{
				var failure = new AutomaTurnException(current, ex);
				_logger.LogError(ex, "{Failure}", failure.Message);
				throw failure;
			}
		}

		private static void HydrateActionId(PlayerAction action, GaiaProjectGame game)
		{
			var actionId = game.Actions.Select(a => a.Id).DefaultIfEmpty(0).Max() + 1;
			action.Id = actionId;
		}

		private IHandleAction GetActionHandler(PlayerAction action)
		{
			var handlerType = GetHandlerType(action);
			var handler = Activator.CreateInstance(handlerType);
			return handler as IHandleAction;
		}

		private Type GetHandlerType(PlayerAction action)
		{
			var actionType = action.GetType();
			var assembly = GetType().Assembly;
			var handlerTypes = assembly
				.GetTypes()
				.Where(t =>
					(t.BaseType?.IsGenericType ?? false)
					&& typeof(ActionHandlerBase<>).IsAssignableFrom(t.BaseType.GetGenericTypeDefinition())
				);
			var handlerType = handlerTypes.FirstOrDefault(t =>
				t.BaseType.GenericTypeArguments.Length == 1
				&& t.BaseType.GenericTypeArguments[0] == actionType
			);
			return handlerType;
		}

		/// <summary>
		/// Moves the round on after the action with the given id. Income, the Gaia phase and final scoring record their
		/// events on the phase's log; the end of a round records the reset of the action spaces on the action.
		/// </summary>
		private void PerformUpkeep(GaiaProjectGame game, int actionId)
		{
			if (game.CurrentPhaseId == GamePhase.Setup)
			{
				UpdateFinalScorings(game);
				return;
			}

			var roundsPhase = game.Rounds;
			var currentRound = roundsPhase.CurrentRound;
			Debug.Assert(roundsPhase != null, nameof(roundsPhase) + " != null");

			void GotoActions()
			{
				game.LogSystemMessage("Action Phase", true);
				roundsPhase.SubPhase = RoundSubPhase.Actions;
				game.Players.OrderBy(p => p.TurnOrder).First().Actions.MustTakeMainAction();
				// Player logs generated in the upkeep will be grouped by their own turn
				++game.CurrentTurn;
			}

			// LF p.13: at the start of each round the Tinkeroids choose a tinkering tile of that round. The choice waits for
			// every decision of Income and the Gaia phase (call 1), and is only for a player who holds tiles (call 3). The last
			// tile of a group leaves nothing to choose, so it is placed for them (call 2)
			void GotoTinkeringOrActions()
			{
				var nChoices = 0;
				game.Players.OrderBy(p => p.TurnOrder).ToList().ForEach(p =>
				{
					var tiles = TinkeringTiles.Choosable(p, currentRound);
					if (tiles.Count == 0)
					{
						return;
					}
					if (tiles.Count == 1)
					{
						var tile = tiles.Single();
						new TinkeringTileChosenEffect(tile) { PlayerId = p.Id }.ApplyTo(game);
						var group = currentRound <= 3 ? "1-3" : "4-6";
						game.LogPlayerMessage(p, $"places the tinkering tile {TinkeringTiles.Name(tile)}, the last of rounds {group}");
						return;
					}
					p.Actions.MustTakeDecision(new ChooseTinkeringTileDecision { Round = currentRound, Tiles = tiles }.ForPlayer(p.Id));
					++nChoices;
				});
				if (nChoices > 0)
				{
					roundsPhase.SubPhase = RoundSubPhase.TinkeringTileChoice;
					return;
				}
				GotoActions();
			}

			switch (roundsPhase.SubPhase)
			{
				default:
					throw new ArgumentOutOfRangeException($"Subphase {roundsPhase.SubPhase} not handled.");
				case RoundSubPhase.Income:
					{
						game.LogSystemMessage("Income Phase", true);
						var nDecisions = 0;
						game.Players.OrderBy(p => p.TurnOrder).ToList().ForEach(p =>
						{
							p.Actions.ResetForNewRound();
							// The Automa has no wallet: it takes no income
							if (p.IsAutoma)
							{
								return;
							}

							var resourceIncomes = p.State.Incomes.OfType<ResourceIncome>();
							var resources = resourceIncomes.Aggregate(new Resources(), (acc, income) =>
							{
								acc.Credits += income.Credits;
								acc.Ores += income.Ores;
								acc.Knowledge += income.Knowledge;
								acc.Qic += income.Qic;
								return acc;
							});
							ApplyIncome(game, new ResourcesGain(resources) { PlayerId = p.Id });
							// The VP side of the adjusted Economy tile (LF p.6): its VP come with the resources, before any power
							// income and whether or not the player must order those
							var points = p.State.Incomes.OfType<PointsIncome>().Sum(income => income.Points);
							if (points > 0)
							{
								ApplyIncome(game, new PointsGain(points, "Income") { PlayerId = p.Id });
							}
							// The artifact's new tokens of area III (LF p.15) come with the resources too: they are not charged and
							// change no charge, so they are never part of the order of the power incomes
							var areaThreeTokens = p.State.Incomes.OfType<AreaThreePowerTokenIncome>().Sum(income => income.PowerTokens);
							if (areaThreeTokens > 0)
							{
								ApplyIncome(game, new AreaThreePowerTokensGain(areaThreeTokens) { PlayerId = p.Id });
							}
							var powerIncomes = p.State.Incomes.OfType<PowerIncome>().ToList();
							var powerTokenIncomes = p.State.Incomes.OfType<PowerTokenIncome>().ToList();
							var mustDecideOrder = powerIncomes.Any() && powerTokenIncomes.Any();
							if (mustDecideOrder)
							{
								var decision = SortIncomesDecision
									.FromIncomes(powerIncomes, powerTokenIncomes)
									.ForPlayer(p.Id);
								p.Actions.MustTakeDecision(decision);
								++nDecisions;
							}
							else
							{
								if (powerIncomes.Any())
								{
									var power = powerIncomes.Aggregate(0, (acc, income) => acc + income.Power);
									ApplyIncome(game, new PowerGain(power) { PlayerId = p.Id });
								}

								if (powerTokenIncomes.Any())
								{
									var powerTokens = powerTokenIncomes.Aggregate(0, (acc, income) => acc + income.PowerTokens);
									ApplyIncome(game, new ResourcesGain(new Resources { PowerTokens = powerTokens }) { PlayerId = p.Id });
								}
							}
						});

						if (nDecisions == 0)
						{
							roundsPhase.SubPhase = RoundSubPhase.Gaia;
							PerformUpkeep(game, actionId);
						}
						else
						{
							roundsPhase.SubPhase = RoundSubPhase.IncomeDecisions;
						}
						return;
					}
				case RoundSubPhase.IncomeDecisions:
					{
						if (game.PendingDecisions.Any())
						{
							return;
						}
						roundsPhase.SubPhase = RoundSubPhase.Gaia;
						PerformUpkeep(game, actionId);
						return;
					}
				case RoundSubPhase.Gaia:
					{
						if (currentRound == 1)
						{
							GotoTinkeringOrActions();
							return;
						}

						game.LogSystemMessage("Gaia Phase", true);
						// Turn transdim planets to Gaia planets
						game.BoardState.Map.Hexes
							.WithGaiaformer()
							.Gaiaformed(false)
							.ToList()
							.ForEach(h =>
							{
								h.WasGaiaformed = true;
								game.RecordEvent(null, new MoveEvent { Kind = MoveEventKind.PlanetTurnedGaia, PlayerId = h.Buildings.First().PlayerId, HexId = h.Id });
								game.LogSystemMessage(
									$"Transdim planet in hex {h.Index} ({h.TileWords()}) becomes a Gaia planet");
							});

						// Return power from Gaia Area
						var nDecisions = 0;
						void ReturnFromGaiaArea(PlayerInGame p)
						{
							if (p.RaceId == Race.BalTaks)
							{
								var gaiaformersInGaiaArea = p.State.Gaiaformers
									.Where(gf => gf.SpentInGaiaArea)
									.ToList();
								gaiaformersInGaiaArea.ForEach(gf =>
								{
									gf.SpentInGaiaArea = false;
									gf.Available = true;
								});
								if (gaiaformersInGaiaArea.Any())
								{
									game.RecordEvent(null, new MoveEvent
									{
										Kind = MoveEventKind.GaiaformersMoved,
										PlayerId = p.Id,
										Amount = gaiaformersInGaiaArea.Count,
										From = PowerPools.BrainstoneLocation.GaiaArea,
									});
									game.LogPlayerMessage(p, $"returns {gaiaformersInGaiaArea.Count} gaiaformers from Gaia Area");
								}
							}

							var powerPools = p.State.Resources.Power;
							if (powerPools.GaiaArea == 0)
							{
								return;
							}

							var powerInGaiaArea = powerPools.GaiaArea;
							var hasBuiltPlanetaryInstitute = p.State.Buildings.PlanetaryInstitute;
							if (p.RaceId == Race.Terrans)
							{
								powerPools.Bowl2 += powerInGaiaArea;
								powerPools.GaiaArea = 0;
								RecordPowerReturned(game, p, powerInGaiaArea, PowerPools.BrainstoneLocation.Bowl2);
								game.LogPowerReturnsInGaiaPhase(p, powerInGaiaArea, false);

								if (hasBuiltPlanetaryInstitute)
								{
									var decision = new TerransDecideIncomeDecision(powerInGaiaArea).ForPlayer(p.Id);
									p.Actions.MustTakeDecision(decision);
									++nDecisions;
								}
								return;
							}

							powerPools.Bowl1 += powerInGaiaArea;
							powerPools.GaiaArea = 0;
							var hasMovedBrainstone = false;
							if (p.RaceId == Race.Taklons && powerPools.Brainstone == PowerPools.BrainstoneLocation.GaiaArea)
							{
								powerPools.Brainstone = PowerPools.BrainstoneLocation.Bowl1;
								hasMovedBrainstone = true;
							}
							RecordPowerReturned(game, p, powerInGaiaArea, PowerPools.BrainstoneLocation.Bowl1);
							game.LogPowerReturnsInGaiaPhase(p, powerInGaiaArea, hasMovedBrainstone);
						}

						// FAQ "During the Gaia phase, in what order": the Itars use their planetary institute before any token
						// leaves a Gaia area. Each tile they take runs this phase again, which asks them again while they can
						// afford one; once they decline or cannot, the tokens move
						// The Automa has no Gaia area and no gaiaformers
						var players = game.Players.Where(p => !p.IsAutoma).OrderBy(p => p.TurnOrder).ToList();
						players
							.Where(p => p.RaceId == Race.Itars
								&& p.State.Buildings.PlanetaryInstitute
								&& p.State.Resources.Power.GaiaArea >= 4)
							.ToList()
							.ForEach(p =>
							{
								p.Actions.MustTakeDecision(new ItarsBurnPowerForTechnologyTileDecision().ForPlayer(p.Id));
								++nDecisions;
							});
						if (nDecisions > 0)
						{
							roundsPhase.SubPhase = RoundSubPhase.IncomeDecisions;
							return;
						}

						players.ForEach(p =>
						{
							var before = p.State.Clone();
							ReturnFromGaiaArea(p);
							MoveEventDiff.Between(p.Id, before, p.State, null).ForEach(evt => game.RecordEvent(null, evt));
						});

						if (nDecisions == 0)
						{
							GotoTinkeringOrActions();
						}
						else
						{
							roundsPhase.SubPhase = RoundSubPhase.IncomeDecisions;
						}
						return;
					}
				case RoundSubPhase.GaiaDecisions:
					{
						if (game.PendingDecisions.Any())
						{
							return;
						}
						GotoTinkeringOrActions();
						return;
					}
				case RoundSubPhase.TinkeringTileChoice:
					{
						if (game.PendingDecisions.Any())
						{
							return;
						}
						GotoActions();
						return;
					}
				case RoundSubPhase.Actions:
					{
						UpdateFinalScorings(game);
						if (!game.Players.All(p => p.Actions.HasPassed))
						{
							return;
						}

						// LF p.13: "At the end of the round, remove that tile from play", the last round's too
						game.Players.ForEach(p => p.State.CurrentTinkeringTile = null);

						if (currentRound == 6)
						{
							PerformFinalScoring(game);
							return;
						}

						game.Players.ForEach(p =>
						{
							// Untap all technology tiles
							p.State.StandardTechnologyTiles.ForEach(st => st.Used = false);
							p.State.AdvancedTechnologyTiles.ForEach(at => at.Used = false);

							var newTurnOrder = currentRound == 0
								? p.InitialOrder
								: p.State.NextRoundTurnOrder ?? throw new Exception(
									$"Next round order for player {p.Username} should be determined during upkeep.");
							p.State.CurrentRoundTurnOrder = newTurnOrder;
							p.State.NextRoundTurnOrder = null;
						});

						// Untap all special actions; round 0 is the setup's end, when no space was used
						if (currentRound > 0)
						{
							game.RecordEvent(actionId, new MoveEvent { Kind = MoveEventKind.ActionSpacesReset });
						}
						foreach (var powerAction in game.BoardState.ResearchBoard.PowerActions)
						{
							powerAction.IsAvailable = true;
						}
						foreach (var qicAction in game.BoardState.ResearchBoard.QicActions)
						{
							qicAction.IsAvailable = true;
						}
						// LF p.12: the action tokens leave the spaceships too
						foreach (var ship in game.BoardState.LostFleet?.Ships ?? new List<ShipState>())
						{
							ship.UsedActions.Clear();
						}

						++roundsPhase.CurrentRound;
						roundsPhase.SubPhase = RoundSubPhase.Income;
						PerformUpkeep(game, actionId);
						return;
					}
			}
		}

		// The running display ranks the players as the end does, without the neutral player
		private void UpdateFinalScorings(GaiaProjectGame game)
		{
			void ProcessFinalScoring(FinalScoringState finalScoring)
			{
				var counts = game.Players
					.Select(p => (p.Id, p.State != null ? PointUtils.CountElements(finalScoring.Id, p, game) : 0))
					.ToList();
				finalScoring.Players = PointUtils.Rank(finalScoring.Id, counts);
			}

			ProcessFinalScoring(game.BoardState.ScoringBoard.FinalScoring1);
			ProcessFinalScoring(game.BoardState.ScoringBoard.FinalScoring2);
		}

		// Income is the phase's own: its events go on the phase's log
		private static void ApplyIncome(GaiaProjectGame game, Gain income)
		{
			income.ApplyTo(game, new NullAction { PlayerId = income.PlayerId });
		}

		private static void RecordPowerReturned(GaiaProjectGame game, PlayerInGame player, int amount, PowerPools.BrainstoneLocation to)
		{
			game.RecordEvent(null, new MoveEvent
			{
				Kind = MoveEventKind.PowerMoved,
				PlayerId = player.Id,
				Amount = amount,
				From = PowerPools.BrainstoneLocation.GaiaArea,
				To = to,
			});
		}

		private void PerformFinalScoring(GaiaProjectGame game)
		{
			game.LogSystemMessage("Final Scoring", true);

			// Each step is one card, written before it scores; its message is also the source of the points it gives.
			// The step adds its rows; the events, the burns as well, go on the card, never on the title.
			void ScoringStep(string message, Action<GameLog> score)
			{
				var card = game.LogSystemCard(message);
				var before = game.Players.ToDictionary(p => p.Id, p => p.State.Clone());
				score(card);
				game.Players.OrderBy(p => p.TurnOrder).ToList().ForEach(p =>
					MoveEventDiff.Between(p.Id, before[p.Id], p.State, message).ForEach(evt => AddCardEvent(card, evt)));
			}

			var (firstScoringPlayers, secondScoringPlayers) = PointUtils.ProcessFinalScorings(game);
			// Every scored entity by place, the neutral player included (after the players it ties with)
			void ScoreObjective(GameLog card, FinalScoringTileType type, List<FinalScoringState.PlayerState> scoringPlayers)
			{
				var places = PointUtils.PlacesByCount(scoringPlayers.Select(ps => ps.Count).ToList());
				scoringPlayers
					.Select((ps, i) => (Scored: ps, Place: places[i], Player: ps.PlayerId == PointUtils.GhostPlayer ? null : game.GetPlayer(ps.PlayerId)))
					.OrderBy(o => o.Place)
					.ThenBy(o => o.Player?.TurnOrder ?? int.MaxValue)
					.ToList()
					.ForEach(o =>
					{
						if (o.Player != null)
						{
							o.Player.State.Points += o.Scored.Points;
						}
						card.SubLogs.Add(CardRow(o.Player, $"{o.Scored.Count} {ObjectiveNoun(type, o.Scored.Count)}", o.Scored.Points, o.Place));
					});
			}
			var scoringBoard = game.BoardState.ScoringBoard;
			ScoringStep($"Objective 1: {scoringBoard.FinalScoring1.Id.ToDescription()}", card => ScoreObjective(card, scoringBoard.FinalScoring1.Id, firstScoringPlayers));
			ScoringStep($"Objective 2: {scoringBoard.FinalScoring2.Id.ToDescription()}", card => ScoreObjective(card, scoringBoard.FinalScoring2.Id, secondScoringPlayers));

			const int threshold = 2;
			const int pointsPerStep = 4;
			const int creditsPerPoint = 3;
			ScoringStep("Technology Tracks", card => game.Players.OrderBy(p => p.TurnOrder).ToList().ForEach(p =>
			{
				var nStepsAbove2 = p.State.ResearchAdvancements
					.Select(adv => Math.Max(0, adv.Steps - threshold))
					.Sum();
				var points = nStepsAbove2 * pointsPerStep;
				p.State.Points += points;
				card.SubLogs.Add(CardRow(p, $"{nStepsAbove2} {(nStepsAbove2 == 1 ? "step" : "steps")} above level 2", points));
			}));

			// The Automa has no resources to score
			ScoringStep("Remaining resources", card => game.Players.Where(p => !p.IsAutoma).OrderBy(p => p.TurnOrder).ToList().ForEach(p =>
			{
				var resources = p.State.Resources;
				var powerPools = resources.Power;
				var burned = 0;
				while (powerPools.Bowl2 >= 2)
				{
					powerPools.Bowl2 -= 2;
					powerPools.Bowl3 += 1;
					burned++;
				}
				// The same events as a burn in a conversion: as many tokens step up to bowl 3 as leave the board
				if (burned > 0)
				{
					AddCardEvent(card, new MoveEvent { Kind = MoveEventKind.PowerMoved, PlayerId = p.Id, Amount = burned, From = PowerPools.BrainstoneLocation.Bowl2, To = PowerPools.BrainstoneLocation.Bowl3, Source = "burn" });
					AddCardEvent(card, new MoveEvent { Kind = MoveEventKind.PowerMoved, PlayerId = p.Id, Amount = burned, From = PowerPools.BrainstoneLocation.Bowl2, To = PowerPools.BrainstoneLocation.Removed, Source = "burn" });
				}
				// If, after burning, brainstone is in Bowl2 with another power, move it to bowl 3
				if (p.RaceId == Race.Taklons && powerPools.Brainstone == PowerPools.BrainstoneLocation.Bowl2 && powerPools.Bowl2 == 1)
				{
					powerPools.Bowl3 += 3;
				}

				var leftOverCredits = resources.Credits + resources.Ores + resources.Knowledge + resources.Qic +
									  powerPools.Bowl3;
				var points = (int)Math.Floor((double)leftOverCredits / creditsPerPoint);
				p.State.Points += points;
				card.SubLogs.Add(CardRow(p, "leftover resources", points));
			}));

			// Only when the game had an auction and someone paid for it
			var payers = game.Options.Auction
				? game.Players.Where(p => !p.IsAutoma && p.State.AuctionPoints > 0).OrderBy(p => p.TurnOrder).ToList()
				: new List<PlayerInGame>();
			if (payers.Count > 0)
			{
				ScoringStep("Auction costs", card => payers.ForEach(p =>
				{
					var auctionPoints = p.State.AuctionPoints.Value;
					p.State.Points -= auctionPoints;
					card.SubLogs.Add(CardRow(p, "paid in the auction", -auctionPoints));
				}));
			}

			PointUtils.CalculatePlayersPlacement(game.Players);
			game.Ended = DateTime.Now;
		}

		private static void AddCardEvent(GameLog card, MoveEvent evt)
		{
			(card.Events ??= new List<MoveEvent>()).Add(evt);
		}

		// A final scoring row; the neutral player (no player) has no id and no race
		private static GameLog CardRow(PlayerInGame player, string message, int points, int? place = null)
		{
			return new GameLog
			{
				Timestamp = DateTime.Now,
				Message = message,
				PlayerId = player?.Id,
				Race = player?.RaceId,
				Points = points,
				Place = place,
			};
		}

		// What an objective counts, worded for the count
		private static string ObjectiveNoun(FinalScoringTileType type, int count)
		{
			var one = count == 1;
			return type switch
			{
				FinalScoringTileType.BuildingsInAFederation => one ? "building in a federation" : "buildings in federations",
				FinalScoringTileType.BuildingsOnTheMap => one ? "building on the map" : "buildings on the map",
				FinalScoringTileType.KnownPlanetTypes => one ? "planet type" : "planet types",
				FinalScoringTileType.GaiaPlanets => one ? "Gaia planet" : "Gaia planets",
				FinalScoringTileType.Sectors => one ? "colonized sector" : "colonized sectors",
				FinalScoringTileType.Satellites => one ? "satellite" : "satellites",
				FinalScoringTileType.Asteroids => one ? "asteroid" : "asteroids",
				FinalScoringTileType.DeepSpaceSectors => one ? "deep space sector" : "deep space sectors",
				FinalScoringTileType.InstituteToAcademyDistance => one ? "space from the institute to an academy" : "spaces from the institute to an academy",
				// A tile without its own wording: its description
				_ => type.ToDescription(),
			};
		}

		private bool IsGameActive(GaiaProjectGame game)
		{
			return true;
		}

		public async Task<string> GetPlayerNotes(string playerId, string gameId)
		{
			return await _gameDataProvider.GetPlayerNotes(playerId, gameId);
		}

		public async Task SavePlayerNotes(string playerId, string gameId, string notes)
		{
			await _gameDataProvider.SavePlayerNotes(playerId, gameId, notes);
		}

		public async Task<int?> GetLastSeen(string gameId, string userId)
		{
			return await _gameDataProvider.GetLastSeen(gameId, userId);
		}

		public async Task SaveLastSeen(string gameId, string userId, int actionId)
		{
			await _gameDataProvider.SaveLastSeen(gameId, userId, actionId);
		}

		public async Task ClampLastSeen(string gameId, int latestActionId)
		{
			await _gameDataProvider.ClampLastSeen(gameId, latestActionId);
		}
	}
}
