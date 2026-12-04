using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Logic.Catalog
{
	/// <summary>
	/// The one place that answers which members of a component enum are in play in a game: a draw or a listing of a
	/// component asks here instead of listing the enum, so an expansion's members never reach a base game.
	/// </summary>
	public static class GameCatalog
	{
		/// <summary>
		/// The members a general draw is made from, in the order of the enum. A member without the attribute is Base.
		/// A base game: Base and BaseOnly. A Lost Fleet game: Base and LostFleet. LostFleetShips is never in a general draw.
		/// </summary>
		public static IReadOnlyList<T> InPlay<T>(Expansion expansion) where T : struct, Enum
		{
			return Members<T>.InPlay(expansion).List;
		}

		/// <summary>The members dealt to the Lost Fleet's spaceships (the set LostFleetShips), in the order of the enum; none in a base game.</summary>
		public static IReadOnlyList<T> OnShips<T>(Expansion expansion) where T : struct, Enum
		{
			return Members<T>.OnShips(expansion);
		}

		public static bool IsInPlay<T>(Expansion expansion, T member) where T : struct, Enum
		{
			return Members<T>.InPlay(expansion).Set.Contains(member);
		}

		/// <summary>InPlay&lt;Race&gt; without Race.None</summary>
		public static IReadOnlyList<Race> Factions(Expansion expansion)
		{
			return InPlay<Race>(expansion).Where(r => r != Race.None).ToList();
		}

		/// <summary>
		/// The factions a dictated setup may name: the game's factions and, in a Lost Fleet game, those of LostFleetUnfinished,
		/// which only the development server's dictated setups bring into a game (the robot, the rule tests).
		/// </summary>
		public static IReadOnlyList<Race> DictatableFactions(Expansion expansion)
		{
			var factions = Factions(expansion);
			return expansion == Expansion.LostFleet ? factions.Concat(Members<Race>.Unfinished).ToList() : factions;
		}

		private static IReadOnlyList<ComponentSet> SetsInPlay(Expansion expansion)
		{
			return expansion switch
			{
				Expansion.None => new[] { ComponentSet.Base, ComponentSet.BaseOnly },
				Expansion.LostFleet => new[] { ComponentSet.Base, ComponentSet.LostFleet },
				_ => throw new ArgumentOutOfRangeException(nameof(expansion), expansion, "Unknown expansion."),
			};
		}

		private static IReadOnlyList<ComponentSet> SetsOnShips(Expansion expansion)
		{
			return expansion switch
			{
				Expansion.None => Array.Empty<ComponentSet>(),
				Expansion.LostFleet => new[] { ComponentSet.LostFleetShips },
				_ => throw new ArgumentOutOfRangeException(nameof(expansion), expansion, "Unknown expansion."),
			};
		}

		/// <summary>The attributes of an enum are read once, the first time the enum is asked about, and the answer kept per expansion.</summary>
		private static class Members<T> where T : struct, Enum
		{
			private static readonly Dictionary<Expansion, (IReadOnlyList<T> List, HashSet<T> Set)> ByExpansion =
				Enum.GetValues<Expansion>().ToDictionary(e => e, e =>
				{
					var list = Of(SetsInPlay(e));
					return ((IReadOnlyList<T>)list.AsReadOnly(), new HashSet<T>(list));
				});

			private static readonly Dictionary<Expansion, IReadOnlyList<T>> ShipsByExpansion =
				Enum.GetValues<Expansion>().ToDictionary(e => e, e => (IReadOnlyList<T>)Of(SetsOnShips(e)).AsReadOnly());

			/// <summary>The members of LostFleetUnfinished, which no general draw holds.</summary>
			public static readonly IReadOnlyList<T> Unfinished = Of(new[] { ComponentSet.LostFleetUnfinished }).AsReadOnly();

			public static (IReadOnlyList<T> List, HashSet<T> Set) InPlay(Expansion expansion)
			{
				return ByExpansion.TryGetValue(expansion, out var members)
					? members
					: throw new ArgumentOutOfRangeException(nameof(expansion), expansion, "Unknown expansion.");
			}

			public static IReadOnlyList<T> OnShips(Expansion expansion)
			{
				return ShipsByExpansion.TryGetValue(expansion, out var members)
					? members
					: throw new ArgumentOutOfRangeException(nameof(expansion), expansion, "Unknown expansion.");
			}

			private static List<T> Of(IReadOnlyList<ComponentSet> sets)
			{
				return Enum.GetValues<T>().Where(m => sets.Contains(SetOf(m))).ToList();
			}

			private static ComponentSet SetOf(T member)
			{
				var field = typeof(T).GetField(member.ToString(), BindingFlags.Public | BindingFlags.Static);
				return field?.GetCustomAttribute<ComponentSetAttribute>()?.Set ?? ComponentSet.Base;
			}
		}
	}
}
