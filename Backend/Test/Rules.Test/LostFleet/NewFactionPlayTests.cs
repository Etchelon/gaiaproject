using System;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Board.Map;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Races.RaceSteps;
using static Rules.Test.Scenario.RuleSteps;
using static Rules.Test.Scoring.ScoringSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The four new factions in play (LF p.13; LF art Races/Boards_original): what a mine costs them and what their income is.
	/// Each game is on the board of Boards.LostFleet in round 1, the new faction playing first against the Terrans, after the
	/// setup's defaults. Terraforming is at level 0, so a step costs 3 ore (RB p.11); a mine costs 2 credits and 1 ore, as the
	/// boards print the base costs (LF art Races/Boards_original).
	/// </summary>
	public class NewFactionPlayTests
	{
		private static readonly PlanetType[] StandardTypes =
		{
			PlanetType.Terra, PlanetType.Swamp, PlanetType.Desert, PlanetType.Oxide, PlanetType.Titanium, PlanetType.Volcanic, PlanetType.Ice,
		};

		public static TheoryData<PlanetType> StandardPlanets()
		{
			var data = new TheoryData<PlanetType>();
			foreach (var type in StandardTypes)
			{
				data.Add(type);
			}
			return data;
		}

		[Theory]
		[Trait("Rule", "LF-FACTION-11")]
		[MemberData(nameof(StandardPlanets))]
		public void TheDarkaniansTerraformAnyStandardPlanetInOneStep(PlanetType type)
		{
			// LF p.13: 1 step to any standard planet, 3 ore, then the mine's 1 ore and 2 credits. With 3 ore the mine is refused:
			// the step leaves none for the mine
			ExpectAMineCosts(Race.Darkanians, type, ore: 4, credits: 2, qic: 0);
			ExpectRefusedWith(Race.Darkanians, type, ore: 3, qic: 4, cause: "required 1 ores");
		}

		[Theory]
		[Trait("Rule", "LF-FACTION-12")]
		[MemberData(nameof(StandardPlanets))]
		public void TheSpaceGiantsTerraformAnyStandardPlanetInTwoSteps(PlanetType type)
		{
			// LF p.13: 2 steps to any standard planet, 6 ore, then the mine's 1 ore and 2 credits. With 6 ore the mine is refused:
			// the steps leave none for the mine
			ExpectAMineCosts(Race.SpaceGiants, type, ore: 7, credits: 2, qic: 0);
			ExpectRefusedWith(Race.SpaceGiants, type, ore: 6, qic: 4, cause: "required 1 ores");
		}

		[Theory]
		[Trait("Rule", "LF-FACTION-13")]
		[InlineData(Race.Darkanians, 2)]
		[InlineData(Race.Tinkeroids, 2)]
		[InlineData(Race.SpaceGiants, 2)]
		[InlineData(Race.Moweyds, 1)]
		public void AGaiaPlanetCostsTwoQicButToTheMoweyds(Race race, int qic)
		{
			// LF p.13 and LF art Races/Boards_original: 2 Q.I.C. for the Darkanians, the Tinkeroids and the Space Giants; the
			// Moweyds' board prints the base game's 1. Then the mine's 1 ore and 2 credits
			ExpectAMineCosts(race, PlanetType.Gaia, ore: 1, credits: 2, qic: qic);
			if (qic > 1)
			{
				ExpectRefusedWith(race, PlanetType.Gaia, ore: 20, qic: 1, cause: $"required {qic} qic");
			}
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void AsteroidsAndProtoplanetsCostANewFactionWhatTheyCostAnyFaction()
		{
			// LF p.10, for every faction (LF p.7: "just like the other factions"): a protoplanet takes 3 steps, 9 ore, then the
			// mine's 1 ore and 2 credits, and gives 6 VP. Round 1's tile scores trading stations, so the mine scores nothing else
			var darkanians = InRound1(Race.Darkanians);
			WithRoundTile(darkanians, RoundScoringTileType.PointsPerTradingStation3);
			var protoplanet = ColonizableFrom(darkanians, Race.Darkanians, PlanetType.Protoplanet);
			darkanians.Edit(Race.Darkanians, state => (state.Resources.Ores, state.Resources.Credits, state.Resources.Qic) = (20, 20, 4));
			var points = darkanians.Player(Race.Darkanians).State.Points;
			var knowledge = darkanians.Player(Race.Darkanians).State.Resources.Knowledge;
			darkanians.Play(Race.Darkanians, MineOn(protoplanet));
			ExpectResources(darkanians, Race.Darkanians, ore: 10, credits: 18, knowledge: knowledge, qic: 4);
			darkanians.Expect("Darkanians' VP", points + 6, darkanians.Player(Race.Darkanians).State.Points);

			// A mine on asteroids retires an available Gaiaformer; the Space Giants start with none (Gaia Project at level 0)
			var giants = InRound1(Race.SpaceGiants);
			var asteroids = ColonizableFrom(giants, Race.SpaceGiants, PlanetType.Asteroids);
			var refusal = giants.Refuses(Race.SpaceGiants, MineOn(asteroids), "available Gaiaformer");
			giants.Expect("refused without an exception", true, refusal.Clean);
			giants.Edit(Race.SpaceGiants, state =>
			{
				var gaiaformer = state.Gaiaformers.First();
				(gaiaformer.Unlocked, gaiaformer.Available) = (true, true);
			});
			giants.Play(Race.SpaceGiants, MineOn(asteroids));
			giants.Expect("structure on the asteroids", BuildingType.Mine, giants.Hex(asteroids).Buildings.Single().Type);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-06")]
		public void ANewFactionsIncomeIsItsBoards()
		{
			// LF art Races/Boards_original; RB p.10: 1 ore and 1 knowledge printed, 1 ore for the first mine; the booster gives 2
			// credits (RB p.5). The Darkanians' Economy at level 1 gives 2 credits and 1 power, the Tinkeroids' Science at level 1
			// 1 knowledge. The Tinkeroids' structure is their institute: no mine, and 4 power and 1 power token (12 tokens before,
			// all in area I)
			ExpectIncome(Race.Darkanians, new IncomeGained(Ore: 2, Credits: 4, Knowledge: 1, Qic: 0, PowerCharged: 1), tokens: 12);
			ExpectIncome(Race.Tinkeroids, new IncomeGained(Ore: 1, Credits: 2, Knowledge: 2, Qic: 0, PowerCharged: 4), tokens: 13);
			ExpectIncome(Race.Moweyds, new IncomeGained(Ore: 2, Credits: 2, Knowledge: 1, Qic: 0, PowerCharged: 0), tokens: 12);
			ExpectIncome(Race.SpaceGiants, new IncomeGained(Ore: 2, Credits: 2, Knowledge: 1, Qic: 0, PowerCharged: 0), tokens: 12);
		}

		[Theory]
		[Trait("Rule", "LF-FACTION-07")]
		[InlineData(Race.Darkanians, 4)]
		[InlineData(Race.Moweyds, 4)]
		[InlineData(Race.SpaceGiants, 6)]
		public void TheInstitutesIncome(Race race, int power)
		{
			// LF art Races/Boards_original: the institute's income is 4 power and 1 power token, the Space Giants' 6 power and 1
			// power token. The same game without the institute gives the rest of the income
			var without = InRound1(race);
			var withInstitute = InRound1(race);
			withInstitute.PlaceBuilding(race, FreePlanet(withInstitute), BuildingType.PlanetaryInstitute);

			var added = IncomeOfNextRound(withInstitute, race, RoundBoosterType.TerraformActionGainCredits)
				.Minus(IncomeOfNextRound(without, race, RoundBoosterType.TerraformActionGainCredits));

			withInstitute.Expect($"{race} income of the institute", new IncomeGained(0, 0, 0, 0, power), added);
			withInstitute.Expect($"{race} power tokens the institute adds", 1, Tokens(withInstitute, race) - Tokens(without, race));
		}

		private static RuleGame InRound1(Race race) => RuleGame.StartLostFleet(race, Race.Terrans).SkipSetupWithDefaults();

		/// <summary>
		/// The faction builds a mine on a planet of the type, with 20 ore, 20 credits and 4 Q.I.C., and spends what is given.
		/// </summary>
		private static void ExpectAMineCosts(Race race, PlanetType type, int ore, int credits, int qic)
		{
			var g = InRound1(race);
			var target = ColonizableFrom(g, race, type);
			g.Edit(race, state => (state.Resources.Ores, state.Resources.Credits, state.Resources.Qic) = (20, 20, 4));
			var knowledge = g.Player(race).State.Resources.Knowledge;

			g.Play(race, MineOn(target));

			g.Expect($"structure on the {type} planet", BuildingType.Mine, g.Hex(target).Buildings.Single().Type);
			ExpectResources(g, race, ore: 20 - ore, credits: 20 - credits, knowledge: knowledge, qic: 4 - qic);
		}

		/// <summary>
		/// The faction, with the ore and Q.I.C. given and 20 credits, is refused a mine on a planet of the type, cleanly, for the
		/// cause given (the resource it lacks).
		/// </summary>
		private static void ExpectRefusedWith(Race race, PlanetType type, int ore, int qic, string cause)
		{
			var g = InRound1(race);
			var target = ColonizableFrom(g, race, type);
			g.Edit(race, state => (state.Resources.Ores, state.Resources.Credits, state.Resources.Qic) = (ore, 20, qic));

			var refusal = g.Refuses(race, MineOn(target), cause);

			g.Expect($"{race} refused a mine on the {type} planet without an exception", true, refusal.Clean);
		}

		private static void ExpectIncome(Race race, IncomeGained expected, int tokens)
		{
			var g = InRound1(race);
			var income = IncomeOfNextRound(g, race, RoundBoosterType.TerraformActionGainCredits);
			g.Expect($"{race} income of round 2", expected, income);
			g.Expect($"{race} power tokens after the income", tokens, Tokens(g, race));
		}

		/// <summary>
		/// A free planet of the type with, beside it, a free planet where the faction's mine is put: the target is then in range
		/// 1, which needs no Q.I.C. The board only chooses the hexes; no expected value is read from it. A free planet of any
		/// other type beside any target is preferred; only when there is no other planet does a Transdim planet serve, as one
		/// the faction turned into a Gaia planet (RB p.11), which a mine may stand on.
		/// </summary>
		internal static string ColonizableFrom(RuleGame g, Race race, PlanetType type)
		{
			var hexes = g.Game.BoardState.Map.Hexes;
			var pair = hexes
				.Where(target => target.PlanetType == type && target.Buildings.Count == 0)
				.SelectMany(target => hexes
					.Where(from => from.PlanetType is { } fromType && fromType != PlanetType.LostPlanet
						&& from.Buildings.Count == 0 && MapService.Distance(target, from) == 1)
					.Select(from => (target: target.Id, from: from.Id, gaiaformed: from.PlanetType == PlanetType.Transdim)))
				.OrderBy(candidate => candidate.gaiaformed)
				.FirstOrDefault();
			if (pair.target == null)
			{
				throw new InvalidOperationException($"The board has no free {type} planet beside another free planet");
			}
			if (pair.gaiaformed)
			{
				g.EditGame(game => game.BoardState.Map.Hexes.Single(h => h.Id == pair.from).WasGaiaformed = true);
			}
			g.PlaceBuilding(race, pair.from, BuildingType.Mine);
			return pair.target;
		}

		private static string FreePlanet(RuleGame g)
		{
			return g.Game.BoardState.Map.Hexes
				.First(h => h.PlanetType is { } type && StandardTypes.Contains(type) && h.Buildings.Count == 0)
				.Id;
		}
	}
}
