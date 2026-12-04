using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Players;

namespace GaiaProject.Engine.Logic.LostFleet
{
	/// <summary>What the Twilight's artifacts ask of the state (LF p.6, p.9, p.15).</summary>
	public static class ArtifactRules
	{
		/// <summary>LF art Boards/Ships/Twilight.webp: the four oval places on its right.</summary>
		public const int PlacesOnTheTwilight = 4;

		/// <summary>LF p.9: "Discard 6 power"; LF art Boards/Ships/Twilight.webp: six crossed power tokens between the places.</summary>
		public const int PowerTokensToExamine = 6;

		/// <summary>LF p.15: "Immediately and only once receive 7 victory points", for either artifact that counts as a mine.</summary>
		public const int PointsOfAMineArtifact = 7;

		/// <summary>The planet an artifact colonizes without a mine being built (LF p.15): asteroids, a protoplanet; null for the other eleven.</summary>
		public static PlanetType? PlanetOf(ArtifactType artifact)
		{
			return artifact switch
			{
				ArtifactType.AsteroidMine => PlanetType.Asteroids,
				ArtifactType.ProtoplanetMine => PlanetType.Protoplanet,
				_ => null,
			};
		}

		/// <summary>
		/// The mines a player's artifacts stand for ("counts for all purposes as a mine", LF p.15): the artifacts of theirs that
		/// colonize a planet. 0 for a player without artifacts.
		/// </summary>
		public static int Mines(PlayerState state)
		{
			return state.Artifacts?.Count(a => PlanetOf(a).HasValue) ?? 0;
		}

		/// <summary>
		/// The artifacts still lying on the Twilight, in the order of their places. Empty without a Twilight (a base game, the
		/// solo game), on a Twilight stored before the artifacts, and once all are taken.
		/// </summary>
		public static IReadOnlyList<ArtifactType> OnTheTwilight(GaiaProjectGame game)
		{
			var places = LostFleetRules.Ship(game, Spaceship.Twilight)?.Artifacts;
			if (places == null)
			{
				return Array.Empty<ArtifactType>();
			}
			return places.Where(a => a.HasValue).Select(a => a.Value).ToList();
		}
	}
}
