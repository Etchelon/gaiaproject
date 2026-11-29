using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using Xunit;

namespace Rules.Test.Construction
{
	/// <summary>
	/// Accessibility of a mine (RB p.11). A 2-player game on the 2-player introductory map: the Terrans' starting mines stand on
	/// 1-7 and 3-16, the Taklons' on 1-6 and 2-11. At level 0 of navigation the Terrans' basic range is 1.
	/// </summary>
	public class MineRangeTests
	{
		[Fact]
		[Trait("Rule", "ACT-MINE-10")]
		public void RangeIsCountedFromWhicheverOwnPlanetIsNearest()
		{
			// RB p.11: the range needed is the shortest path from any of the player's planets. The Desert planet 3-18 is next
			// to the Terrans' 3-16, far from their 1-7: no Q.I.C. is needed
			var g = Start(qic: 1);
			var before = g.Player(Race.Terrans).State.Resources;

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "3-18" });

			g.Expect("Terrans Q.I.C. spent", 0, before.Qic - g.Player(Race.Terrans).State.Resources.Qic);
			g.Expect("structure on 3-18", BuildingType.Mine, g.Hex("3-18").Buildings[0].Type);
		}

		[Fact]
		[Trait("Rule", "ACT-MINE-11")]
		[Trait("Status", "KnownBug")]
		public void ASatelliteIsNoStartingPointForRange()
		{
			// RB p.11: range starts from the player's planets, and a satellite stands in empty space. A Terrans satellite on
			// 4-10 is next to the Terra planet 4-15, which is 3 spaces from the Terrans' nearest planet (3-16)
			var g = Start(qic: 0)
				.EditGame(game =>
				{
					var terrans = game.Players.Find(p => p.RaceId == Race.Terrans)!;
					game.BoardState.Map.Hexes.Find(h => h.Id == "4-10")!.Buildings
						.Add(Building.Factory.Create(BuildingType.Satellite, terrans, "4-10", null));
					terrans.State.Buildings.Satellites++;
				});

			g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = "4-15" }, "range");
		}

		[Fact]
		[Trait("Rule", "ACT-MINE-12")]
		public void APlanetCloserThanTheRangeIsInRange()
		{
			// RB p.11: the range is a maximum; closer planets can be colonized. RB p.22: level 2 of navigation gives a basic
			// range of 2. The Terrans research it, then build on 3-18, 1 space from 3-16, spending no Q.I.C.
			var g = Start(qic: 1)
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Knowledge = 4;
					state.ResearchAdvancements.Find(a => a.Track == ResearchTrackType.Navigation)!.Steps = 1;
				});
			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Navigation });
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Taklons, Pass(FreeBooster(g)));
			var before = g.Player(Race.Terrans).State.Resources;

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "3-18" });

			g.Expect("Terrans Q.I.C. spent", 0, before.Qic - g.Player(Race.Terrans).State.Resources.Qic);
		}

		[Fact]
		[Trait("Rule", "ACT-MINE-13")]
		public void EachQicSpentAddsTwoToTheRange()
		{
			// RB p.11: each Q.I.C. spent adds 2 to the range. The Terra planet 4-15 is 3 spaces from 3-16: basic range 1 plus
			// one Q.I.C. reaches it. The mine itself costs 1 ore and 2 credits
			var g = Start(qic: 3);
			var before = g.Player(Race.Terrans).State.Resources;

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "4-15" });

			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans Q.I.C. spent", 1, before.Qic - after.Qic);
			g.Expect("Terrans ore spent", 1, before.Ores - after.Ores);
			g.Expect("Terrans credits spent", 2, before.Credits - after.Credits);
		}

		[Fact]
		[Trait("Rule", "ACT-MINE-14")]
		public void SeveralQicCanBeSpentOnRangeInOneMine()
		{
			// RB p.11: any number of Q.I.C. can be spent on range. The Oxide planet 2-16 is 5 spaces from the Terrans' nearest
			// planet: range 1 plus two Q.I.C. (2 + 2) reaches it. Oxide needs 1 step for the Terrans (RB p.12), 3 ore at level
			// 0 (RB p.22), plus the mine's 1 ore
			var g = Start(qic: 3);
			var before = g.Player(Race.Terrans).State.Resources;

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "2-16" });

			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans Q.I.C. spent", 2, before.Qic - after.Qic);
			g.Expect("Terrans ore spent", 4, before.Ores - after.Ores);
		}

		[Fact]
		[Trait("Rule", "ACT-MINE-13")]
		public void TheQicForRangeCanBeSpentInTheTurnBeforeTheMine()
		{
			// RB p.11: each Q.I.C. spent adds 2 to the range. The Terrans spend their only Q.I.C. on range first (the exchange the
			// website offers), then build on 4-15, 3 spaces from 3-16: in range, with no Q.I.C. left to pay
			var g = Start(qic: 1);
			g.Play(Race.Terrans, new ConversionsAction { Conversions = new() { Conversion.BoostRange } });

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "4-15" });

			g.Expect("structure on 4-15", BuildingType.Mine, g.Hex("4-15").Buildings.Single().Type);
			g.Expect("Terrans Q.I.C. left", 0, g.Player(Race.Terrans).State.Resources.Qic);
		}

		private static RuleGame Start(int qic)
		{
			return RuleGame.Start(Race.Terrans, Race.Taklons)
				.SkipSetupWithDefaults()
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Ores = 15;
					state.Resources.Credits = 15;
					state.Resources.Qic = qic;
				});
		}
	}
}
