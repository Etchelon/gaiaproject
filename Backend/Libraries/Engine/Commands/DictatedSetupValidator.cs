using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Catalog;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.Commands
{
	public static class DictatedSetupValidator
	{
		private const int RoundScoringTiles = 6;
		private const int FinalScoringTiles = 2;
		private const int StandardTiles = 9;
		private const int AdvancedTiles = 6;

		/// <summary>Null when the command has no setup or a legal one, otherwise the first reason it is not legal.</summary>
		public static string Validate(CreateGameCommand command)
		{
			var setup = command.Setup;
			if (setup == null)
			{
				return null;
			}
			var options = command.Options ?? new GameOptions();
			var expansion = options.Expansion;
			// The server judges a setup before the engine checks the expansion, and the catalog knows no unknown one
			if (!Enum.IsDefined(expansion))
			{
				return "Unknown expansion.";
			}
			var seats = 1 + (command.PlayerIds?.Length ?? 0);
			// The Automa takes a round booster like any player
			var players = seats + (options.Automa != null ? 1 : 0);
			return ValidateList(setup.RoundScoringTiles, RoundScoringTiles, "round scoring tiles", expansion)
				?? ValidateList(setup.FinalScoringTiles, FinalScoringTiles, "final scoring tiles", expansion)
				?? ValidateList(setup.RoundBoosters, players + 3, "round boosters", expansion)
				?? ValidateList(setup.StandardTiles, StandardTiles, "standard tech tiles", expansion)
				?? ValidateList(setup.AdvancedTiles, AdvancedTiles, "advanced tech tiles", expansion)
				?? ValidateFactions(setup.Factions, seats, options);
		}

		private static string ValidateList<T>(T[] dictated, int count, string name, Expansion expansion) where T : struct, Enum
		{
			if (dictated == null)
			{
				return null;
			}
			if (dictated.Length != count)
			{
				return $"A dictated setup names exactly {count} {name}.";
			}
			foreach (var member in dictated)
			{
				if (!GameCatalog.IsInPlay(expansion, member))
				{
					return $"{member} is not one of the game's {name}.";
				}
			}
			var seen = new HashSet<T>();
			foreach (var member in dictated)
			{
				if (!seen.Add(member))
				{
					return $"The dictated {name} name {member} twice.";
				}
			}
			return null;
		}

		private static string ValidateFactions(Race[] factions, int seats, GameOptions options)
		{
			if (factions == null)
			{
				return null;
			}
			if (factions.Length != seats)
			{
				return $"A dictated setup names one faction per seat: {seats}.";
			}
			var inPlay = GameCatalog.Factions(options.Expansion);
			foreach (var faction in factions)
			{
				if (!inPlay.Contains(faction))
				{
					return $"{faction} is not one of the game's factions.";
				}
			}
			// The factions of a colour share a faction board, so no two players can have them
			for (var i = 0; i < factions.Length; i++)
			{
				for (var j = i + 1; j < factions.Length; j++)
				{
					if (RaceUtils.GetColor(factions[i]) == RaceUtils.GetColor(factions[j]))
					{
						return $"Two dictated factions share a faction board: {factions[i]} and {factions[j]}.";
					}
				}
			}
			if (options.FactionSelectionMode != RaceSelectionMode.Random)
			{
				return "Factions can only be dictated when they are dealt at random.";
			}
			if (options.Auction && options.Automa == null)
			{
				return "Factions cannot be dictated in an auction.";
			}
			var automaFaction = options.Automa?.Faction;
			if (automaFaction.HasValue && RaceUtils.GetColor(automaFaction.Value) == RaceUtils.GetColor(factions[0]))
			{
				return "The dictated faction has the colour of the Automa.";
			}
			return null;
		}
	}
}
