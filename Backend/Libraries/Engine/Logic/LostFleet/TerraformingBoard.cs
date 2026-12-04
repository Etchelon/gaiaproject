using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.Logic.LostFleet
{
	/// <summary>The Moweyds/Tinkeroids terraforming board (LF p.8).</summary>
	public static class TerraformingBoard
	{
		private const int ThreeStepSpaces = 3;

		/// <summary>The seven standard planet types: the colours of its satellite cubes (RB p.2).</summary>
		public static readonly IReadOnlyList<PlanetType> StandardTypes = new[]
		{
			PlanetType.Terra, PlanetType.Swamp, PlanetType.Desert, PlanetType.Oxide, PlanetType.Titanium, PlanetType.Volcanic, PlanetType.Ice,
		};

		/// <summary>
		/// The three types each of the Moweyds and the Tinkeroids needs 3 steps for, by player id (LF p.8): first the home type
		/// of every base faction in the game, the Automa's included (the spec's call), a cube of its own for each of the two when
		/// both are in the game; then, in turn order, the first types left on the row, until three. Empty without either faction.
		/// </summary>
		public static IReadOnlyDictionary<string, List<PlanetType>> ThreeStepTypes(IReadOnlyList<PlanetType> row, IEnumerable<SeatedFaction> players)
		{
			var inTurnOrder = players.OrderBy(p => p.TurnOrder).ToList();
			var baseTypes = inTurnOrder
				.Where(p => !NewFactions.IsNew(p.Race))
				.Select(p => TerraformationUtils.GetRaceNativePlanetType(p.Race))
				.Distinct()
				.ToList();
			// The base factions' cubes have left the row, so "the first cube remaining" skips their colours
			var left = new Queue<PlanetType>(row.Where(t => !baseTypes.Contains(t)));
			var types = new Dictionary<string, List<PlanetType>>();
			foreach (var player in inTurnOrder.Where(p => p.Race is Race.Moweyds or Race.Tinkeroids))
			{
				// With both factions in the game each base colour is duplicated (LF p.8), so each takes all of them
				var own = baseTypes.ToList();
				while (own.Count < ThreeStepSpaces)
				{
					own.Add(left.Dequeue());
				}
				types[player.PlayerId] = own;
			}
			return types;
		}

		/// <summary>
		/// Writes the types on the states of the Moweyds and the Tinkeroids, once every player has a faction and a state; nothing
		/// in a game without a row (a base game, or a Lost Fleet game stored before it was laid). Safe to call again.
		/// </summary>
		public static void Assign(GaiaProjectGame game)
		{
			var row = game.BoardState.LostFleet?.TerraformingRow;
			if (row == null || game.Players.Any(p => !p.RaceId.HasValue || p.State == null))
			{
				return;
			}
			var types = ThreeStepTypes(row, game.Players.Select(p => new SeatedFaction(p.Id, p.RaceId.Value, p.TurnOrder)));
			foreach (var (playerId, own) in types)
			{
				game.GetPlayer(playerId).State.ThreeStepPlanetTypes = own;
			}
		}
	}
}
