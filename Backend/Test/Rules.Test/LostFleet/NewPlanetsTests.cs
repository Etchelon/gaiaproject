using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Decisions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// Mines on the Lost Fleet's new planets (LF p.10): a protoplanet takes 3 terraforming steps and gives 6 VP, asteroids
	/// retire an available Gaiaformer and cost nothing. The games are on the board of Boards.LostFleet in round 1, the first
	/// race named playing first; the Terrans' starting mines stand on 1-7 and 3-16, the Xenos' on 1-8, 2-10 and 3-18. The
	/// spaces used: the asteroids on I2-0, next to the Terrans' 3-16, to the Titanium planet 4-0 and to the Transdim planet
	/// 1-10 (itself next to 1-7), and 2 spaces from the Xenos' 3-18; the protoplanet on I4-0, 4 spaces from 1-7 and next to the
	/// Ice planet 5outlined-0, where a mine is placed to bring it in range; the asteroids on deep space space 12b-1, 3 spaces
	/// from the Terrans' 3-16 and 2 from the Xenos' 3-18.
	/// </summary>
	public class NewPlanetsTests
	{
		private const string Asteroids = "I2-0";
		private const string Protoplanet = "I4-0";
		private const string NextToProtoplanet = "5outlined-0";
		private const string FarAsteroids = "12b-1";
		private const string Transdim = "1-10";

		[Theory]
		[Trait("Rule", "LF-PLANET-01")]
		[InlineData(Race.Terrans)]
		[InlineData(Race.Xenos)]
		[InlineData(Race.Geodens)]
		[InlineData(Race.Ivits)]
		public void AMineOnAProtoplanetTakesThreeStepsForEveryFaction(Race race)
		{
			// LF p.10: 3 steps for every faction, at 3 ore a step (Terraforming level 0), then the mine's 1 ore and 2 credits:
			// 10 ore and 2 credits. With 9 ore the mine is refused
			var g = RuleGame.StartLostFleet(race, race == Race.Terrans ? Race.Xenos : Race.Terrans).SkipSetupWithDefaults()
				.PlaceBuilding(race, NextToProtoplanet, BuildingType.Mine)
				.Edit(race, state =>
				{
					state.Resources.Ores = 9;
					state.Resources.Credits = 2;
				});
			g.Expect($"{race} ore per step", 3, g.Player(race).State.TerraformingCost);

			var refusal = g.Refuses(race, new ColonizePlanetAction { TargetHexId = Protoplanet });
			g.Expect("refused without an exception", true, refusal.Clean);

			g.Edit(race, state => state.Resources.Ores = 10);
			g.Play(race, new ColonizePlanetAction { TargetHexId = Protoplanet });

			g.Expect("structure on the protoplanet", BuildingType.Mine, g.Hex(Protoplanet).Buildings.Single().Type);
			g.Expect($"{race} ore left", 0, g.Player(race).State.Resources.Ores);
			g.Expect($"{race} credits left", 0, g.Player(race).State.Resources.Credits);
		}

		[Fact]
		[Trait("Rule", "LF-PLANET-02")]
		public void FreeStepsCountOnAProtoplanet()
		{
			// LF p.10, RB p.12: with the 2 steps of the power action, 1 step of 3 ore is left to pay, then the mine: 4 ore and 2
			// credits
			var g = Start()
				.PlaceBuilding(Race.Terrans, NextToProtoplanet, BuildingType.Mine)
				.Edit(Race.Terrans, state =>
				{
					state.TempTerraformationSteps = 2;
					state.Resources.Ores = 4;
					state.Resources.Credits = 2;
				});

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = Protoplanet });

			g.Expect("structure on the protoplanet", BuildingType.Mine, g.Hex(Protoplanet).Buildings.Single().Type);
			g.Expect("Terrans' ore left", 0, g.Player(Race.Terrans).State.Resources.Ores);
			g.Expect("Terrans' credits left", 0, g.Player(Race.Terrans).State.Resources.Credits);
		}

		[Fact]
		[Trait("Rule", "LF-PLANET-03")]
		public void AMineOnAProtoplanetGivesSixVictoryPoints()
		{
			// LF p.10: 6 VP at once. Round 1's tile scores trading stations, so the mine scores nothing else
			var g = Start()
				.EditGame(game => RoundTile(game, RoundScoringTileType.PointsPerTradingStation3))
				.PlaceBuilding(Race.Terrans, NextToProtoplanet, BuildingType.Mine)
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Ores = 15;
					state.Resources.Credits = 10;
				});
			var before = g.Player(Race.Terrans).State.Points;

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = Protoplanet });

			g.Expect("Terrans' VP", before + 6, g.Player(Race.Terrans).State.Points);
		}

		[Fact]
		[Trait("Rule", "LF-PLANET-04")]
		public void AMineOnAsteroidsNeedsAnAvailableGaiaformer()
		{
			// LF p.10: the Terrans start with one Gaiaformer (level 1 of Gaia Project). Refused when it is locked, when it stands
			// on the Transdim planet 1-10, when it is retired; the Bal T'aks' only one, turned into a Q.I.C., is in their Gaia
			// area. Accepted with the Terrans' Gaiaformer available
			ExpectRefusal(Start().Edit(Race.Terrans, state => state.Gaiaformers.ForEach(gf => (gf.Unlocked, gf.Available) = (false, false))), Race.Terrans);
			ExpectRefusal(Start().EditGame(game =>
			{
				var terrans = game.Players.Single(p => p.RaceId == Race.Terrans);
				var hex = game.BoardState.Map.Hexes.Single(h => h.Id == Transdim);
				hex.Buildings.Add(Building.Factory.Create(BuildingType.Gaiaformer, terrans, hex.Id, hex.PlanetType));
				var gaiaformer = terrans.State.Gaiaformers.Single(gf => gf.Unlocked);
				gaiaformer.Available = false;
				gaiaformer.OnHexId = hex.Id;
			}), Race.Terrans);
			ExpectRefusal(Start().Edit(Race.Terrans, state =>
			{
				var gaiaformer = state.Gaiaformers.Single(gf => gf.Unlocked);
				gaiaformer.Available = false;
				gaiaformer.Retired = true;
			}), Race.Terrans);
			var balTaks = StartBalTaks();
			balTaks.Play(Race.BalTaks, new ConversionsAction { Conversions = new List<Conversion> { Conversion.BalTaksGaiaformerToQic } });
			balTaks.Expect("Bal T'aks' Gaiaformer in the Gaia area", true, balTaks.Player(Race.BalTaks).State.Gaiaformers.Single(gf => gf.Unlocked).SpentInGaiaArea);
			ExpectRefusal(balTaks, Race.BalTaks);

			var g = Start();
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = Asteroids });
			g.Expect("structure on the asteroids", BuildingType.Mine, g.Hex(Asteroids).Buildings.Single().Type);

			var bal = StartBalTaks();
			bal.Play(Race.BalTaks, new ColonizePlanetAction { TargetHexId = Asteroids });
			bal.Expect("Bal T'aks' structure on the asteroids", BuildingType.Mine, bal.Hex(Asteroids).Buildings.Single().Type);

			static void ExpectRefusal(RuleGame game, Race race)
			{
				var refusal = game.Refuses(race, new ColonizePlanetAction { TargetHexId = Asteroids }, "available Gaiaformer");
				game.Expect("refused without an exception", true, refusal.Clean);
			}
		}

		[Fact]
		[Trait("Rule", "LF-PLANET-05")]
		public void TheGaiaformerUsedForAsteroidsIsGoneForTheRestOfTheGame()
		{
			// LF p.10: the Gaiaformer is not placed on the asteroids and cannot be used again: no Gaia project on 1-10 with it,
			// in this round or the next
			var g = Start();
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = Asteroids });

			var used = g.Player(Race.Terrans).State.Gaiaformers.Single(gf => gf.Unlocked);
			g.Expect("Gaiaformer retired", true, used.Retired);
			g.Expect("Gaiaformer available", false, used.Available);
			g.Expect("Gaiaformer's hex", null, used.OnHexId);
			g.Expect("structures on the asteroids", "Mine", string.Join(",", g.Hex(Asteroids).Buildings.Select(b => b.Type)));
			EndTurnUntilTurnOf(g, Race.Terrans);
			var gaiaProject = g.Refuses(Race.Terrans, new StartGaiaProjectAction { HexId = Transdim }, "gaiaformer");
			g.Expect("Gaia project refused without an exception", true, gaiaProject.Clean);

			g.SkipToRound(2);
			used = g.Player(Race.Terrans).State.Gaiaformers.Single(gf => gf.Unlocked);
			g.Expect("Gaiaformer retired in round 2", true, used.Retired);
			g.Expect("Gaiaformer available in round 2", false, used.Available);

			// A second Gaiaformer stands on 1-10, whose Gaia project has ended: the mine there brings it back, and the retired
			// one stays retired
			var two = Start().EditGame(game =>
			{
				var terrans = game.Players.Single(p => p.RaceId == Race.Terrans);
				var hex = game.BoardState.Map.Hexes.Single(h => h.Id == Transdim);
				hex.WasGaiaformed = true;
				hex.Buildings.Add(Building.Factory.Create(BuildingType.Gaiaformer, terrans, hex.Id, hex.PlanetType));
				var second = terrans.State.Gaiaformers.Single(gf => gf.Id == 1);
				(second.Unlocked, second.Available, second.OnHexId) = (true, false, hex.Id);
				terrans.State.Resources.Ores = 15;
				terrans.State.Resources.Credits = 15;
			});
			two.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = Asteroids });
			EndTurnUntilTurnOf(two, Race.Terrans);
			two.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = Transdim });

			var gaiaformers = two.Player(Race.Terrans).State.Gaiaformers;
			two.Expect("Gaiaformer 0 retired", true, gaiaformers.Single(gf => gf.Id == 0).Retired);
			two.Expect("Gaiaformer 0 available", false, gaiaformers.Single(gf => gf.Id == 0).Available);
			two.Expect("Gaiaformer 1 retired", false, gaiaformers.Single(gf => gf.Id == 1).Retired);
			two.Expect("Gaiaformer 1 available", true, gaiaformers.Single(gf => gf.Id == 1).Available);

			// The Bal T'aks with two Gaiaformers: one is retired by the asteroids, the other turned into a Q.I.C.; the Gaia phase
			// of round 2 brings back only the second
			var bal = StartBalTaks().Edit(Race.BalTaks, state =>
			{
				var second = state.Gaiaformers.Single(gf => gf.Id == 1);
				(second.Unlocked, second.Available) = (true, true);
			});
			bal.Play(Race.BalTaks, new ColonizePlanetAction { TargetHexId = Asteroids });
			bal.Play(Race.BalTaks, new ConversionsAction { Conversions = new List<Conversion> { Conversion.BalTaksGaiaformerToQic } });
			bal.SkipToRound(2);

			var balTaks = bal.Player(Race.BalTaks).State.Gaiaformers;
			bal.Expect("retired Bal T'aks Gaiaformer", "1", string.Join(",", balTaks.Where(gf => gf.Retired).Select(gf => gf.Id)));
			bal.Expect("available Bal T'aks Gaiaformers in round 2", "0", string.Join(",", balTaks.Where(gf => gf.Available).Select(gf => gf.Id)));
		}

		[Theory]
		[Trait("Rule", "LF-PLANET-06")]
		[InlineData(0, 0)]
		[InlineData(5, 7)]
		public void AMineOnAsteroidsCostsNoOreNoCreditsAndNoTerraforming(int ores, int credits)
		{
			// LF p.10: no terraforming and no build cost. Round 1's tile pays 2 VP a terraforming step: none are taken
			var g = Start()
				.EditGame(game => RoundTile(game, RoundScoringTileType.PointsPerTerraformingStep2))
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Ores = ores;
					state.Resources.Credits = credits;
				});
			var points = g.Player(Race.Terrans).State.Points;

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = Asteroids });

			var after = g.Player(Race.Terrans).State;
			g.Expect("Terrans' ore", ores, after.Resources.Ores);
			g.Expect("Terrans' credits", credits, after.Resources.Credits);
			g.Expect("Terrans' VP", points, after.Points);
		}

		[Fact]
		[Trait("Rule", "LF-PLANET-07")]
		public void AsteroidsAndProtoplanetsAreTheirOwnPlanetTypes()
		{
			// LF p.3, p.10: asteroids and protoplanets are two more types beside the seven standard ones, Gaia and the lost
			// planet. The protoplanet on I4-0 is reached with 2 Q.I.C. (range 5)
			var g = BuildOnAsteroidsThenOnTheProtoplanet(Start());
			g.Expect("Terrans' planet types", "Terra,Asteroids,Protoplanet", string.Join(",", g.Player(Race.Terrans).State.KnownPlanetTypes));

			var known = new[]
			{
				PlanetType.Terra, PlanetType.Swamp, PlanetType.Desert, PlanetType.Oxide, PlanetType.Titanium, PlanetType.Volcanic,
				PlanetType.Ice, PlanetType.Gaia, PlanetType.LostPlanet,
			};
			var all = Start()
				.Edit(Race.Terrans, state => state.KnownPlanetTypes = known.ToList())
				.EditGame(game => game.BoardState.ScoringBoard.FinalScoring1.Id = FinalScoringTileType.KnownPlanetTypes);
			BuildOnAsteroidsThenOnTheProtoplanet(all);

			var terransId = all.Player(Race.Terrans).Id;
			all.Expect("Terrans' count on the planet types tile", 11,
				all.Game.BoardState.ScoringBoard.FinalScoring1.Players.Single(p => p.PlayerId == terransId).Count);
		}

		[Fact]
		[Trait("Rule", "LF-PLANET-08")]
		public void AMineOnANewPlanetIsOtherwiseANormalMine()
		{
			// LF p.10, RB p.11: the asteroids on 12b-1 are 3 spaces from 3-16, and the Terrans' range is 1: refused without a
			// Q.I.C., built with one, which is spent. RB p.17: the Xenos' trading station on 3-18 (placed there), 2 spaces away, is
			// offered its 2 power. RB p.24: round 1's tile pays 2 VP for the mine
			var g = RuleGame.StartLostFleet(Race.Terrans, Race.Xenos).SkipSetupWithDefaults()
				.EditGame(game => RoundTile(game, RoundScoringTileType.PointsPerMine2))
				.PlaceBuilding(Race.Xenos, "3-18", BuildingType.TradingStation)
				.Edit(Race.Terrans, state => state.Resources.Qic = 0);
			var refusal = g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = FarAsteroids }, "range");
			g.Expect("refused without an exception", true, refusal.Clean);

			g.Edit(Race.Terrans, state => state.Resources.Qic = 1);
			var points = g.Player(Race.Terrans).State.Points;
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = FarAsteroids });

			g.Expect("structure on 12b-1", BuildingType.Mine, g.Hex(FarAsteroids).Buildings.Single().Type);
			g.Expect("Terrans' Q.I.C.", 0, g.Player(Race.Terrans).State.Resources.Qic);
			g.Expect("Terrans' VP", points + 2, g.Player(Race.Terrans).State.Points);
			g.Expect("power offered to the Xenos", 2, (g.Player(Race.Xenos).Actions.PendingDecision as ChargePowerDecision)?.Amount);
		}

		[Fact]
		[Trait("Rule", "LF-PLANET-08")]
		public void AMineOnAsteroidsCanFollowTheBoostersThreeRange()
		{
			// LF p.10, RB p.23: the asteroids on 12b-1 are 3 spaces from 3-16, out of the Terrans' range of 1 and within the 4 of
			// booster 5's action. With it the mine is built, the Gaiaformer retired and the one Q.I.C. kept
			var g = RuleGame.StartLostFleet(Race.Terrans, Race.Xenos)
				.EditGame(game => game.BoardState.RoundBoosters.AvailableRoundBooster = new[]
					{
						RoundBoosterType.BoostRangeGainPower, RoundBoosterType.GainOreGainKnowledge, RoundBoosterType.GainCreditsGainQic,
						RoundBoosterType.GainPowerTokensGainOre, RoundBoosterType.TerraformActionGainCredits,
					}
					.Select(id => new RoundBoosters.RoundBoosterTile { Id = id })
					.ToArray())
				.SkipSetup(
					new Dictionary<Race, string[]>
					{
						[Race.Terrans] = new[] { "1-7", "3-16" },
						[Race.Xenos] = new[] { "1-8", "2-10", "3-18" },
					},
					new Dictionary<Race, RoundBoosterType>
					{
						[Race.Terrans] = RoundBoosterType.BoostRangeGainPower,
						[Race.Xenos] = RoundBoosterType.GainOreGainKnowledge,
					})
				.Edit(Race.Terrans, state => state.Resources.Qic = 0);
			var refusal = g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = FarAsteroids }, "range");
			g.Expect("refused without an exception", true, refusal.Clean);

			g.Edit(Race.Terrans, state => state.Resources.Qic = 1);
			g.Play(Race.Terrans, new UseRoundBoosterAction());
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = FarAsteroids });

			var terrans = g.Player(Race.Terrans).State;
			g.Expect("structure on 12b-1", BuildingType.Mine, g.Hex(FarAsteroids).Buildings.Single().Type);
			g.Expect("Terrans' retired Gaiaformers", 1, terrans.Gaiaformers.Count(gf => gf.Retired));
			g.Expect("Terrans' Q.I.C.", 1, terrans.Resources.Qic);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheLantidsBesideAnotherPlayersMineOnANewPlanetBuildAsOnAnyOther()
		{
			// The author's call: the Lantids' mine on a planet the Xenos colonized is the base game's on the new planets too. On
			// the asteroids I2-0, next to the Lantids' 3-16: the mine's 1 ore and 2 credits, no Gaiaformer needed or retired. On
			// the protoplanet I4-0 (a Lantids mine placed on 5outlined-0): no 6 VP, no new planet type. Round 1's tile scores
			// trading stations
			var g = RuleGame.StartLostFleet(Race.Lantids, Race.Xenos).SkipSetupWithDefaults()
				.EditGame(game => RoundTile(game, RoundScoringTileType.PointsPerTradingStation3))
				.PlaceBuilding(Race.Xenos, Asteroids, BuildingType.Mine)
				.PlaceBuilding(Race.Xenos, Protoplanet, BuildingType.Mine)
				.PlaceBuilding(Race.Lantids, NextToProtoplanet, BuildingType.Mine)
				.Edit(Race.Lantids, state =>
				{
					state.Gaiaformers.ForEach(gf => (gf.Unlocked, gf.Available) = (false, false));
					state.Resources.Ores = 1;
					state.Resources.Credits = 2;
				});

			g.Play(Race.Lantids, new ColonizePlanetAction { TargetHexId = Asteroids });

			var lantids = g.Player(Race.Lantids).State;
			g.Expect("Lantids' ore", 0, lantids.Resources.Ores);
			g.Expect("Lantids' credits", 0, lantids.Resources.Credits);
			g.Expect("Lantids' retired Gaiaformers", 0, lantids.Gaiaformers.Count(gf => gf.Retired));
			g.Expect("Lantids know asteroids", false, lantids.KnownPlanetTypes.Contains(PlanetType.Asteroids));

			EndTurnUntilTurnOf(g, Race.Lantids);
			g.Edit(Race.Lantids, state =>
			{
				state.Resources.Ores = 1;
				state.Resources.Credits = 2;
			});
			var points = g.Player(Race.Lantids).State.Points;
			g.Play(Race.Lantids, new ColonizePlanetAction { TargetHexId = Protoplanet });

			lantids = g.Player(Race.Lantids).State;
			g.Expect("Lantids' ore after the protoplanet", 0, lantids.Resources.Ores);
			g.Expect("Lantids' credits after the protoplanet", 0, lantids.Resources.Credits);
			g.Expect("Lantids' VP", points, lantids.Points);
			g.Expect("Lantids know protoplanets", false, lantids.KnownPlanetTypes.Contains(PlanetType.Protoplanet));
		}

		[Fact]
		[Trait("Rule", "LF-PLANET-12")]
		public void AMineThatFollowsFreeTerraformingStepsCannotGoOnAsteroids()
		{
			// Owner ruling 2026-12-03: asteroids take no terraforming, so the mine of a terraforming action cannot go there, exactly
			// as it cannot go on a Gaia planet. The Terrans' Gaiaformer is available and the mine is in range, so only the steps
			// are the reason for the refusal
			var g = Start().Edit(Race.Terrans, state => state.TempTerraformationSteps = 1);

			var refusal = g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = Asteroids }, "Asteroids take no terraforming");

			g.Expect("refused without an exception", true, refusal.Clean);
		}

		private static RuleGame Start() => RuleGame.StartLostFleet(Race.Terrans, Race.Ivits).SkipSetupWithDefaults();

		/// <summary>The Bal T'aks first, beside the Terrans, with their starting Gaiaformer and a mine placed on 4-0, next to I2-0.</summary>
		private static RuleGame StartBalTaks() =>
			RuleGame.StartLostFleet(Race.BalTaks, Race.Terrans).SkipSetupWithDefaults().PlaceBuilding(Race.BalTaks, "4-0", BuildingType.Mine);

		/// <summary>The Terrans build on I2-0, then, in their next turn, on I4-0 with 2 Q.I.C. for the range.</summary>
		private static RuleGame BuildOnAsteroidsThenOnTheProtoplanet(RuleGame g)
		{
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = Asteroids });
			EndTurnUntilTurnOf(g, Race.Terrans);
			g.Edit(Race.Terrans, state =>
			{
				state.Resources.Qic = 2;
				state.Resources.Ores = 15;
				state.Resources.Credits = 10;
			});
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = Protoplanet });
			return g;
		}

		/// <summary>
		/// Ends the turn that is being played and plays on to the race's next turn: power offers declined, turns ended, the
		/// other players passing with a free booster.
		/// </summary>
		private static void EndTurnUntilTurnOf(RuleGame g, Race race)
		{
			while (true)
			{
				var active = g.ActiveRace;
				var decision = g.Player(active).Actions.PendingDecision;
				if (active == race && decision == null)
				{
					return;
				}
				g.Play(active, decision switch
				{
					null => Pass(FreeBooster(g)),
					ChargePowerDecision => new ChargePowerAction { Accepted = false },
					PerformConversionOrPassTurnDecision => new PassTurnAction(),
					_ => throw new InvalidOperationException($"No answer to {active}'s {decision.Type} decision"),
				});
			}
		}

		private static void RoundTile(GaiaProject.Engine.Model.GaiaProjectGame game, RoundScoringTileType tile)
		{
			game.BoardState.ScoringBoard.ScoringTiles.Single(t => t.RoundNumber == 1).Id = tile;
		}
	}
}
