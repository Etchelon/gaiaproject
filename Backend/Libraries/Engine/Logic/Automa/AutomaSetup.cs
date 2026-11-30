using System;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;

namespace GaiaProject.Engine.Logic.Automa
{
	/// <summary>
	/// Where the Automa places its starting mines and which round booster it starts with.
	/// </summary>
	public static class AutomaSetup
	{
		// Sector position (8, 5) of the two-player layout plus the offset (4, 2) of its centre hex, Index 9
		private const int CentreRow = 12;
		private const int CentreColumn = 7;
		private const int BoosterSetupCard = 3;

		public static Hex CentreHex(Map map) =>
			map.Hexes.Single(h => h.Row == CentreRow && h.Column == CentreColumn);

		public static Hex ChooseStartingMine(GaiaProjectGame game)
		{
			var automa = game.Players.Single(p => p.IsAutoma);
			var native = TerraformationUtils.GetRaceNativePlanetType(automa.RaceId!.Value);
			var centre = CentreHex(game.BoardState.Map);
			var candidates = game.BoardState.Map.Hexes
				.Where(h => h.PlanetType == native && !h.Buildings.Any())
				.ToList();
			if (candidates.Count == 0)
			{
				throw new InvalidOperationException($"The Automa has no empty {native} planet for a starting mine.");
			}
			var nearest = AutomaSelection.Fewest(candidates, h => AutomaSelection.Distance(h, centre));
			var setupCard = AutomaCards.Get(automa.Automa.SetupCards[automa.State.Buildings.Mines]);
			return AutomaSelection.Directional(AutomaSelection.BoardOrder(nearest), setupCard.Direction);
		}

		public static RoundBoosterType ChooseStartingBooster(GaiaProjectGame game)
		{
			var automa = game.Players.Single(p => p.IsAutoma);
			var position = AutomaCards.Get(automa.Automa.SetupCards[BoosterSetupCard]).SetupBooster;
			var untaken = game.BoardState.RoundBoosters.AvailableRoundBooster
				.Where(b => !b.IsTaken)
				.ToList();
			return untaken[position - 1].Id;
		}
	}
}
