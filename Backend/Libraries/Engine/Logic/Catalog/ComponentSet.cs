using System;

namespace GaiaProject.Engine.Logic.Catalog
{
	/// <summary>The box a member of a component enum comes from, which decides the games it is in play in.</summary>
	public enum ComponentSet
	{
		/// <summary>A component of the base game that a Lost Fleet game keeps.</summary>
		Base,
		/// <summary>A component of the base game that a Lost Fleet game puts back in the box.</summary>
		BaseOnly,
		/// <summary>A component that only a Lost Fleet game draws from.</summary>
		LostFleet,
		/// <summary>A component of the Lost Fleet's ships, never part of a general draw.</summary>
		LostFleetShips,
		/// <summary>
		/// A component of the Lost Fleet that is not finished yet (the four new factions, until their abilities exist): in no
		/// general draw and no picker; only a dictated setup of a Lost Fleet game may name it (GameCatalog.DictatableFactions).
		/// </summary>
		LostFleetUnfinished,
	}

	/// <summary>Puts a member of a component enum in a set: a member without it is Base.</summary>
	[AttributeUsage(AttributeTargets.Field)]
	public sealed class ComponentSetAttribute : Attribute
	{
		public ComponentSet Set { get; }

		public ComponentSetAttribute(ComponentSet set)
		{
			Set = set;
		}
	}
}
