using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Commands;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using Rules.Test.Federations;
using Rules.Test.Research;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// What the spaces of the Lost Fleet's new tiles allow (LF p.4, p.10, p.13, p.14). The game: Terrans and Ivits on the board
	/// of Boards.LostFleet in round 1, the Terrans first; the Terrans' starting mines stand on 1-7 and 3-16 (sectors 1 and 3),
	/// the Ivits' planetary institute on 1-18. The spaces used: the Twilight on I1-0, 2 spaces from 1-7; the TF Mars on I3-0,
	/// next to 1-18; the Eclipse on I5-0, the only space between the Titanium planet 7outlined-18 and the Desert planet 1-8;
	/// the empty deep space space 11a-2, the only space between the Desert planet 2-10 and the Transdim planet 3-0; the empty
	/// deep space space 12b-0, 2 spaces from 3-16; the Transdim planet 13a-2 of deep space tile 13a.
	/// </summary>
	public class MapSpacesTests
	{
		[Fact]
		[Trait("Rule", "LF-MAP-13")]
		public void TheLastPlayerRotatesSpaceSectorsOnly()
		{
			// LF p.4: the final player in player order may rotate the space sector tiles, but not the deep space sectors; an
			// interspace tile is no sector at all. Turning deep space tile 13a or interspace tile I1 is refused; sector 3, turned
			// three steps, keeps the board legal and turns
			var (g, last) = RotationStep();

			var deepSpace = g.RefusesAs(last, Rotate("13a", 1), "Only space sectors");
			var interspace = g.RefusesAs(last, Rotate("I1", 1), "Only space sectors");
			g.Expect("deep space tile refused without an exception", true, deepSpace.Clean);
			g.Expect("interspace tile refused without an exception", true, interspace.Clean);

			var before = PlanetsOf(g, "3");
			g.PlayAs(last, Rotate("3", 3));

			g.Expect("rotation of sector 3", 3, g.Game.BoardState.Map.Hexes.First(h => h.SectorId == "3").SectorRotation);
			g.Expect("planets of sector 3 moved", true, before != PlanetsOf(g, "3"));
		}

		[Theory]
		[Trait("Rule", "LF-MAP-13")]
		[InlineData(MapShape.LostFleet3P, 3)]
		[InlineData(MapShape.LostFleet4P, 4)]
		public void OnTheLargerBoardsOnlySpaceSectorsRotate(MapShape shape, int players)
		{
			// LF p.4: the same rule on the 3- and 4-player boards. Sector 1 turns in its place; deep space tile 17, which
			// lies on these boards only, and interspace tile I1 do not
			var service = new MapService(players, shape);
			var map = service.Map;
			var sector = map.Hexes.First(h => h.TileKind == TileKind.SpaceSector && h.SectorNumber == 1);
			var places = SpacesOf(map, sector.SectorId);
			var rotation = sector.SectorRotation;

			service.RotateSector(sector.SectorId, 1, false);

			var turned = service.Map.Hexes.Where(h => h.SectorId == sector.SectorId).ToList();
			Assert.Equal(places, SpacesOf(service.Map, sector.SectorId));
			Assert.All(turned, h => Assert.Equal((rotation + 1) % MapService.MaxRotationSteps, h.SectorRotation));

			var tile17 = map.Hexes.First(h => h.TileKind == TileKind.DeepSpace && h.SectorId.StartsWith("17")).SectorId;
			Assert.Throws<InvalidOperationException>(() => service.RotateSector(tile17, 1, false));
			Assert.Throws<InvalidOperationException>(() => service.RotateSector("I1", 1, false));
		}

		private static List<(int, int)> SpacesOf(Map map, string sectorId) =>
			map.Hexes.Where(h => h.SectorId == sectorId).Select(h => (h.Row, h.Column)).OrderBy(p => p).ToList();

		[Fact]
		[Trait("Kind", "Other")]
		public void AnUnknownSectorIsRefusedCleanly()
		{
			// The website offers only the board's sectors; a sector id on no hex is refused like a tile that is no space sector
			var (g, last) = RotationStep();

			var refusal = g.RefusesAs(last, Rotate("99", 1), "Only space sectors");

			g.Expect("refused without an exception", true, refusal.Clean);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ALogLineNamesTheTileOfAHex()
		{
			// A space sector by its place on the board, as in a base game; a deep space tile by the number printed on it; an
			// interspace tile by its kind
			var g = Start();

			g.Expect("words for 3-16", "sector 3", g.Hex("3-16").TileWords());
			g.Expect("words for 13a-2", "deep space sector 13", g.Hex("13a-2").TileWords());
			g.Expect("words for I1-0", "an interspace tile", g.Hex("I1-0").TileWords());
		}

		[Fact]
		[Trait("Rule", "LF-MAP-14")]
		public void NoSatelliteGoesOnASpaceshipsSpace()
		{
			// LF p.10: no satellite goes on a spaceship tile. The Terrans' planetary institute on 1-8 and trading stations on 1-6
			// and 7outlined-18 (7) are joined only over the Eclipse on I5-0
			var g = Start()
				.PlaceBuilding(Race.Terrans, "1-8", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Terrans, "1-6", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "7outlined-18", BuildingType.TradingStation);

			var refusal = g.Refuses(Race.Terrans, FederationSteps.Form(new[] { "1-8", "1-6", "7outlined-18" }, new[] { "I5-0" }), "spaceship");

			g.Expect("refused without an exception", true, refusal.Clean);
		}

		[Fact]
		[Trait("Rule", "LF-MAP-14")]
		public void TheLostPlanetAndTheSpaceStationDoNotGoOnASpaceshipsSpace()
		{
			// LF p.10: a spaceship's space is no empty space. The Terrans, owed the lost planet at level 5 of Navigation (range
			// 4), try the Twilight on I1-0; the Ivits, with their planetary institute's action, try the TF Mars on I3-0
			var lost = Start();
			ResearchSteps.StepTo(lost, ResearchTrackType.Navigation, 5);
			var lostPlanet = lost.Refuses(Race.Terrans, new PlaceLostPlanetAction { HexId = "I1-0" }, "spaceship");
			lost.Expect("lost planet refused without an exception", true, lostPlanet.Clean);

			var station = PassUntilTurnOf(Start(), Race.Ivits);
			var spaceStation = station.Refuses(Race.Ivits, new IvitsPlaceSpaceStationAction { HexId = "I3-0" }, "spaceship");
			station.Expect("space station refused without an exception", true, spaceStation.Clean);
		}

		[Fact]
		[Trait("Rule", "LF-MAP-14")]
		public void NoMineGoesOnASpaceshipsSpace()
		{
			// LF p.10: a spaceship's space holds no planet to build a mine on. With 3 Q.I.C. (range 7) every ship is within the
			// Terrans' reach: a mine on the Twilight is refused, and no ship's space is offered for a mine
			var g = Start().Edit(Race.Terrans, state => state.Resources.Qic = 3);

			var refusal = g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = "I1-0" }, "spaceship");

			g.Expect("refused without an exception", true, refusal.Clean);
			var ships = g.Game.BoardState.Map.Hexes.Where(h => h.Spaceship.HasValue).Select(h => h.Id).ToList();
			g.Expect("ships within the Terrans' reach", ships.Count, ships.Count(Reachable(g, Race.Terrans).Contains));
			g.Expect("ships' spaces offered for a mine", "", string.Join(",", Colonizable(g, Race.Terrans).Where(ships.Contains)));
		}

		[Fact]
		[Trait("Rule", "LF-MAP-15")]
		public void AnEmptyDeepSpaceSpaceTakesASatellite()
		{
			// LF p.10: only spaceship tiles refuse satellites, so an empty space of a deep space tile takes one. The Terrans'
			// planetary institute on 2-10 and trading stations on 2-7 and on 3-0 (Gaia-formed, arranged) make 7, joined over 11a-2
			var g = Start()
				.EditGame(game => game.BoardState.Map.Hexes.Single(h => h.Id == "3-0").WasGaiaformed = true)
				.PlaceBuilding(Race.Terrans, "2-10", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Terrans, "2-7", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "3-0", BuildingType.TradingStation);

			g.Play(Race.Terrans, FederationSteps.Form(new[] { "2-10", "2-7", "3-0" }, new[] { "11a-2" }));

			g.Expect("Terrans federation", "11a-2,2-10,2-7,3-0", FederationSteps.Members(g.Player(Race.Terrans).State.Federations.Single()));
		}

		[Fact]
		[Trait("Rule", "LF-MAP-16")]
		public void ABlankInterspaceTileIsEmptySpaceLikeAnyOther()
		{
			// LF p.10, the spec: "Empty interspace and deep-space hexes are space like any other". On Boards.LostFleet(3) the
			// blank tile lies on I8-0, the hole H8 at (11, 6) between the sectors 1, 2 and 7outlined (space sectors 0, 1 and 6).
			// The Ivits, their planetary institute on 1-18, get a mine on the Terra planet 1-7 of sector 1, 3 spaces from I8-0
			// and 2 from the Twilight on I1-0, and 1 Q.I.C.: a range of 3 (RB p.11) reaches both. Their space station goes on
			// the blank tile; on the Twilight's space it is refused, as LF-MAP-14 says
			var g = PassUntilTurnOf(ThreePlayers()
				.PlaceBuilding(Race.Ivits, "1-7", BuildingType.Mine)
				.Edit(Race.Ivits, state => state.Resources.Qic = 1), Race.Ivits);
			var blank = g.Hex("I8-0");
			var twilight = g.Hex("I1-0");
			var neighbours = g.Game.BoardState.Map.Hexes.Where(h => MapService.Distance(h, blank) == 1).Select(h => h.SectorId).Distinct().OrderBy(id => id);

			g.Expect("place of the blank tile", (11, 6), (blank.Row, blank.Column));
			g.Expect("sectors around the blank tile", "1,2,7outlined", string.Join(",", neighbours));
			g.Expect("planet on the blank tile", null, blank.PlanetType);
			g.Expect("ship on the blank tile", null, blank.Spaceship);
			g.Expect("the blank tile is space", true, blank.IsSpace);
			g.Expect("ship on I1-0", Spaceship.Twilight, twilight.Spaceship);
			g.Expect("distance from 1-7 to the blank tile", 3, MapService.Distance(g.Hex("1-7"), blank));
			g.Expect("distance from 1-7 to the Twilight", 2, MapService.Distance(g.Hex("1-7"), twilight));

			var onTheTwilight = g.Refuses(Race.Ivits, new IvitsPlaceSpaceStationAction { HexId = "I1-0" }, "spaceship");
			g.Expect("space station on the Twilight refused without an exception", true, onTheTwilight.Clean);
			g.Play(Race.Ivits, new IvitsPlaceSpaceStationAction { HexId = "I8-0" });

			g.Expect("structure on I8-0", BuildingType.IvitsSpaceStation, g.Hex("I8-0").Buildings.Single().Type);
		}

		[Fact]
		[Trait("Rule", "LF-MAP-17")]
		public void APlanetOnADeepSpaceTileAddsNoSector()
		{
			// LF p.13, p.14: interspace tiles do not count as sectors; by the owner's ruling the base game's count of sectors
			// counts space sectors only. The Terrans (sectors 1 and 3) build a mine on the Gaia-formed Transdim planet 13a-2 of a
			// deep space tile (their Gaiaformer on it, arranged), then one on the Titanium planet 4-0 of sector 4. In another
			// game they place the lost planet on the empty deep space space 12b-0
			var g = Start()
				.EditGame(game =>
				{
					var terrans = game.Players.Single(p => p.RaceId == Race.Terrans);
					var hex = game.BoardState.Map.Hexes.Single(h => h.Id == "13a-2");
					hex.WasGaiaformed = true;
					hex.Buildings.Add(Building.Factory.Create(BuildingType.Gaiaformer, terrans, hex.Id, hex.PlanetType));
					var gaiaformer = terrans.State.Gaiaformers.First(gf => gf.Unlocked && gf.Available);
					gaiaformer.Available = false;
					gaiaformer.OnHexId = hex.Id;
				})
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Ores = 20;
					state.Resources.Credits = 20;
				});
			g.Expect("Terrans' sectors at the start", "1,3", Sectors(g));

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "13a-2" });
			g.Expect("structure on 13a-2", BuildingType.Mine, g.Hex("13a-2").Buildings.Single().Type);
			g.Expect("Terrans' sectors after the mine on 13a-2", "1,3", Sectors(g));

			g.Play(Race.Terrans, new PassTurnAction());
			PassUntilTurnOf(g, Race.Terrans);
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "4-0" });
			g.Expect("Terrans' sectors after the mine on 4-0", "1,3,4", Sectors(g));

			var lost = Start();
			ResearchSteps.StepTo(lost, ResearchTrackType.Navigation, 5);
			lost.Play(Race.Terrans, new PlaceLostPlanetAction { HexId = "12b-0" });
			lost.Expect("structure on 12b-0", BuildingType.LostPlanet, lost.Hex("12b-0").Buildings.Single().Type);
			lost.Expect("Terrans' sectors after the lost planet on 12b-0", "1,3", Sectors(lost));
		}

		/// <summary>A 2-player game on Boards.LostFleet at the step where the last player may rotate sectors, and that player.</summary>
		private static (RuleGame g, string last) RotationStep()
		{
			var g = RuleGame.Create(new CreateGameCommand
			{
				PlayerIds = new[] { RuleGame.SeatId(2) },
				Options = new GameOptions
				{
					GameName = "Lost Fleet rotation",
					Expansion = Expansion.LostFleet,
					FactionSelectionMode = RaceSelectionMode.TurnOrder,
					RotateSectorsInSetup = true,
				},
				Setup = new DictatedSetup { Map = Boards.LostFleet(2) },
			}, RuleGame.SeatId(1));
			g.Expect("setup step", SetupSubPhase.LastPlayerAssemblesMap, g.Game.Setup.SubPhase);
			return (g, g.Game.Players.OrderBy(p => p.TurnOrder).Last().Id);
		}

		private static RuleGame Start() => RuleGame.StartLostFleet(Race.Terrans, Race.Ivits).SkipSetupWithDefaults();

		/// <summary>
		/// The Ivits, the Xenos and the Bescods on Boards.LostFleet(3) in round 1. The introductory map's default hexes include
		/// some of sectors 5 to 7 on their solid side, which this board does not use, so the placements are named.
		/// </summary>
		private static RuleGame ThreePlayers()
		{
			var boosters = Boards.LostFleetBoostersFor(3);
			return RuleGame.StartLostFleet(Race.Ivits, Race.Xenos, Race.Bescods).SkipSetup(
				new Dictionary<Race, string[]>
				{
					[Race.Ivits] = new[] { "1-18" },
					[Race.Xenos] = new[] { "1-8", "2-10", "3-18" },
					[Race.Bescods] = new[] { "2-0", "3-10" },
				},
				new Dictionary<Race, RoundBoosterType>
				{
					[Race.Ivits] = boosters[0],
					[Race.Xenos] = boosters[1],
					[Race.Bescods] = boosters[2],
				});
		}

		private static AdjustSectorsAction Rotate(string sectorId, int rotation) => new()
		{
			Adjustments = new List<AdjustSectorsAction.SectorAdjustment> { new() { SectorId = sectorId, Rotation = rotation } },
		};

		/// <summary>The planets of a sector by position: what a rotation moves.</summary>
		private static string PlanetsOf(RuleGame g, string sectorId) =>
			string.Join(" ", g.Game.BoardState.Map.Hexes
				.Where(h => h.SectorId == sectorId)
				.OrderBy(h => h.Row)
				.ThenBy(h => h.Column)
				.Select(h => $"{h.Row},{h.Column}:{h.PlanetType}"));

		private static string Sectors(RuleGame g) => string.Join(",", g.Player(Race.Terrans).State.ColonizedSectors);

		private static List<string> Reachable(RuleGame g, Race race) =>
			new MapService(g.Game.BoardState.Map).GetHexesReachableBy(g.Player(race)).Select(o => o.hex.Id).ToList();

		private static List<string> Colonizable(RuleGame g, Race race) =>
			new MapService(g.Game.BoardState.Map).GetHexesColonizableBy(g.Player(race)).Select(o => o.hex.Id).ToList();
	}
}
