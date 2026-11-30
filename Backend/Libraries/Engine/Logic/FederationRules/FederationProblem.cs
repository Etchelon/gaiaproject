using System;
using System.Collections.Generic;

namespace GaiaProject.Engine.Logic.FederationRules
{
	/// <summary>A largest set of the player's loose structures connected through adjacent hexes, with its power value.</summary>
	public sealed record FederationGroup(IReadOnlyList<string> HexIds, int PowerValue);

	/// <summary>
	/// One player's federation question on an abstract hex graph, with no dependency on the rest of the engine.
	/// Hexes not named in Groups, RootHexIds or Spaces cannot be walked through.
	/// </summary>
	public sealed class FederationProblem
	{
		/// <summary>The groups that may join a federation.</summary>
		public IReadOnlyList<FederationGroup> Groups { get; init; } = Array.Empty<FederationGroup>();

		/// <summary>The Ivits' existing federation, part of every federation; empty otherwise.</summary>
		public IReadOnlyList<string> RootHexIds { get; init; } = Array.Empty<string>();

		/// <summary>The hexes where a new satellite may go.</summary>
		public IReadOnlyCollection<string> Spaces { get; init; } = Array.Empty<string>();

		/// <summary>The hexes next to each hex id named above.</summary>
		public IReadOnlyDictionary<string, IReadOnlyList<string>> Neighbours { get; init; } =
			new Dictionary<string, IReadOnlyList<string>>();

		public int NeededPower { get; init; }

		/// <summary>Find lists no federation that needs more satellites than this; Judge ignores it.</summary>
		public int MaxSatellites { get; init; }
	}
}
