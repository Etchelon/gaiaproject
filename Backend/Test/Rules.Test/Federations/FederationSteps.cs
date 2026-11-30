using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.Federations
{
	/// <summary>
	/// The federation chapter's game and steps: Terrans and Taklons on the 2-player introductory map in round 1, the Terrans
	/// first, their starting mines on 1-7 and 3-16, the Taklons' on 1-6 and 2-11. The hexes used (RB p.4): the Terra planet
	/// 3-16 touches the Desert planet 3-18 and the empty spaces 3-13 and 3-14; 3-14 touches the Ice planet 3-12 and 3-18 too;
	/// 3-13 touches the Titanium planet 4-0, which touches the Oxide planet 4-4; the Titanium planet 3-10 touches 3-12 and is
	/// joined to 3-18 by the empty spaces 3-17 and 3-15.
	/// </summary>
	internal static class FederationSteps
	{
		public static RuleGame Start()
		{
			return RuleGame.Start(Race.Terrans, Race.Taklons).SkipSetupWithDefaults();
		}

		/// <summary>
		/// The Terrans' structures of the federation most tests form: a planetary institute on 3-16 (power value 3) next to a
		/// trading station on 3-18 (2), and a trading station on 3-12 (2), one empty space (3-14) away. 7 with one satellite.
		/// </summary>
		public static RuleGame WithBaseStructures(RuleGame g)
		{
			return g.PlaceBuilding(Race.Terrans, "3-16", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Terrans, "3-18", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "3-12", BuildingType.TradingStation);
		}

		/// <summary>The federation of WithBaseStructures: 3-16, 3-18 and 3-12 joined by a satellite on 3-14.</summary>
		public static FormFederationAction Base(FederationTokenType token = FederationTokenType.Credits)
		{
			return Form(new[] { "3-16", "3-18", "3-12" }, new[] { "3-14" }, token);
		}

		public static FormFederationAction Form(string[] planets, string[] satellites, FederationTokenType token = FederationTokenType.Credits)
		{
			return new FormFederationAction
			{
				SelectedBuildings = planets.ToList(),
				SelectedSatellites = satellites.ToList(),
				SelectedFederationToken = token,
			};
		}

		/// <summary>The hexes of a federation, in order, comma-separated.</summary>
		public static string Members(Federation federation)
		{
			return string.Join(",", federation.HexIds.OrderBy(h => h, StringComparer.Ordinal));
		}

		/// <summary>The tokens left in the supply's pile of a type.</summary>
		public static int Supply(RuleGame g, FederationTokenType token)
		{
			return g.Game.BoardState.Federations.Tokens.Single(p => p.Type == token).Remaining;
		}

		/// <summary>The Terrans end their turn and the Taklons pass for the round, so that the Terrans play on.</summary>
		public static RuleGame EndTurn(RuleGame g)
		{
			g.Play(Race.Terrans, new PassTurnAction());
			return PassUntilTurnOf(g, Race.Terrans);
		}
	}
}
