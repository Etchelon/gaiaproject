using System.Collections.Generic;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Entities;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Logic.Entities.Effects.Gains;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Players;

namespace GaiaProject.Engine.Logic.LostFleet
{
	/// <summary>
	/// What The Lost Fleet changes for the fourteen factions of the base game (LF p.8, p.11; LF art Races/Exploration). The
	/// changes are printed on a faction's Exploration board, which every game with the expansion has and no other: this class
	/// is the one place that asks which game it is.
	/// </summary>
	public static class BaseFactionChanges
	{
		/// <summary>LF p.11; LF art Races/Exploration/Gleens.webp.</summary>
		public const int GleensRangeBonus = 2;

		/// <summary>True in a game played with The Lost Fleet, whatever lies on its board.</summary>
		public static bool HoldIn(GaiaProjectGame game)
		{
			return game.Options?.Expansion == Expansion.LostFleet;
		}

		/// <summary>
		/// The state a faction starts with (LF p.8): the Ivits with 2 power tokens in area I and 2 in area II, the Bescods with 3
		/// knowledge, the Lantids with 1 power token of income beside their board's. The state itself, changed, is returned;
		/// without the expansion, and for every other faction, it is returned as it came.
		/// </summary>
		public static PlayerState AtStart(Race race, PlayerState state, Expansion expansion)
		{
			if (expansion != Expansion.LostFleet)
			{
				return state;
			}
			switch (race)
			{
				case Race.Ivits:
					state.Resources.Power.Bowl1 = 2;
					state.Resources.Power.Bowl2 = 2;
					break;
				case Race.Bescods:
					state.Resources.Knowledge = 3;
					break;
				case Race.Lantids:
					// A base income is never worked out anew, so the token stays when the other incomes change
					state.Incomes.Add(new PowerTokenIncome { SourceType = IncomeSource.Base, PowerTokens = 1 });
					break;
			}
			return state;
		}

		/// <summary>The side in play: null without the expansion and with 4 players, when the board's own ability stands (LF p.8).</summary>
		public static LantidsInstituteSide? LantidsInstituteTile(Expansion expansion, int players)
		{
			if (expansion != Expansion.LostFleet)
			{
				return null;
			}
			return players switch
			{
				<= 2 => LantidsInstituteSide.SoloAndTwoPlayers,
				3 => LantidsInstituteSide.ThreePlayers,
				_ => null,
			};
		}

		/// <summary>The side for this game: its expansion, and its players with the Automa counted.</summary>
		public static LantidsInstituteSide? LantidsInstituteTile(GaiaProjectGame game)
		{
			// The author's call 5: the solo game is played with the solo/2-player side, the Automa being the second player
			return HoldIn(game) ? LantidsInstituteTile(Expansion.LostFleet, game.Players.Count) : null;
		}

		/// <summary>
		/// What the Lantids' planetary institute gives for a mine they build (RB p.20; LF p.8; LF art Boards/Overlays): 2 knowledge
		/// for a mine beside another player's; on the solo/2-player side also for a mine on a planet of their home type, 2 in all
		/// when it is both; on the 3-player side 1 power besides for a mine beside another player's. Empty when nothing is gained.
		/// </summary>
		public static List<Effect> LantidsInstituteGains(LantidsInstituteSide? tile, bool besideAnotherPlayer, bool onHomePlanetType)
		{
			var effects = new List<Effect>();
			var givesKnowledge = besideAnotherPlayer || (tile == LantidsInstituteSide.SoloAndTwoPlayers && onHomePlanetType);
			if (givesKnowledge)
			{
				effects.Add(new ResourcesGain(new Resources { Knowledge = 2 }, "Planetary Institute"));
			}
			// Charged at once and without a choice, as the power of a shuttle's space is (the author's call 6)
			if (tile == LantidsInstituteSide.ThreePlayers && besideAnotherPlayer)
			{
				effects.Add(new PowerGain(1));
			}
			return effects;
		}
	}
}
