using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Model;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// Where the Automa builds a mine on the Lost Fleet's new planets (LF p.12): in its terraforming tie-break the asteroids
	/// count as 2 steps and a protoplanet as 3. The games are solo games of Xenos against a Terrans Automa on the solo board
	/// of Boards.LostFleet, as creation leaves them; for the Terrans (home Terra) Oxide is 1 step, Volcanic 2 and Desert 3
	/// (RB p.12). Each position leaves exactly two empty planets in the range of the Automa's one mine, the person's mine at
	/// the same distance from both, and final scoring tiles that prefer no planet.
	/// The spaces used: the asteroids on I2-0, next to the Automa's mine on 4-0 and 2 spaces from the planet 3-18; the
	/// protoplanet on I4-0, next to the Automa's mine on 5outlined-0 and 2 spaces from the Volcanic planet 1-17; the person's
	/// mines on 3-6 and on 1-6, 3 spaces from both candidates of their position.
	/// </summary>
	public class AutomaNewPlanetsTests
	{
		private const string Asteroids = "I2-0";
		private const string Protoplanet = "I4-0";

		// A mine card at range 2 whose tie-break reads the top final scoring tile
		private static readonly DecisionCard MineCard = AutomaCards.Get(6);

		// A support card at range 2 whose tie-break reads no final scoring tile
		private static readonly DecisionCard SupportCard = AutomaCards.Get(4);

		[Fact]
		[Trait("Rule", "LF-PLANET-09")]
		public void TheAutomaCountsAsteroidsAsTwoStepsAndProtoplanetsAsThree()
		{
			// LF p.12: asteroids (2 steps) before a Desert planet (3 steps)
			var g = Arrange("4-0", "3-6", (Asteroids, PlanetType.Asteroids), ("3-18", PlanetType.Desert));
			g.Expect("the Automa's mine beside a 3-step planet", Asteroids, AutomaChoices.ChooseMine(g.Game, MineCard)?.HexId);

			// An Oxide planet (1 step) before the asteroids (2 steps)
			g = Arrange("4-0", "3-6", (Asteroids, PlanetType.Asteroids), ("3-18", PlanetType.Oxide));
			g.Expect("the Automa's mine beside a 1-step planet", "3-18", AutomaChoices.ChooseMine(g.Game, MineCard)?.HexId);

			// A Volcanic planet (2 steps) before the protoplanet (3 steps)
			g = Arrange("5outlined-0", "1-6", (Protoplanet, PlanetType.Protoplanet), ("1-17", PlanetType.Volcanic));
			g.Expect("the Automa's mine beside a protoplanet", "1-17", AutomaChoices.ChooseMine(g.Game, MineCard)?.HexId);
		}

		[Fact]
		[Trait("Rule", "LF-PLANET-09")]
		public void TheAutomasMineOnANewPlanetIsBuiltWithoutGaiaformerOrVictoryPoints()
		{
			// LF p.12: the Automa pays nothing and retires nothing, so its mine on the asteroids retires none of its Gaiaformers
			// and its mine on the protoplanet scores none of a person's 6 VP. The step is applied as an Automa turn applies it
			BuildsItsMineOn(Arrange("4-0", "3-6", (Asteroids, PlanetType.Asteroids), ("3-18", PlanetType.Desert)), Asteroids, PlanetType.Asteroids);
			BuildsItsMineOn(Arrange("5outlined-0", "1-6", (Protoplanet, PlanetType.Protoplanet), ("1-17", PlanetType.Volcanic)), Protoplanet, PlanetType.Protoplanet);
		}

		/// <summary>
		/// Not a rule of this part: the Automa's mine far from its own buildings (a satellite beside it) on a Transdim planet (a
		/// Gaia planet at once), the two arms of the step that the mines above do not take. Expected values are Engine.Test's.
		/// </summary>
		[Fact]
		[Trait("Kind", "Other")]
		public void TheAutomasMineOnATransdimPlanetFarFromItsOwnBuildingsAddsASatelliteAndTurnsGaia()
		{
			var g = Arrange("4-0", "3-6", (Asteroids, PlanetType.Asteroids), ("3-18", PlanetType.Desert));
			var before = g.Game.GetPlayer(PlayerInGame.AutomaId).State.Buildings.Satellites;

			// 1-10 is made the Transdim planet the test needs
			g.EditGame(game => game.BoardState.Map.Hexes.Single(h => h.Id == "1-10").PlanetType = PlanetType.Transdim);
			g.EditGame(game => AutomaStepApplier.Apply(game, new BuildMineStep("1-10"), actionId: 1));

			var automa = g.Game.GetPlayer(PlayerInGame.AutomaId).State;
			g.Expect("the Automa's satellites after a mine far from its buildings", before + 1, automa.Buildings.Satellites);
			g.Expect("1-10 turned Gaia", true, g.Hex("1-10").WasGaiaformed);
			g.Expect("the Automa's Gaia planets", 1, automa.GaiaPlanets);
		}

		/// <summary>
		/// Not a rule test of .rulebook/: the Automa rulebook is not in the repository, so the expected values follow the Automa
		/// spec's reading of it and of the Geodens' faction card (docs/superpowers/specs/2026-11-29-automa-solo-design.md,
		/// "Build a mine" step 4: "A Transdim planet becomes a Gaia planet at once"; the faction cards: the Geodens score 2 VP
		/// more after a mine that is the Automa's first on its planet type) and RB p.11 (a transformed Transdim planet is a
		/// Gaia planet). So the planned turn counts a mine on a Transdim planet as one on a Gaia planet. Card 6 is the action
		/// (Build a mine, 3 VP) and card 4 the support (range 2, no final tile); the Transdim planet on 3-18 is the only empty
		/// planet in range.
		/// </summary>
		[Fact]
		[Trait("Kind", "Other")]
		public void TheGeodensAutomasMineOnATransdimPlanetCountsAsAGaiaPlanet()
		{
			var g = Arrange(Race.Geodens, "4-0", "3-6", ("3-18", PlanetType.Transdim));

			// No Gaia planet yet: a new planet type, so the Geodens' 2 VP come with the card's 3
			var plan = AutomaPlanner.PlanCardTurn(g.Game, MineCard, SupportCard);
			Assert.Equal(new AutomaStep[] { new BuildMineStep("3-18") }, plan.Steps);
			g.Expect("the VP of the Automa's first Gaia planet", "3 card 6, 2 Geodens ability", Vp(plan));

			// A Gaia planet already colonized: the Transdim planet is no new planet type, so only the card's 3
			g.Edit(Race.Geodens, state => state.KnownPlanetTypes.Add(PlanetType.Gaia));
			plan = AutomaPlanner.PlanCardTurn(g.Game, MineCard, SupportCard);
			Assert.Equal(new AutomaStep[] { new BuildMineStep("3-18") }, plan.Steps);
			g.Expect("the VP of the Automa's second Gaia planet", "3 card 6", Vp(plan));
		}

		private static string Vp(AutomaTurnPlan plan) => string.Join(", ", plan.Vp.Select(v => $"{v.Points} {v.Source}"));

		private static void BuildsItsMineOn(RuleGame g, string hexId, PlanetType type)
		{
			var before = g.Game.GetPlayer(PlayerInGame.AutomaId).State;
			g.Expect($"the Automa knows {type} before its mine", false, before.KnownPlanetTypes.Contains(type));

			g.EditGame(game => AutomaStepApplier.Apply(game, new BuildMineStep(hexId), actionId: 1));

			var automa = g.Game.GetPlayer(PlayerInGame.AutomaId).State;
			g.Expect($"the Automa's structure on {hexId}", "Mine",
				string.Join(",", g.Hex(hexId).Buildings.Where(b => b.PlayerId == PlayerInGame.AutomaId).Select(b => b.Type)));
			g.Expect($"the Automa knows {type} after its mine", true, automa.KnownPlanetTypes.Contains(type));
			g.Expect($"the Automa's retired Gaiaformers after its mine on {hexId}", 0, automa.Gaiaformers.Count(gf => gf.Retired));
			g.Expect($"the Automa's VP after its mine on {hexId}", before.Points, automa.Points);
		}

		/// <summary>
		/// The Automa's one mine and the person's one mine, the candidates given their planet types and every other hex in the
		/// mine card's range of the Automa's mine emptied of its planet.
		/// </summary>
		private static RuleGame Arrange(string automaMine, string personMine, params (string HexId, PlanetType Type)[] candidates) =>
			Arrange(Race.Terrans, automaMine, personMine, candidates);

		private static RuleGame Arrange(Race automa, string automaMine, string personMine, params (string HexId, PlanetType Type)[] candidates)
		{
			var g = RuleGame.StartLostFleetSolo(Race.Xenos, automa)
				.PlaceBuilding(automa, automaMine, BuildingType.Mine)
				.PlaceBuilding(Race.Xenos, personMine, BuildingType.Mine)
				.EditGame(game =>
				{
					var hexes = game.BoardState.Map.Hexes;
					var mine = hexes.Single(h => h.Id == automaMine);
					foreach (var hex in hexes.Where(h => h.Id != automaMine && AutomaSelection.Distance(h, mine) <= MineCard.Range))
					{
						var candidate = candidates.Where(c => c.HexId == hex.Id).ToList();
						hex.PlanetType = candidate.Count == 1 ? candidate[0].Type : null;
					}
					// Neither tile prefers a planet in the Automa's tie-break
					game.BoardState.ScoringBoard.FinalScoring1.Id = FinalScoringTileType.Satellites;
					game.BoardState.ScoringBoard.FinalScoring2.Id = FinalScoringTileType.BuildingsInAFederation;
				});
			var person = g.Hex(personMine);
			foreach (var (hexId, _) in candidates)
			{
				g.Expect($"distance from the person's mine to {hexId}", 3, AutomaSelection.Distance(person, g.Hex(hexId)));
			}
			return g;
		}
	}
}
