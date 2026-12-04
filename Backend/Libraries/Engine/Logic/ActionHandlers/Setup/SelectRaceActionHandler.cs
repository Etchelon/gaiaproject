using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Abstractions;
using GaiaProject.Engine.Logic.Catalog;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;

namespace GaiaProject.Engine.Logic.ActionHandlers.Setup
{
	public class SelectRaceActionHandler : ActionHandlerBase<SelectRaceAction>
	{
		protected override List<Effect> HandleImpl(GaiaProjectGame game, SelectRaceAction action)
		{
			var effects = new List<Effect>
			{
				new RaceSelectedEffect(action.Race)
			};

			var sortedPlayers = Game.Players.OrderBy(p => p.TurnOrder).ToList();
			if (game.Options.Auction)
			{
				// Consider that the current player still doesn't have RaceId selected
				var allPlayersHaveSelectedRace = Game.Setup.AuctionState.AvailableRaces.Count + 1 == Game.Players.Count;
				if (allPlayersHaveSelectedRace)
				{
					effects.Add(new LogEffect("All players have picked a race."));
					effects.Add(new PassTurnToPlayerEffect(sortedPlayers.First().Id, ActionType.BidForRace));
					effects.Add(new GotoSubphaseEffect(SetupSubPhase.Auction));
				}
				else
				{
					var nextPlayer = sortedPlayers.Single(p => p.TurnOrder == Player.TurnOrder + 1);
					effects.Add(new PassTurnToPlayerEffect(nextPlayer.Id, ActionType.SelectRace));
				}
			}
			else
			{
				// Consider that the current player still doesn't have RaceId selected
				var allPlayersHaveSelectedRace = Game.Players.Where(p => p.Id != Player.Id).All(p => p.RaceId.HasValue);
				if (allPlayersHaveSelectedRace)
				{
					effects.Add(new LogEffect("All players have picked a race."));
					// The current player's race is the one being selected: a solo person picking Ivits lets the Automa place first
					var firstToPlace = StartingPlacement.First(sortedPlayers.Select(p => new SeatedFaction(p.Id, p.Id == Player.Id ? action.Race : p.RaceId!.Value, p.TurnOrder)));
					effects.Add(new PassTurnToPlayerEffect(firstToPlace, ActionType.PlaceInitialStructure));
					effects.Add(new GotoSubphaseEffect(SetupSubPhase.InitialPlacement));
				}
				else
				{
					var nextPlayer = sortedPlayers.Single(p => p.TurnOrder == Player.TurnOrder + 1);
					effects.Add(new PassTurnToPlayerEffect(nextPlayer.Id, ActionType.SelectRace));
				}
			}

			return effects;
		}

		protected override (bool isValid, string errorMessage) Validate(GaiaProjectGame game, SelectRaceAction action)
		{
			if (!IsInTheGame(game, action))
			{
				return (false, "This faction is not part of this game.");
			}
			if (HasPickedRaceAlready())
			{
				return (false, "Player has already picked a race.");
			}
			if (RaceHasBeenPickedAlready(game, action))
			{
				return (false, "Another player has already picked this race.");
			}
			if (HasTheAutomasColour(game, action))
			{
				return (false, "This faction has the colour of the Automa.");
			}
			if (OtherFactionOfTheBoardHasBeenPicked(game, action))
			{
				return (false, "Another player has already picked the other faction of this faction board.");
			}
			return (true, null);
		}

		#region

		private static bool IsInTheGame(GaiaProjectGame game, SelectRaceAction action)
		{
			return GameCatalog.Factions(game.Options.Expansion).Contains(action.Race);
		}

		private bool HasPickedRaceAlready()
		{
			return Player.RaceId.HasValue;
		}

		private bool RaceHasBeenPickedAlready(GaiaProjectGame game, SelectRaceAction action)
		{
			return TakenFactions(game).Any(race => race == action.Race);
		}

		private static bool OtherFactionOfTheBoardHasBeenPicked(GaiaProjectGame game, SelectRaceAction action)
		{
			// The two factions of a double-sided board share the board's colour. The faction itself, once taken, was refused
			// before (RaceHasBeenPickedAlready), so a taken faction of this colour is the other one of the board
			var color = RaceUtils.GetColor(action.Race);
			return TakenFactions(game).Any(race => RaceUtils.GetColor(race) == color);
		}

		/// <summary>
		/// The factions already in the game: the players' own, and in an auction game the ones picked for the auction, whose
		/// players have no RaceId until the auction ends (RB p.6, p.19: one faction per board).
		/// </summary>
		private static IEnumerable<Race> TakenFactions(GaiaProjectGame game)
		{
			var ofPlayers = game.Players.Where(p => p.RaceId.HasValue).Select(p => p.RaceId!.Value);
			var ofAuction = game.Setup.AuctionState?.AvailableRaces ?? Enumerable.Empty<Race>();
			return ofPlayers.Concat(ofAuction).Distinct();
		}

		private static bool HasTheAutomasColour(GaiaProjectGame game, SelectRaceAction action)
		{
			if (game.Options.Automa == null)
			{
				return false;
			}
			var automa = game.Players.Single(p => p.IsAutoma);
			return RaceUtils.GetColor(action.Race) == RaceUtils.GetColor(automa.RaceId!.Value);
		}

		#endregion
	}
}
