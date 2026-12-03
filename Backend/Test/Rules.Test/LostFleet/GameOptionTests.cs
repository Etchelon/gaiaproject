using System;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.LostFleet
{
	/// <summary>The switch between a base game and a Lost Fleet game (game option).</summary>
	public class GameOptionTests
	{
		[Fact]
		[Trait("Rule", "LF-OPT-01")]
		public void AGameIsABaseGameUnlessTheLostFleetIsChosen()
		{
			// game option: created with nothing said, a game is a base game
			var said = RuleGame.Create(2, new GameOptions { GameName = "Lost Fleet", Expansion = Expansion.LostFleet });
			var unsaid = RuleGame.Create(2, new GameOptions { GameName = "Base" });

			said.Expect("expansion of the game created with it", Expansion.LostFleet, said.Game.Options.Expansion);
			unsaid.Expect("expansion of the game created without it", Expansion.None, unsaid.Game.Options.Expansion);
		}

		[Fact]
		[Trait("Rule", "LF-OPT-01")]
		public void TheChoiceStaysWithTheGameAfterAMove()
		{
			// game option: the choice is part of the game, not of its creation
			var g = RuleGame.StartWithoutRaces(2, new GameOptions
			{
				GameName = "Lost Fleet",
				Expansion = Expansion.LostFleet,
				FactionSelectionMode = RaceSelectionMode.TurnOrder,
			});
			var first = g.Game.Players.OrderBy(p => p.TurnOrder).First().Id;

			g.PlayAs(first, new SelectRaceAction { Race = Race.Terrans });

			g.Expect("race picked by the first player", Race.Terrans, g.PlayerById(first).RaceId);
			g.Expect("expansion after a move", Expansion.LostFleet, g.Game.Options.Expansion);
		}

		[Fact]
		[Trait("Rule", "LF-OPT-01")]
		public void AnUnknownExpansionCannotBeCreated()
		{
			// game option: only the expansions that exist can be chosen
			var ex = Assert.ThrowsAny<Exception>(() => RuleGame.Create(2, new GameOptions { GameName = "x", Expansion = (Expansion)7 }));
			Assert.Contains("Unknown expansion.", ex.Message);
		}
	}
}
