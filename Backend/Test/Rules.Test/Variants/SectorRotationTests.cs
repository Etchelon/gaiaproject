using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.Variants
{
	/// <summary>Sector rotation in the setup (game option; FAQ "Errata, p.19").</summary>
	public class SectorRotationTests
	{
		[Fact]
		[Trait("Rule", "VAR-11")]
		public void TheLastPlayerInTurnOrderMayRotateTheSectorsBeforeTheRacesAreChosen()
		{
			// FAQ "Errata, p.19": in the game board step of the setup, before the factions are chosen, the last player in
			// turn order assembles the board; the game option lets them rotate the sectors
			var g = RuleGame.Create(3, Options(RaceSelectionMode.TurnOrder));
			var byTurnOrder = g.Game.Players.OrderBy(p => p.TurnOrder).Select(p => p.Id).ToList();

			g.Expect("setup step", SetupSubPhase.LastPlayerAssemblesMap, g.Game.Setup.SubPhase);
			g.Expect("player rotating the sectors", byTurnOrder[2], g.Game.ActivePlayerId);
			g.RefusesOutOfTurnAs(byTurnOrder[0], new AdjustSectorsAction { Adjustments = new List<AdjustSectorsAction.SectorAdjustment>() });
			g.PlayAs(byTurnOrder[2], new AdjustSectorsAction { Adjustments = new List<AdjustSectorsAction.SectorAdjustment>() });

			g.Expect("setup step after the rotation", SetupSubPhase.SelectRaces, g.Game.Setup.SubPhase);
			g.Expect("first to choose a race", byTurnOrder[0], g.Game.ActivePlayerId);
		}

		[Fact]
		[Trait("Rule", "VAR-11")]
		public void ARotationTurnsTheSector()
		{
			// Game option: the last player rotates sectors of the board. Sector 3 of the 2-player first-game board,
			// turned three steps (half a turn)
			var g = RuleGame.StartWithoutRaces(2, Options(RaceSelectionMode.TurnOrder));

			g.PlayAs("P2", new AdjustSectorsAction
			{
				Adjustments = new List<AdjustSectorsAction.SectorAdjustment> { new() { SectorId = "3", Rotation = 3 } },
			});

			g.Expect("rotations", "1:0 2:0 3:3 4:0 5outlined:0 6outlined:0 7outlined:0", BoardShape.Rotations(g.Game.BoardState.Map));
		}

		[Fact]
		[Trait("Rule", "VAR-12")]
		public void SectorRotationNeedsRaceSelectionByFreeChoice()
		{
			// Game option: sector rotation is offered only with free choice of races
			Assert.ThrowsAny<ArgumentException>(() => RuleGame.Create(2, Options(RaceSelectionMode.Random)));
		}

		private static GameOptions Options(RaceSelectionMode races)
		{
			return new GameOptions { GameName = "Rotation", FactionSelectionMode = races, RotateSectorsInSetup = true };
		}
	}
}
