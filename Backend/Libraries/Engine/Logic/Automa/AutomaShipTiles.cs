using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.Logic.Automa
{
	/// <summary>One Automa spaceship tile (LF p.11): Marked holds the covered spaces (1 to 3) of an action side, in order; empty on a spaceship side.</summary>
	public sealed record AutomaShipTile(Spaceship Ship, bool ActionSide, IReadOnlyList<int> Marked);

	/// <summary>
	/// The Automa's spaceship tiles are read from the ships, never stored: a tile lies action side up when the Automa has a
	/// shuttle on its ship (LF p.11), and its power tokens are the ship's action tokens of the round, since every space used
	/// on a ship is marked on the tile and both leave at the end of the round (LF p.12).
	/// </summary>
	public static class AutomaShipTiles
	{
		/// <summary>Left to right over the research board's Q.I.C. spaces: Rebellion, Eclipse, T F Mars (LF p.11).</summary>
		public static IReadOnlyList<Spaceship> Order { get; } = new[] { Spaceship.Rebellion, Spaceship.Eclipse, Spaceship.TFMars };

		/// <summary>
		/// The tiles of a solo game with ships whose research board has no Q.I.C. action, in Order; empty for every other
		/// game. Pure: it never changes the game and never throws.
		/// </summary>
		public static IReadOnlyList<AutomaShipTile> Of(GaiaProjectGame game)
		{
			var ships = game?.BoardState?.LostFleet?.Ships;
			// Solo is read from the players, not the options: the Automa player is who the tiles belong to, and every stored game has its players
			var solo = game?.Players?.Any(p => p.IsAutoma) ?? false;
			// A board that still lists its Q.I.C. actions was stored before the tiles existed: they do not cover it (author's call 4)
			var qicActionsCovered = game?.BoardState?.ResearchBoard?.QicActions is not { Length: > 0 };
			if (!solo || ships == null || !qicActionsCovered)
			{
				return Array.Empty<AutomaShipTile>();
			}
			return Order
				.Select(id => ships.FirstOrDefault(s => s.Id == id))
				.Where(ship => ship != null)
				.Select(ship =>
				{
					var actionSide = ship.Shuttles.Any(s => s.PlayerId == PlayerInGame.AutomaId);
					IReadOnlyList<int> marked = actionSide ? ship.UsedActions.OrderBy(space => space).ToList() : Array.Empty<int>();
					return new AutomaShipTile(ship.Id, actionSide, marked);
				})
				.ToList();
		}
	}
}
