using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Model;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The Lost Fleet's final scoring tile "longest distance between your planetary institute and one of your academies" in
	/// the Automa's "Upgrade" tiebreak (LF p.12): when it is in play, "use this tiebreaker before those from the base game
	/// rules" for 2b (a mine to a trading station, once the Automa has its planetary institute and neither academy: the mine
	/// furthest away from its institute) and 2d (a trading station to a research lab: the trading station furthest away from
	/// its institute). The base game's tiebreaks (Automa spec §5) are the smallest distance to the person's planets, then the
	/// direction. "In play" is either final slot, whatever the support card names (the author's call 5); the Firaks' faction
	/// action, whose list reorders the same upgrades, uses it too (the author's call 3).
	/// The games are solo games of Xenos against a Terrans (or a Firaks) Automa on the solo board of Boards.LostFleet, as
	/// creation leaves them: no structure on the map. The support card is card 4 (Automa spec §1: no final tile, direction
	/// left).
	/// The spaces used (distances are AutomaSelection.Distance): the Automa's institute on 1-6; its two structures on Near
	/// (1-7), 2 spaces from the institute and 2 from the person's mine on 1-17, and Far (2-11), 4 spaces from the institute and
	/// 6 from the person's mine. Far comes first in board order, so direction left picks Near: without the tile the base
	/// chain gives Near twice over, and only the tile gives Far. An academy, left or right, when there is one, stands on
	/// 3-16.
	/// </summary>
	public class AutomaUpgradeTests
	{
		private const string Institute = "1-6";
		private const string Near = "1-7";
		private const string Far = "2-11";
		private const string Person = "1-17";
		private const string Academy = "3-16";

		// Card 4: no final tile, direction left (Automa spec §1)
		private static readonly DecisionCard SupportCard = AutomaCards.Get(4);

		[Fact]
		[Trait("Rule", "LF-AUTOMA-04")]
		public void WithTheDistanceTileTheMineFarthestFromTheInstituteBecomesATradingStation()
		{
			// 2a is skipped: the institute is built, so none is spare. LF p.12, 2b: the mine furthest away from the institute
			var g = Arrange(Race.Terrans, BuildingType.Mine, FinalScoringTileType.InstituteToAcademyDistance, FinalScoringTileType.Satellites);
			g.Expect("the Automa's upgrade with the distance tile on top", Step(Far, BuildingType.Mine, BuildingType.TradingStation), Upgrade(g));

			// The author's call 5: the tile is in play in the bottom slot too, though card 4 names no tile
			g = Arrange(Race.Terrans, BuildingType.Mine, FinalScoringTileType.Satellites, FinalScoringTileType.InstituteToAcademyDistance);
			g.Expect("the Automa's upgrade with the distance tile at the bottom", Step(Far, BuildingType.Mine, BuildingType.TradingStation), Upgrade(g));

			// The control: without the tile the base tiebreak (Automa spec §5) takes the mine nearest the person
			g = Arrange(Race.Terrans, BuildingType.Mine, FinalScoringTileType.Satellites, FinalScoringTileType.BuildingsInAFederation);
			g.Expect("the Automa's upgrade without the distance tile", Step(Near, BuildingType.Mine, BuildingType.TradingStation), Upgrade(g));
		}

		[Theory]
		[Trait("Rule", "LF-AUTOMA-04")]
		[InlineData(BuildingType.AcademyLeft)]
		[InlineData(BuildingType.AcademyRight)]
		public void WithAnAcademyTheBaseTiebreakChoosesTheMine(BuildingType academy)
		{
			var g = Arrange(Race.Terrans, BuildingType.Mine, FinalScoringTileType.InstituteToAcademyDistance, FinalScoringTileType.Satellites, academy: academy);
			// LF p.12, 2b: only while the Automa has "neither of its Academies yet", whichever one it has; then the base tiebreak
			g.Expect($"the Automa's upgrade with the distance tile and the {academy}", Step(Near, BuildingType.Mine, BuildingType.TradingStation), Upgrade(g));
		}

		[Fact]
		[Trait("Rule", "LF-AUTOMA-04")]
		public void BeforeItsInstituteTheBaseTiebreakChoosesTheMine()
		{
			// 2a has no trading station to upgrade. LF p.12, 2b: only once the Automa "has already built its Planetary
			// Institute"; with no institute on the map the tile narrows nothing (LF p.12's 2b condition; for 2d, the author's
			// call 4), so the base tiebreak
			var g = Arrange(Race.Terrans, BuildingType.Mine, FinalScoringTileType.InstituteToAcademyDistance, FinalScoringTileType.Satellites, institute: false);
			g.Expect("the Automa's upgrade with the distance tile and no institute", Step(Near, BuildingType.Mine, BuildingType.TradingStation), Upgrade(g));
		}

		[Fact]
		[Trait("Rule", "LF-AUTOMA-05")]
		public void WithTheDistanceTileTheTradingStationFarthestFromTheInstituteBecomesAResearchLab()
		{
			// 2a (no spare institute), 2b (no mine) and 2c (no research lab) are skipped. LF p.12, 2d: the trading station
			// furthest away from the institute
			var g = Arrange(Race.Terrans, BuildingType.TradingStation, FinalScoringTileType.InstituteToAcademyDistance, FinalScoringTileType.Satellites);
			g.Expect("the Automa's upgrade with the distance tile", Step(Far, BuildingType.TradingStation, BuildingType.ResearchLab), Upgrade(g));

			// The control: without the tile the base tiebreak takes the trading station nearest the person
			g = Arrange(Race.Terrans, BuildingType.TradingStation, FinalScoringTileType.Satellites, FinalScoringTileType.BuildingsInAFederation);
			g.Expect("the Automa's upgrade without the distance tile", Step(Near, BuildingType.TradingStation, BuildingType.ResearchLab), Upgrade(g));
		}

		[Fact]
		[Trait("Rule", "LF-AUTOMA-05")]
		public void WithAnAcademyTheTradingStationFarthestFromTheInstituteStillBecomesAResearchLab()
		{
			// 2a (no spare institute), 2b (no mine) and 2c (no research lab) are skipped. LF p.12, 2d sets no condition on the
			// academies, unlike 2b: the trading station furthest away from the institute
			var g = Arrange(Race.Terrans, BuildingType.TradingStation, FinalScoringTileType.InstituteToAcademyDistance, FinalScoringTileType.Satellites,
				academy: BuildingType.AcademyLeft);
			g.Expect("the Automa's upgrade with the distance tile and an academy", Step(Far, BuildingType.TradingStation, BuildingType.ResearchLab), Upgrade(g));

			// The control: without the tile the base tiebreak takes the trading station nearest the person
			g = Arrange(Race.Terrans, BuildingType.TradingStation, FinalScoringTileType.Satellites, FinalScoringTileType.BuildingsInAFederation,
				academy: BuildingType.AcademyLeft);
			g.Expect("the Automa's upgrade with an academy and without the distance tile", Step(Near, BuildingType.TradingStation, BuildingType.ResearchLab), Upgrade(g));
		}

		/// <summary>
		/// LF p.12 names 2b and 2d only: with the tile, a research lab upgraded to an academy (2c) keeps the base tiebreak
		/// though Far lies farthest from the institute. Filed with LF-AUTOMA-04, the row of the first option LF p.12 names.
		/// </summary>
		[Fact]
		[Trait("Rule", "LF-AUTOMA-04")]
		public void AResearchLabToAnAcademyKeepsTheBaseTiebreakWithTheTile()
		{
			var g = Arrange(Race.Terrans, BuildingType.ResearchLab, FinalScoringTileType.InstituteToAcademyDistance, FinalScoringTileType.Satellites);
			g.Expect("the Automa's upgrade to an academy with the distance tile", Step(Near, BuildingType.ResearchLab, BuildingType.AcademyLeft), Upgrade(g));
		}

		/// <summary>
		/// A trading station upgraded to the planetary institute (2a) keeps the base tiebreak with the tile. This guards no
		/// rule: 2a is reachable only while the institute is not built, and with no institute on the map the tile could
		/// narrow nothing anyway. It pins the base answer and the switch's arm for a trading station not upgraded to a lab.
		/// </summary>
		[Fact]
		[Trait("Kind", "Other")]
		public void ATradingStationToTheInstituteKeepsTheBaseTiebreakWithTheTile()
		{
			var g = Arrange(Race.Terrans, BuildingType.TradingStation, FinalScoringTileType.InstituteToAcademyDistance, FinalScoringTileType.Satellites, institute: false);
			g.Expect("the Automa's upgrade to its institute with the distance tile", Step(Near, BuildingType.TradingStation, BuildingType.PlanetaryInstitute), Upgrade(g));
		}

		/// <summary>
		/// The author's call 3: the Firaks' faction action reorders the upgrade list (Automa spec §1) but upgrades a mine to a
		/// trading station as 2b does. Its "trading station by downgrading a research lab", before the mine, finds no lab.
		/// </summary>
		[Fact]
		[Trait("Rule", "LF-AUTOMA-04")]
		public void TheFiraksFactionActionUsesItForAMine()
		{
			var g = Arrange(Race.Firaks, BuildingType.Mine, FinalScoringTileType.InstituteToAcademyDistance, FinalScoringTileType.Satellites);
			g.Expect("the Firaks' upgrade with the distance tile", Step(Far, BuildingType.Mine, BuildingType.TradingStation), Upgrade(g, UpgradeList.Firaks));

			g = Arrange(Race.Firaks, BuildingType.Mine, FinalScoringTileType.Satellites, FinalScoringTileType.BuildingsInAFederation);
			g.Expect("the Firaks' upgrade without the distance tile", Step(Near, BuildingType.Mine, BuildingType.TradingStation), Upgrade(g, UpgradeList.Firaks));
		}

		/// <summary>
		/// The author's call 3: the Firaks' list upgrades a trading station to a research lab as 2d does; its other entries
		/// find no research lab and no mine.
		/// </summary>
		[Fact]
		[Trait("Rule", "LF-AUTOMA-05")]
		public void TheFiraksFactionActionUsesItForATradingStation()
		{
			var g = Arrange(Race.Firaks, BuildingType.TradingStation, FinalScoringTileType.InstituteToAcademyDistance, FinalScoringTileType.Satellites);
			g.Expect("the Firaks' upgrade with the distance tile", Step(Far, BuildingType.TradingStation, BuildingType.ResearchLab), Upgrade(g, UpgradeList.Firaks));

			g = Arrange(Race.Firaks, BuildingType.TradingStation, FinalScoringTileType.Satellites, FinalScoringTileType.BuildingsInAFederation);
			g.Expect("the Firaks' upgrade without the distance tile", Step(Near, BuildingType.TradingStation, BuildingType.ResearchLab), Upgrade(g, UpgradeList.Firaks));
		}

		/// <summary>
		/// The author's call 3 stops at the two upgrades LF p.12 names: the Firaks' "trading station by downgrading a research
		/// lab" (Automa spec §1), first in their list once the institute is built, is neither, so it keeps the base tiebreak
		/// with the tile in play.
		/// </summary>
		[Fact]
		[Trait("Rule", "LF-AUTOMA-04")]
		public void TheFiraksDowngradeOfAResearchLabKeepsTheBaseTiebreakWithTheTile()
		{
			var g = Arrange(Race.Firaks, BuildingType.ResearchLab, FinalScoringTileType.InstituteToAcademyDistance, FinalScoringTileType.Satellites);
			g.Expect("the Firaks' downgrade with the distance tile", Step(Near, BuildingType.ResearchLab, BuildingType.TradingStation), Upgrade(g, UpgradeList.Firaks));
		}

		/// <summary>
		/// With no structure of the Automa's on the map no upgrade is chosen (the choice then falls to the next action of its card,
		/// Automa spec §5): the returned null is not a step.
		/// </summary>
		[Fact]
		[Trait("Rule", "LF-AUTOMA-04")]
		public void WithNoStructureOnTheMapNoUpgradeIsChosen()
		{
			var g = RuleGame.StartLostFleetSolo(Race.Xenos, Race.Terrans);
			g.Expect("the standard list", null, Upgrade(g));
			g.Expect("the Firaks' list", null, Upgrade(g, UpgradeList.Firaks));
		}

		private static string Step(string hexId, BuildingType from, BuildingType to) => $"{hexId} {from} to {to}";

		private static string? Upgrade(RuleGame g, UpgradeList list = UpgradeList.Standard)
		{
			var step = AutomaChoices.ChooseUpgrade(g.Game, SupportCard, list);
			return step == null ? null : Step(step.HexId, step.From, step.To);
		}

		/// <summary>
		/// The Automa's two structures of the type given on Near and Far, its institute on 1-6 unless told otherwise, the
		/// academy given on 3-16; the person's mine on 1-17; the two final scoring tiles. Every distance and the board order
		/// the tests rest on are asserted, and so are the Automa's structures and the person's planets: nothing else on the
		/// map is the Automa's, and the person's mine is the only planet the base tiebreak measures from.
		/// </summary>
		private static RuleGame Arrange(Race automa, BuildingType structure, FinalScoringTileType top, FinalScoringTileType bottom,
			bool institute = true, BuildingType? academy = null)
		{
			var g = RuleGame.StartLostFleetSolo(Race.Xenos, automa);
			var expected = new List<string>();
			if (institute)
			{
				g.PlaceBuilding(automa, Institute, BuildingType.PlanetaryInstitute);
				expected.Add($"{Institute} {BuildingType.PlanetaryInstitute}");
			}
			g.PlaceBuilding(automa, Near, structure).PlaceBuilding(automa, Far, structure);
			expected.Add($"{Near} {structure}");
			expected.Add($"{Far} {structure}");
			if (academy is { } academyType)
			{
				g.PlaceBuilding(automa, Academy, academyType);
				expected.Add($"{Academy} {academyType}");
			}
			g.PlaceBuilding(Race.Xenos, Person, BuildingType.Mine)
				.EditGame(game =>
				{
					game.BoardState.ScoringBoard.FinalScoring1.Id = top;
					game.BoardState.ScoringBoard.FinalScoring2.Id = bottom;
				});

			g.Expect("the Automa's structures on the map", string.Join(",", expected.OrderBy(s => s)),
				string.Join(",", g.Game.BoardState.Map.Hexes
					.SelectMany(h => h.Buildings.Where(b => b.PlayerId == PlayerInGame.AutomaId).Select(b => $"{h.Id} {b.Type}"))
					.OrderBy(s => s)));
			var buildings = g.Game.GetPlayer(PlayerInGame.AutomaId).State.Buildings;
			g.Expect("the Automa's institute", institute, buildings.PlanetaryInstitute);
			g.Expect("the Automa's academies", (academy == BuildingType.AcademyLeft, academy == BuildingType.AcademyRight), (buildings.AcademyLeft, buildings.AcademyRight));
			g.Expect("the person's planets", Person, string.Join(",", AutomaChoices.PersonPlanets(g.Game).Select(h => h.Id)));
			ExpectDistance(g, Institute, Near, 2);
			ExpectDistance(g, Institute, Far, 4);
			ExpectDistance(g, Person, Near, 2);
			ExpectDistance(g, Person, Far, 6);
			// Direction left picks the last in board order: Near, like the person's distance
			g.Expect("the board order of the candidates", $"{Far},{Near}",
				string.Join(",", AutomaSelection.BoardOrder(new[] { g.Hex(Near), g.Hex(Far) }).Select(h => h.Id)));
			g.Expect("the direction of card 4", AutomaDirection.Left, SupportCard.Direction);
			return g;
		}

		private static void ExpectDistance(RuleGame g, string from, string to, int distance) =>
			g.Expect($"the distance from {from} to {to}", distance, AutomaSelection.Distance(g.Hex(from), g.Hex(to)));
	}
}
