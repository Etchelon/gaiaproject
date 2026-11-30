using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.Variants
{
	/// <summary>Race selection by free choice or at random (game option), in games made by GameManager.CreateGame.</summary>
	public class RaceSelectionTests
	{
		private const int Games = 20;

		[Fact]
		[Trait("Rule", "VAR-04")]
		public void PlayersChooseTheirRaceInTurnOrder()
		{
			// Game option: with free choice each player chooses a race, in turn order
			var g = RuleGame.Create(3, new GameOptions { GameName = "Free choice", FactionSelectionMode = RaceSelectionMode.TurnOrder });
			var byTurnOrder = g.Game.Players.OrderBy(p => p.TurnOrder).Select(p => p.Id).ToList();
			var races = new[] { Race.Nevlas, Race.Gleens, Race.Ambas };

			g.Expect("setup step", SetupSubPhase.SelectRaces, g.Game.Setup.SubPhase);
			for (var i = 0; i < races.Length; i++)
			{
				g.Expect($"player choosing race {i + 1}", byTurnOrder[i], g.Game.ActivePlayerId);
				g.PlayAs(byTurnOrder[i], new SelectRaceAction { Race = races[i] });
				g.Expect($"race of the player at turn order {i + 1}", races[i], g.PlayerById(byTurnOrder[i]).RaceId);
			}
			g.Expect("setup step after the choices", SetupSubPhase.InitialPlacement, g.Game.Setup.SubPhase);
		}

		[Fact]
		[Trait("Rule", "VAR-05")]
		public void EachPlayerIsDealtADifferentRaceAtRandom()
		{
			// Game option: with random selection each player is dealt a race. RB p.2, p.19: one faction per faction board
			var games = Enumerable.Range(0, Games)
				.Select(_ => RuleGame.Create(4, new GameOptions { GameName = "Random races", FactionSelectionMode = RaceSelectionMode.Random }))
				.ToList();

			foreach (var g in games)
			{
				var races = g.Game.Players.Select(p => p.RaceId).ToList();
				g.Expect("players with a race", 4, races.Count(r => r.HasValue && r != Race.None));
				g.Expect("faction boards in play", 4, races.Select(r => FactionBoards.HomePlanet(r!.Value)).Distinct().Count());
				g.Expect("setup step", SetupSubPhase.InitialPlacement, g.Game.Setup.SubPhase);
			}
			games[0].Expect("different races dealt across games", true,
				games.Select(g => string.Join(",", g.Game.Players.Select(p => p.RaceId).OrderBy(r => r))).Distinct().Count() > 1);
		}
	}
}
