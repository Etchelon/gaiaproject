using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The Lost Fleet's final scoring tiles in the Automa's "Build a Mine" tiebreak 3b (LF p.12's table): "most asteroids"
	/// prefers (i) asteroid planets, then (ii) the planets closest to an uncolonized asteroid; "most deep space sectors"
	/// prefers (i) planets in deep space sectors where the Automa has no colonized planet yet, then (ii) the planets closest
	/// to an uncolonized planet in such a sector. The tile is read from the slot the support card names (Automa spec §5).
	/// The games are solo games of Xenos against a Terrans Automa on the solo board of Boards.LostFleet, as creation leaves
	/// them; for the Terrans (home Terra) Oxide is 1 step and Desert 3 (RB p.12), the asteroids 2 (LF p.12). Every rule test
	/// expects a planet that the base chain (steps, the person's distance, direction) would not pick, and each has a
	/// control where the base chain decides.
	/// The spaces used (distances are AutomaSelection.Distance):
	/// - the asteroid tile: the Automa's mine on 4-0, the person's on 3-6. In range 2 of 4-0: I2-0 (an asteroid space),
	///   3-18 and 1-10, all 3 spaces from 3-6. 1-10 comes first in board order, so direction right picks it. Outside the
	///   range: the asteroid spaces 12b-1 (5 from 1-10, 2 from 3-18), I6-0 (4 from 1-10, 6 from 3-18) and 11a-1 (6 from
	///   1-10, 5 from 3-18);
	/// - the deep space tile, (i): the Automa's mine on 3-18, the person's on 4-15. In range 2 of 3-18: 12b-0 on the deep
	///   space tile 12b and 4-4 on a space sector, both 3 spaces from 4-15. A second Automa mine on 13a-2, of the deep space
	///   tile 13a, reaches 13a-1, 3 spaces from 4-15, which comes before 4-4 and 12b-0 in board order;
	/// - the deep space tile, (ii): the Automa's mine on 4-0, the person's on 3-6, the candidates 1-10 and 3-18 as above.
	///   Outside the range: 12b-2 on the deep space tile 12b (5 from 1-10, 2 from 3-18). A second Automa mine on 12b-1
	///   reaches 12b-2.
	/// </summary>
	public class AutomaFinalTileTests
	{
		private const string AsteroidMine = "4-0";
		private const string AsteroidPerson = "3-6";
		private const string Asteroids = "I2-0";

		// Range 2 of 4-0, 3 spaces from 3-6; X comes first in board order
		private const string X = "1-10";
		private const string Y = "3-18";

		private const string DeepMine = "3-18";
		private const string DeepPerson = "4-15";
		private const string DeepCandidate = "12b-0";
		private const string SpaceCandidate = "4-4";

		// A planet of the deep space tile 13a for a second Automa mine, and the planet of that tile it reaches
		private const string SecondDeepMine = "13a-2";
		private const string DeepCandidateWithTheAutoma = "13a-1";

		// Outside range 2 of 4-0: the planets the (ii) tests aim at
		private const string FarAsteroid = "12b-1";
		private const string ColonizedAsteroid = "I6-0";
		private const string OtherFarAsteroid = "11a-1";
		private const string FarDeepPlanet = "12b-2";

		// Card 6: range 2, final tile top, direction right. Card 2: range 2, final tile bottom, direction right. Card 4: range
		// 2, no final tile, direction left (Automa spec §1)
		private static readonly DecisionCard TopRight = AutomaCards.Get(6);
		private static readonly DecisionCard BottomRight = AutomaCards.Get(2);
		private static readonly DecisionCard NoTileLeft = AutomaCards.Get(4);

		[Fact]
		[Trait("Rule", "LF-AUTOMA-02")]
		public void TheAsteroidTilePrefersAsteroids()
		{
			var g = AsteroidOrOxide(FinalScoringTileType.Asteroids, FinalScoringTileType.Satellites);
			// LF p.12, (i): the asteroids, though the Oxide planet takes one step fewer
			g.Expect("the Automa's mine with the asteroid tile on top and a top card", Asteroids, Mine(g, TopRight));
		}

		[Fact]
		[Trait("Rule", "LF-AUTOMA-02")]
		public void TheAsteroidTileInTheBottomSlotIsReadByABottomCard()
		{
			var g = AsteroidOrOxide(FinalScoringTileType.Satellites, FinalScoringTileType.Asteroids);
			g.Expect("the Automa's mine with the asteroid tile at the bottom and a bottom card", Asteroids, Mine(g, BottomRight));
		}

		[Fact]
		[Trait("Rule", "LF-AUTOMA-02")]
		public void AnAsteroidTileTheCardDoesNotNameChangesNothing()
		{
			// The tile is read only from the slot the card names (Automa spec §5); then 3c: 1 step before 2
			var g = AsteroidOrOxide(FinalScoringTileType.Satellites, FinalScoringTileType.Asteroids);
			g.Expect("the Automa's mine with the asteroid tile at the bottom and a top card", Y, Mine(g, TopRight));

			g = AsteroidOrOxide(FinalScoringTileType.Asteroids, FinalScoringTileType.Satellites);
			g.Expect("the Automa's mine with the asteroid tile on top and a card naming no tile", Y, Mine(g, NoTileLeft));
		}

		[Fact]
		[Trait("Rule", "LF-AUTOMA-02")]
		public void WithoutAsteroidsInRangeThePlanetNearestAnUncolonizedAsteroidIsPreferred()
		{
			var g = OxidesBesideAnAsteroid(FinalScoringTileType.Asteroids, FinalScoringTileType.Satellites);
			// LF p.12, (ii): Y is nearer the uncolonized asteroid, though direction right would pick X
			g.Expect("the Automa's mine with the asteroid tile on top and no asteroid in range", Y, Mine(g, TopRight));
		}

		[Fact]
		[Trait("Rule", "LF-AUTOMA-02")]
		public void WithoutAsteroidsInRangeAndTheTileNotNamedDirectionDecides()
		{
			var g = OxidesBesideAnAsteroid(FinalScoringTileType.Satellites, FinalScoringTileType.Asteroids);
			// Equal steps and equal distances to the person: direction right picks the first in board order
			g.Expect("the Automa's mine with the asteroid tile at the bottom and a top card", X, Mine(g, TopRight));
		}

		[Fact]
		[Trait("Rule", "LF-AUTOMA-02")]
		public void AColonizedAsteroidIsNoTarget()
		{
			var g = Arrange(new[] { AsteroidMine }, AsteroidPerson, FinalScoringTileType.Asteroids, FinalScoringTileType.Satellites,
					(X, PlanetType.Oxide), (Y, PlanetType.Oxide), (ColonizedAsteroid, PlanetType.Asteroids), (OtherFarAsteroid, PlanetType.Asteroids))
				.PlaceBuilding(Race.Xenos, ColonizedAsteroid, BuildingType.Mine);
			ExpectOxidesInRange(g);
			ExpectDistance(g, X, ColonizedAsteroid, 4);
			ExpectDistance(g, Y, ColonizedAsteroid, 6);
			ExpectDistance(g, Y, OtherFarAsteroid, 5);
			ExpectDistance(g, X, OtherFarAsteroid, 6);
			// Counting the person's asteroid, X would be nearest an asteroid (4 against 5), and X is direction's pick too;
			// only the uncolonized asteroid gives Y (the author's call 2: uncolonized means no building)
			g.Expect("the Automa's mine with a colonized and an uncolonized asteroid", Y, Mine(g, TopRight));
		}

		[Fact]
		[Trait("Rule", "LF-AUTOMA-03")]
		public void TheDeepSpaceTilePrefersADeepSpaceSectorWithoutTheAutoma()
		{
			var g = DesertInDeepSpaceOrOxide(FinalScoringTileType.DeepSpaceSectors, FinalScoringTileType.Satellites);
			// LF p.12, (i): the deep space planet, though the Oxide planet takes two steps fewer
			g.Expect("the Automa's mine with the deep space tile on top and a top card", DeepCandidate, Mine(g, TopRight));
		}

		[Fact]
		[Trait("Rule", "LF-AUTOMA-03")]
		public void ADeepSpaceTileTheCardDoesNotNameChangesNothing()
		{
			// 3c: 1 step before 3
			var g = DesertInDeepSpaceOrOxide(FinalScoringTileType.DeepSpaceSectors, FinalScoringTileType.Satellites);
			g.Expect("the Automa's mine with the deep space tile on top and a card naming no tile", SpaceCandidate, Mine(g, NoTileLeft));

			g = DesertInDeepSpaceOrOxide(FinalScoringTileType.Satellites, FinalScoringTileType.DeepSpaceSectors);
			g.Expect("the Automa's mine with the deep space tile at the bottom and a top card", SpaceCandidate, Mine(g, TopRight));
		}

		[Fact]
		[Trait("Rule", "LF-AUTOMA-03")]
		public void ADeepSpaceSectorWithTheAutomaIsNotPreferred()
		{
			var g = Arrange(new[] { DeepMine, SecondDeepMine }, DeepPerson, FinalScoringTileType.DeepSpaceSectors, FinalScoringTileType.Satellites,
				(DeepCandidateWithTheAutoma, PlanetType.Desert), (DeepCandidate, PlanetType.Desert), (SpaceCandidate, PlanetType.Oxide));
			g.Expect("the deep space sectors of the Automa", "13a",
				string.Join(",", LostFleetRules.DeepSpaceSectorsOf(g.Game, PlayerInGame.AutomaId)));
			ExpectCandidate(g, DeepCandidateWithTheAutoma, PlanetType.Desert, TileKind.DeepSpace, DeepPerson, 3);
			ExpectCandidate(g, DeepCandidate, PlanetType.Desert, TileKind.DeepSpace, DeepPerson, 3);
			ExpectCandidate(g, SpaceCandidate, PlanetType.Oxide, TileKind.SpaceSector, DeepPerson, 3);
			// 13a-1 is in range of the second mine, on its deep space tile
			ExpectDistance(g, SecondDeepMine, DeepCandidateWithTheAutoma, 1);
			g.Expect("the board order of the candidates", $"{DeepCandidateWithTheAutoma},{SpaceCandidate},{DeepCandidate}",
				BoardOrder(g, DeepCandidateWithTheAutoma, DeepCandidate, SpaceCandidate));
			// LF p.12, "in which the Automa has no colonized planets yet": 13a no longer counts, though direction right would
			// pick 13a-1 and the steps 4-4
			g.Expect("the Automa's mine with a deep space sector of its own in range", DeepCandidate, Mine(g, TopRight));
		}

		[Fact]
		[Trait("Rule", "LF-AUTOMA-03")]
		public void WithoutSuchAPlanetInRangeThePlanetNearestOneIsPreferred()
		{
			var g = OxidesBesideADeepSpacePlanet(FinalScoringTileType.DeepSpaceSectors, FinalScoringTileType.Satellites);
			// LF p.12, (ii): Y is nearer the uncolonized deep space planet, though direction right would pick X
			g.Expect("the Automa's mine with the deep space tile on top and no deep space planet in range", Y, Mine(g, TopRight));
		}

		[Fact]
		[Trait("Rule", "LF-AUTOMA-03")]
		public void WithoutSuchAPlanetInRangeAndTheTileNotNamedDirectionDecides()
		{
			var g = OxidesBesideADeepSpacePlanet(FinalScoringTileType.Satellites, FinalScoringTileType.DeepSpaceSectors);
			g.Expect("the Automa's mine with the deep space tile at the bottom and a top card", X, Mine(g, TopRight));
		}

		[Fact]
		[Trait("Rule", "LF-AUTOMA-03")]
		public void APlanetInASectorWithTheAutomaIsNeitherPreferredNorATarget()
		{
			// The Automa's second mine on the tile of 12b-2 brings 12b-2 in range, in a deep space sector where it has a planet
			var g = Arrange(new[] { AsteroidMine, FarAsteroid }, AsteroidPerson, FinalScoringTileType.DeepSpaceSectors, FinalScoringTileType.Satellites,
				(X, PlanetType.Oxide), (Y, PlanetType.Oxide), (FarDeepPlanet, PlanetType.Desert));
			ExpectOxidesInRange(g);
			ExpectCandidate(g, FarDeepPlanet, PlanetType.Desert, TileKind.DeepSpace, AsteroidPerson, 5);
			g.Expect("12b-2 in range of the Automa's mine on 12b-1", 1, AutomaSelection.Distance(g.Hex(FarAsteroid), g.Hex(FarDeepPlanet)));
			// Were 12b-2 a target of (ii), it would give Y, nearer it than X
			ExpectDistance(g, X, FarDeepPlanet, 5);
			ExpectDistance(g, Y, FarDeepPlanet, 2);
			g.Expect("the deep space sectors of the Automa", "12b",
				string.Join(",", LostFleetRules.DeepSpaceSectorsOf(g.Game, PlayerInGame.AutomaId)));
			g.Expect("the empty planets in deep space sectors without the Automa", "",
				string.Join(",", g.Game.BoardState.Map.Hexes
					.Where(h => h.PlanetType.HasValue && h.Buildings.Count == 0 && h.TileKind == TileKind.DeepSpace && h.SectorId != "12b")
					.Select(h => h.Id)));
			// (i) keeps nothing and (ii) has no target; 3c keeps the two Oxide planets, direction right picks X. Taking 12b for
			// a sector without the Automa would give 12b-2
			g.Expect("the Automa's mine with a planet of its own deep space sector in range", X, Mine(g, TopRight));
		}

		/// <summary>The asteroid space I2-0 (2 steps) and the Oxide planet Y, 3-18 (1 step), in range of the Automa's mine.</summary>
		private static RuleGame AsteroidOrOxide(FinalScoringTileType top, FinalScoringTileType bottom)
		{
			var g = Arrange(new[] { AsteroidMine }, AsteroidPerson, top, bottom, (Asteroids, PlanetType.Asteroids), (Y, PlanetType.Oxide));
			ExpectCandidate(g, Asteroids, PlanetType.Asteroids, TileKind.Interspace, AsteroidPerson, 3);
			ExpectCandidate(g, Y, PlanetType.Oxide, TileKind.SpaceSector, AsteroidPerson, 3);
			return g;
		}

		/// <summary>Two Oxide planets in range, no asteroid in range, one uncolonized asteroid outside it, nearer Y.</summary>
		private static RuleGame OxidesBesideAnAsteroid(FinalScoringTileType top, FinalScoringTileType bottom)
		{
			var g = Arrange(new[] { AsteroidMine }, AsteroidPerson, top, bottom, (X, PlanetType.Oxide), (Y, PlanetType.Oxide), (FarAsteroid, PlanetType.Asteroids));
			ExpectOxidesInRange(g);
			ExpectDistance(g, FarAsteroid, AsteroidMine, 3);
			ExpectDistance(g, X, FarAsteroid, 5);
			ExpectDistance(g, Y, FarAsteroid, 2);
			return g;
		}

		/// <summary>A Desert planet (3 steps) on the deep space tile 12b and an Oxide planet (1 step) on a space sector in range.</summary>
		private static RuleGame DesertInDeepSpaceOrOxide(FinalScoringTileType top, FinalScoringTileType bottom)
		{
			var g = Arrange(new[] { DeepMine }, DeepPerson, top, bottom, (DeepCandidate, PlanetType.Desert), (SpaceCandidate, PlanetType.Oxide));
			g.Expect("the deep space sectors of the Automa", "", string.Join(",", LostFleetRules.DeepSpaceSectorsOf(g.Game, PlayerInGame.AutomaId)));
			ExpectCandidate(g, DeepCandidate, PlanetType.Desert, TileKind.DeepSpace, DeepPerson, 3);
			ExpectCandidate(g, SpaceCandidate, PlanetType.Oxide, TileKind.SpaceSector, DeepPerson, 3);
			return g;
		}

		/// <summary>
		/// Two Oxide planets in range, no deep space planet in range, one empty planet on a deep space tile without the Automa
		/// outside it, nearer Y.
		/// </summary>
		private static RuleGame OxidesBesideADeepSpacePlanet(FinalScoringTileType top, FinalScoringTileType bottom)
		{
			var g = Arrange(new[] { AsteroidMine }, AsteroidPerson, top, bottom, (X, PlanetType.Oxide), (Y, PlanetType.Oxide), (FarDeepPlanet, PlanetType.Desert));
			ExpectOxidesInRange(g);
			g.Expect("the kind of tile of 12b-2", TileKind.DeepSpace, g.Hex(FarDeepPlanet).TileKind);
			g.Expect("the deep space sectors of the Automa", "", string.Join(",", LostFleetRules.DeepSpaceSectorsOf(g.Game, PlayerInGame.AutomaId)));
			ExpectDistance(g, FarDeepPlanet, AsteroidMine, 3);
			ExpectDistance(g, X, FarDeepPlanet, 5);
			ExpectDistance(g, Y, FarDeepPlanet, 2);
			return g;
		}

		/// <summary>The two Oxide planets X and Y in range of the mine on 4-0, as far from the person's mine, X first in board order.</summary>
		private static void ExpectOxidesInRange(RuleGame g)
		{
			ExpectCandidate(g, X, PlanetType.Oxide, TileKind.SpaceSector, AsteroidPerson, 3);
			ExpectCandidate(g, Y, PlanetType.Oxide, TileKind.SpaceSector, AsteroidPerson, 3);
			ExpectDistance(g, X, AsteroidMine, 2);
			ExpectDistance(g, Y, AsteroidMine, 1);
			g.Expect("the board order of X and Y", $"{X},{Y}", BoardOrder(g, Y, X));
		}

		private static void ExpectCandidate(RuleGame g, string hexId, PlanetType type, TileKind kind, string personMine, int distance)
		{
			g.Expect($"the planet type of {hexId}", type, g.Hex(hexId).PlanetType);
			g.Expect($"the kind of tile of {hexId}", kind, g.Hex(hexId).TileKind);
			g.Expect($"{hexId} empty", 0, g.Hex(hexId).Buildings.Count);
			ExpectDistance(g, personMine, hexId, distance);
		}

		private static void ExpectDistance(RuleGame g, string from, string to, int distance) =>
			g.Expect($"the distance from {from} to {to}", distance, AutomaSelection.Distance(g.Hex(from), g.Hex(to)));

		private static string BoardOrder(RuleGame g, params string[] hexIds) =>
			string.Join(",", AutomaSelection.BoardOrder(hexIds.Select(g.Hex)).Select(h => h.Id));

		private static string? Mine(RuleGame g, DecisionCard support) => AutomaChoices.ChooseMine(g.Game, support)?.HexId;

		/// <summary>
		/// The Automa's mines and the person's mine; the planets named given their types; every other hex in range 2 of an
		/// Automa mine emptied of its planet; the two final scoring tiles. Every other asteroid and every other planet of a
		/// deep space tile on the map is emptied too, so that the targets of (ii) are exactly the planets named: a named
		/// planet outside range 2 is a target, not a candidate.
		/// </summary>
		private static RuleGame Arrange(string[] automaMines, string personMine, FinalScoringTileType top, FinalScoringTileType bottom,
			params (string HexId, PlanetType Type)[] planets)
		{
			var g = RuleGame.StartLostFleetSolo(Race.Xenos, Race.Terrans);
			foreach (var mine in automaMines)
			{
				g.PlaceBuilding(Race.Terrans, mine, BuildingType.Mine);
			}
			return g.PlaceBuilding(Race.Xenos, personMine, BuildingType.Mine)
				.EditGame(game =>
				{
					var hexes = game.BoardState.Map.Hexes;
					var mines = automaMines.Select(id => hexes.Single(h => h.Id == id)).ToList();
					foreach (var hex in hexes.Where(h => h.Buildings.Count == 0))
					{
						var named = planets.Where(p => p.HexId == hex.Id).ToList();
						if (named.Count == 1)
						{
							hex.PlanetType = named[0].Type;
						}
						else if (mines.Any(m => AutomaSelection.Distance(hex, m) <= 2)
							|| hex.PlanetType == PlanetType.Asteroids
							|| (hex.TileKind == TileKind.DeepSpace && hex.PlanetType.HasValue))
						{
							hex.PlanetType = null;
						}
					}
					game.BoardState.ScoringBoard.FinalScoring1.Id = top;
					game.BoardState.ScoringBoard.FinalScoring2.Id = bottom;
				});
		}
	}
}
