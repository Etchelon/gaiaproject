using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.Catalog;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Decisions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using Rules.Test.Technology;
using Xunit;
using static Rules.Test.Federations.FederationSteps;
using static Rules.Test.Races.RaceSteps;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The Moweyds' planetary institute. LF p.13, "Appendix I: New Factions": "Planetary Institute: Once per round, you may
	/// place a Power Ring as an ACTION onto a planet that contains one of your buildings and does not already have a Power
	/// Ring (if you need to, lift up the structure on the planet, put the Power Ring on the planet and then put the structure
	/// on top). The power value of your structure on this planet increases by 2." LF p.2: the box holds "6 Power Rings (for
	/// the Moweyds faction)". RB p.14: a mine is worth 1, a trading station and a research lab 2, the institute and the
	/// academies 3; a federation needs at least 7. RB p.24: the standard tile makes the institute and the academies worth 4.
	/// RB p.17: building and upgrading charge the neighbours' power by the highest power value within 2 spaces.
	///
	/// The games: Boards.LostFleet(2) in round 1, the Moweyds first with their starting mine on the protoplanet I4-0, the
	/// Terrans second on 1-7 and 3-16. The Ice planet 5outlined-0 is next to I4-0. The institute is put on I4-0 by a shortcut
	/// (PlaceBuilding), which replaces the Moweyds' starting mine there.
	/// </summary>
	public class MoweydsPowerRingTests
	{
		private const string StartingHex = "I4-0";
		private const string IceNextToTheStart = "5outlined-0";

		[Theory]
		[Trait("Rule", "LF-FACTION-20")]
		[InlineData(BuildingType.Mine, 3)]
		[InlineData(BuildingType.TradingStation, 4)]
		[InlineData(BuildingType.ResearchLab, 4)]
		[InlineData(BuildingType.AcademyLeft, 5)]
		[InlineData(BuildingType.AcademyRight, 5)]
		public void ARingRaisesTheStructuresPowerValueBy2(BuildingType type, int expected)
		{
			// RB p.14 + LF p.13: the structure's own value plus 2
			var g = WithTheInstitute().PlaceBuilding(Race.Moweyds, IceNextToTheStart, type);

			g.Play(Race.Moweyds, Ring(IceNextToTheStart));

			g.Expect($"power value of the {type} on {IceNextToTheStart}", expected, OwnBuilding(g, Race.Moweyds, IceNextToTheStart).PowerValue);
			g.Expect("Moweyds' rings", IceNextToTheStart, Rings(g));
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-20")]
		public void ARingOnTheInstituteMakesIt5()
		{
			// RB p.14: the institute is worth 3; LF p.13: 3 + 2
			var g = WithTheInstitute();

			g.Play(Race.Moweyds, Ring(StartingHex));

			g.Expect($"power value of the institute on {StartingHex}", 5, OwnBuilding(g, Race.Moweyds, StartingHex).PowerValue);
			g.Expect("Moweyds' rings", StartingHex, Rings(g));
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-20")]
		public void ARingOnTheLostPlanetMakesIt3()
		{
			// RB p.22: the Lost Planet counts "as a planet with a mine", so it is worth a mine's 1 (RB p.14), and it can take a
			// ring (open question 2's fallback): 1 + 2 (LF p.13). It is put on an empty space by a shortcut, through the
			// effects of its placement (PlaceLostPlanetActionHandler): no rule of the Lost Planet is the subject here
			var g = WithTheInstitute();
			var emptySpace = g.Game.BoardState.Map.Hexes.First(h => h.IsSpace && h.Buildings.Count == 0);
			var (lostPlanet, sector) = (emptySpace.Id, emptySpace.SectorId);
			g.EditGame(game =>
			{
				var moweyds = game.Players.Single(p => p.RaceId == Race.Moweyds).Id;
				new BuildingDeployedEffect(BuildingType.LostPlanet, lostPlanet) { PlayerId = moweyds, RecordsEvents = false }.ApplyTo(game);
				new HexColonizedEffect(PlanetType.LostPlanet, sector) { PlayerId = moweyds }.ApplyTo(game);
			});
			g.Expect($"power value of the Lost Planet on {lostPlanet}", 1, OwnBuilding(g, Race.Moweyds, lostPlanet).PowerValue);

			g.Play(Race.Moweyds, Ring(lostPlanet));

			var ringed = OwnBuilding(g, Race.Moweyds, lostPlanet);
			g.Expect($"the structure on {lostPlanet}", BuildingType.LostPlanet, ringed.Type);
			g.Expect($"power value of the ringed Lost Planet on {lostPlanet}", 3, ringed.PowerValue);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-20")]
		public void TheBigBuildingsTileAfterTheRing()
		{
			// RB p.14: the institute is worth 3, and the ring makes it 5 (LF p.13). RB p.24: the standard tile makes the institute
			// worth 4, so taken after the ring it makes 4 + 2 = 6; an advanced tile placed over it ends its effect (RB p.13), so
			// 3 + 2 = 5 again. Each tile comes with an upgrade of a trading station to a research lab (RB p.12). The stations,
			// the labs' cost (at most 5 credits and 3 ore, RB p.11) and the advanced tile's conditions (RB p.13: level 4 in its
			// area, a federation token green side up) are given by shortcuts. The standard tiles are dictated in the base game's
			// order, which puts the big buildings tile in the lower row: its research step is the player's choice (RB p.13)
			var g = RuleGame.StartLostFleet(s => s.StandardTiles = GameCatalog.InPlay<StandardTechnologyTileType>(Expansion.None).ToArray(), Race.Moweyds, Race.Terrans)
				.SkipSetupWithDefaults()
				.PlaceBuilding(Race.Moweyds, StartingHex, BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Moweyds, IceNextToTheStart, BuildingType.TradingStation);
			g.Expect("the big buildings tile in the lower row", true,
				g.Game.BoardState.ResearchBoard.FreeStandardTiles.Any(t => t.Type == StandardTechnologyTileType.PassiveBigBuildingsWorth4Power));
			g.Play(Race.Moweyds, Ring(StartingHex));
			g.Expect($"power value of the ringed institute on {StartingHex}", 5, OwnBuilding(g, Race.Moweyds, StartingHex).PowerValue);
			EndTheTurn(g);

			g.Edit(Race.Moweyds, state => (state.Resources.Credits, state.Resources.Ores) = (5, 3));
			g.Play(Race.Moweyds, UpgradeTo(IceNextToTheStart, BuildingType.ResearchLab));
			DeclineThePowerOffers(g);
			g.Play(Race.Moweyds, TechSteps.Standard(StandardTechnologyTileType.PassiveBigBuildingsWorth4Power));
			g.Expect($"power value of the ringed institute on {StartingHex} with the tile", 6, OwnBuilding(g, Race.Moweyds, StartingHex).PowerValue);
			g.Play(Race.Moweyds, new ResearchTechnologyAction { TrackId = ResearchTrackType.Science });

			g.SkipToRound(2);
			PassUntilTurnOf(g, Race.Moweyds);
			var station = FreePlanetBesideEither(g, IceNextToTheStart, StartingHex);
			var track = TechSteps.PutOnBoard(g, AdvancedTechnologyTileType.ActionGain3Ores);
			g.PlaceBuilding(Race.Moweyds, station, BuildingType.TradingStation)
				.Edit(Race.Moweyds, state =>
				{
					state.ResearchAdvancements.Single(a => a.Track == track).Steps = 4;
					state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits));
					(state.Resources.Credits, state.Resources.Ores) = (5, 3);
				});
			g.Play(Race.Moweyds, UpgradeTo(station, BuildingType.ResearchLab));
			DeclineThePowerOffers(g);
			g.Play(Race.Moweyds, TechSteps.Advanced(AdvancedTechnologyTileType.ActionGain3Ores, StandardTechnologyTileType.PassiveBigBuildingsWorth4Power));

			g.Expect($"power value of the ringed institute on {StartingHex} with the tile covered", 5, OwnBuilding(g, Race.Moweyds, StartingHex).PowerValue);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-20")]
		public void ALantidsMineOnARingedPlanetGainsNothing()
		{
			// RB p.20: the Lantids may build a mine on a planet an opponent colonized, next to the opponent's structure; it counts
			// as a normal mine, worth 1 (RB p.14). LF p.13: the ring raises "your structure on this planet", so only the Moweyds'
			// mine is worth 1 + 2. The Lantids start on the Terra planets 1-7 and 3-16; the Moweyds' mine on the Ice planet
			// 5outlined-0 is put by a shortcut, and the Lantids are given the Q.I.C. their range may need (RB p.11)
			var g = RuleGame.StartLostFleet(Race.Moweyds, Race.Lantids).SkipSetupWithDefaults()
				.PlaceBuilding(Race.Moweyds, StartingHex, BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Moweyds, IceNextToTheStart, BuildingType.Mine)
				.Edit(Race.Lantids, state => state.Resources.Qic = 5);
			g.Play(Race.Moweyds, Ring(IceNextToTheStart));
			g.Play(Race.Moweyds, new PassTurnAction());

			g.Play(Race.Lantids, new ColonizePlanetAction { TargetHexId = IceNextToTheStart });

			g.Expect($"power value of the Lantids' mine on {IceNextToTheStart}", 1, OwnBuilding(g, Race.Lantids, IceNextToTheStart).PowerValue);
			g.Expect($"power value of the Moweyds' ringed mine on {IceNextToTheStart}", 3, OwnBuilding(g, Race.Moweyds, IceNextToTheStart).PowerValue);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-20")]
		public void TheRingStaysWithThePlanet()
		{
			// LF p.13: the ring lies on the planet, under the structure, so an upgrade keeps it (the author's call 1). A mine
			// with a ring is worth 1 + 2; upgraded to a trading station, 2 + 2. The trading station's cost (RB p.11: at most 6
			// credits and 2 ore) is given
			var g = WithTheInstitute().PlaceBuilding(Race.Moweyds, IceNextToTheStart, BuildingType.Mine);
			g.Play(Race.Moweyds, Ring(IceNextToTheStart));
			g.Expect($"power value of the ringed mine on {IceNextToTheStart}", 3, OwnBuilding(g, Race.Moweyds, IceNextToTheStart).PowerValue);
			EndTheTurn(g);

			g.Edit(Race.Moweyds, state => (state.Resources.Credits, state.Resources.Ores) = (6, 2));
			g.Play(Race.Moweyds, UpgradeTo(IceNextToTheStart, BuildingType.TradingStation));

			var station = OwnBuilding(g, Race.Moweyds, IceNextToTheStart);
			g.Expect($"the structure on {IceNextToTheStart}", BuildingType.TradingStation, station.Type);
			g.Expect($"power value of the ringed trading station on {IceNextToTheStart}", 4, station.PowerValue);

			// RB p.24: with the standard tile the institute is worth 4, and the ring makes it 6. The tile is given before the
			// institute is put: the factory reads the tile only when it makes a structure, so a tile given by a shortcut after
			// the institute exists would leave the institute at 3, and the ring would make it 5
			var tile = RuleGame.StartLostFleet(Race.Moweyds, Race.Terrans).SkipSetupWithDefaults()
				.GiveTechnologyTile(Race.Moweyds, (int)StandardTechnologyTileType.PassiveBigBuildingsWorth4Power, advanced: false)
				.PlaceBuilding(Race.Moweyds, StartingHex, BuildingType.PlanetaryInstitute);
			tile.Expect($"power value of the institute on {StartingHex} with the tile", 4, OwnBuilding(tile, Race.Moweyds, StartingHex).PowerValue);
			tile.Play(Race.Moweyds, Ring(StartingHex));
			tile.Expect($"power value of the ringed institute on {StartingHex} with the tile", 6, OwnBuilding(tile, Race.Moweyds, StartingHex).PowerValue);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-20")]
		public void ANeighbourChargesTheRingedValue()
		{
			// RB p.17: a mine built within 2 spaces offers the highest power value there, for 1 VP fewer. The ringed institute is
			// worth 5 (LF p.13), so 5 power for 4 VP; without the ring, 3. The Moweyds' power (all 6 tokens in area I, room for
			// 12) and their 10 VP are given, so the whole value can be charged
			var g = WithTheInstitute();
			var (target, from) = StandardPlanetWithinTwoOf(g, StartingHex);
			g.Play(Race.Moweyds, Ring(StartingHex));
			g.Play(Race.Moweyds, new PassTurnAction());
			TheTerransBuildAMine(g, target, from);

			var offer = g.Player(Race.Moweyds).Actions.PendingDecision as ChargePowerDecision;
			g.Expect("Moweyds' offer after the Terrans' mine", 5, offer?.Amount);

			// The same mine without the ring: the Moweyds' turn is a research step (4 knowledge given)
			var unringed = WithTheInstitute().Edit(Race.Moweyds, state => state.Resources.Knowledge = 4);
			unringed.Play(Race.Moweyds, new ResearchTechnologyAction { TrackId = ResearchTrackType.Economy });
			unringed.Play(Race.Moweyds, new PassTurnAction());
			TheTerransBuildAMine(unringed, target, from);

			var plain = unringed.Player(Race.Moweyds).Actions.PendingDecision as ChargePowerDecision;
			unringed.Expect("Moweyds' offer without the ring", 3, plain?.Amount);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-20")]
		public void ARingCountsInAFederation()
		{
			// RB p.14: at least 7. The institute (3) and a trading station (2) side by side make 5: refused. With a ring on the
			// trading station (LF p.13) they make 3 + 4 = 7: formed
			var g = WithTheInstitute().PlaceBuilding(Race.Moweyds, IceNextToTheStart, BuildingType.TradingStation);
			g.Refuses(Race.Moweyds, Form(new[] { StartingHex, IceNextToTheStart }, Array.Empty<string>()), "enough power");

			var ringed = WithTheInstitute().PlaceBuilding(Race.Moweyds, IceNextToTheStart, BuildingType.TradingStation);
			ringed.Play(Race.Moweyds, Ring(IceNextToTheStart));
			EndTheTurn(ringed);
			ringed.Play(Race.Moweyds, Form(new[] { StartingHex, IceNextToTheStart }, Array.Empty<string>()));

			var federation = ringed.Player(Race.Moweyds).State.Federations.Single();
			ringed.Expect("Moweyds' federation", $"{IceNextToTheStart},{StartingHex}", Members(federation));
			ringed.Expect("the federation's power value", 7, federation.TotalPowerValue);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ARingOnAFederatedStructureRaisesTheRecordedTotal()
		{
			// The author's call 5: the federation keeps its makeup (RB p.20) and its recorded total rises by 2, as for an
			// upgrade. The institute (3), a trading station (2) and a research lab (2) make 7; the ring on the station makes 9
			var g = WithTheInstitute().PlaceBuilding(Race.Moweyds, IceNextToTheStart, BuildingType.TradingStation);
			var lab = FreePlanetBesideEither(g, IceNextToTheStart, StartingHex);
			g.PlaceBuilding(Race.Moweyds, lab, BuildingType.ResearchLab);
			g.Play(Race.Moweyds, Form(new[] { StartingHex, IceNextToTheStart, lab }, Array.Empty<string>()));
			g.Expect("the federation's power value when formed", 7, g.Player(Race.Moweyds).State.Federations.Single().TotalPowerValue);
			EndTheTurn(g);

			g.Play(Race.Moweyds, Ring(IceNextToTheStart));

			var federation = g.Player(Race.Moweyds).State.Federations.Single();
			g.Expect("the federation's power value after the ring", 9, federation.TotalPowerValue);
			g.Expect("the federation's planets after the ring", 3, federation.HexIds.Count);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-20")]
		public void OnceARound()
		{
			var g = WithTheInstitute().PlaceBuilding(Race.Moweyds, IceNextToTheStart, BuildingType.Mine);
			g.Play(Race.Moweyds, Ring(StartingHex));
			EndTheTurn(g);

			var refusal = g.Refuses(Race.Moweyds, Ring(IceNextToTheStart), "already placed");
			g.Expect("refused without an exception", true, refusal.Clean);

			// The ring of the round comes back with the next round
			g.SkipToRound(2);
			PassUntilTurnOf(g, Race.Moweyds);
			g.Play(Race.Moweyds, Ring(IceNextToTheStart));
			g.Expect("Moweyds' rings in round 2", $"{StartingHex},{IceNextToTheStart}", Rings(g));
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-20")]
		public void ItIsTheTurnsAction()
		{
			// LF p.13: "as an ACTION". After the ring the turn has no other action (4 knowledge given, so research would be paid)
			var g = WithTheInstitute().Edit(Race.Moweyds, state => state.Resources.Knowledge = 4);
			g.Play(Race.Moweyds, Ring(StartingHex));
			var research = g.Refuses(Race.Moweyds, new ResearchTechnologyAction { TrackId = ResearchTrackType.Economy }, "already taken");
			g.Expect("research refused without an exception", true, research.Clean);

			// Nor does the ring follow another action: a mine, whose cost is given
			var mine = WithTheInstitute().Edit(Race.Moweyds, state => (state.Resources.Ores, state.Resources.Credits) = (20, 20));
			mine.Play(Race.Moweyds, MineOn(IceNextToTheStart));
			DeclineThePowerOffers(mine);
			var ring = mine.Refuses(Race.Moweyds, Ring(StartingHex), "already taken");
			mine.Expect("the ring refused without an exception", true, ring.Clean);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-20")]
		public void OnlyOnAPlanetOfTheirsWithoutARing()
		{
			// LF p.13: "a planet that contains one of your buildings and does not already have a Power Ring"
			var g = WithTheInstitute();

			var terrans = g.Refuses(Race.Moweyds, Ring("1-7"), "one of your structures");
			g.Expect("a Terrans' planet refused without an exception", true, terrans.Clean);
			var freePlanet = g.Game.BoardState.Map.Hexes.First(h => h.PlanetType.HasValue && h.Buildings.Count == 0).Id;
			var free = g.Refuses(Race.Moweyds, Ring(freePlanet), "one of your structures");
			g.Expect("a free planet refused without an exception", true, free.Clean);
			var emptySpace = g.Game.BoardState.Map.Hexes.First(h => h.IsSpace).Id;
			var space = g.Refuses(Race.Moweyds, Ring(emptySpace), "one of your structures");
			g.Expect("empty space refused without an exception", true, space.Clean);
			var nowhere = g.Refuses(Race.Moweyds, Ring("nowhere"), "one of your structures");
			g.Expect("an unknown hex refused without an exception", true, nowhere.Clean);

			g.Play(Race.Moweyds, Ring(StartingHex));
			g.SkipToRound(2);
			PassUntilTurnOf(g, Race.Moweyds);
			var twice = g.Refuses(Race.Moweyds, Ring(StartingHex), "already has a power ring");
			g.Expect("a second ring on a planet refused without an exception", true, twice.Clean);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-20")]
		public void AGaiaformerOrASatelliteIsNoStructureToRing()
		{
			// LF p.13: the planet must "contain one of your buildings". That a Gaiaformer and a satellite are not such a
			// building is the author's reading (call 2), since the rulebook names only "buildings": a hex with only the Moweyds'
			// own of them cannot take a ring. They are put by a shortcut: no rule is the subject here.
			var g = WithTheInstitute();
			var freePlanet = g.Game.BoardState.Map.Hexes.First(h => h.PlanetType.HasValue && h.Buildings.Count == 0).Id;
			var emptySpace = g.Game.BoardState.Map.Hexes.First(h => h.IsSpace && h.Buildings.Count == 0).Id;
			g.EditGame(game =>
			{
				var moweyds = game.Players.Single(p => p.RaceId == Race.Moweyds);
				var planet = game.BoardState.Map.Hexes.Single(h => h.Id == freePlanet);
				planet.Buildings.Add(Building.Factory.Create(BuildingType.Gaiaformer, moweyds, planet.Id, planet.PlanetType));
				var space = game.BoardState.Map.Hexes.Single(h => h.Id == emptySpace);
				space.Buildings.Add(Building.Factory.Create(BuildingType.Satellite, moweyds, space.Id, space.PlanetType));
			});

			var gaiaformer = g.Refuses(Race.Moweyds, Ring(freePlanet), "one of your structures");
			g.Expect("a Gaiaformer alone refused without an exception", true, gaiaformer.Clean);
			var satellite = g.Refuses(Race.Moweyds, Ring(emptySpace), "one of your structures");
			g.Expect("a satellite alone refused without an exception", true, satellite.Clean);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-20")]
		public void SixRings()
		{
			// LF p.2: 6 rings in the box. Six are given by a shortcut, on hexes of the map: only their count matters
			var g = WithTheInstitute();
			var six = g.Game.BoardState.Map.Hexes.Where(h => h.Id != StartingHex).Take(6).Select(h => h.Id).ToList();
			g.Edit(Race.Moweyds, state => state.PowerRingHexIds = six);

			var refusal = g.Refuses(Race.Moweyds, Ring(StartingHex), "no power rings left");
			g.Expect("refused without an exception", true, refusal.Clean);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-20")]
		public void NoPowerChargedAndNoPoints()
		{
			// RB p.17 names only building a mine and upgrading (the author's call 3): a ring charges no neighbour's power and
			// scores nothing. A Terrans' mine within 2 spaces of the ringed planet is put by a shortcut
			var g = WithTheInstitute().PlaceBuilding(Race.Moweyds, IceNextToTheStart, BuildingType.Mine);
			var near = FreePlanetWithinTwoOf(g, IceNextToTheStart);
			g.PlaceBuilding(Race.Terrans, near, BuildingType.Mine);
			var terransPower = g.Player(Race.Terrans).State.Resources.Power.Clone();
			var points = g.Player(Race.Moweyds).State.Points;

			g.Play(Race.Moweyds, Ring(IceNextToTheStart));

			var terrans = g.Player(Race.Terrans);
			g.Expect("Terrans' decision after the ring", null, terrans.Actions.PendingDecision?.Type);
			g.Expect("Terrans' tokens in area I", terransPower.Bowl1, terrans.State.Resources.Power.Bowl1);
			g.Expect("Terrans' tokens in area II", terransPower.Bowl2, terrans.State.Resources.Power.Bowl2);
			g.Expect("Terrans' tokens in area III", terransPower.Bowl3, terrans.State.Resources.Power.Bowl3);
			g.Expect("Moweyds' points", points, g.Player(Race.Moweyds).State.Points);
			g.Expect("Moweyds' decision after the ring", PendingDecisionType.PerformConversionOrPassTurn, g.Player(Race.Moweyds).Actions.PendingDecision?.Type);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void RefusedWithoutTheInstituteOrToAnotherFaction()
		{
			// LF p.13: the ring is the action of the Moweyds' institute
			var g = RuleGame.StartLostFleet(Race.Moweyds, Race.Terrans).SkipSetupWithDefaults();
			var noInstitute = g.Refuses(Race.Moweyds, Ring(StartingHex), "planetary institute");
			g.Expect("refused without an exception", true, noInstitute.Clean);

			// GameManager checks the race only for a RaceAction: the handler refuses another faction with an institute
			var other = RuleGame.StartLostFleet(Race.Terrans, Race.Xenos).SkipSetupWithDefaults()
				.PlaceBuilding(Race.Terrans, "1-7", BuildingType.PlanetaryInstitute);
			var terrans = other.Refuses(Race.Terrans, Ring("1-7"), "Only the Moweyds");
			other.Expect("another faction refused without an exception", true, terrans.Clean);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void RefusedOutOfTurn()
		{
			// The ring is the turn's action (LF p.13, "as an ACTION"). Out of their turn the Moweyds are still the active player
			// for a decision, such as an offer of power, and GameManager leaves a move made then to its handler: the handler
			// refuses it, and the institute of the player whose turn it is stays unused
			var g = OfferPowerOutOfTurn(WithTheInstitute(), Race.Moweyds);

			var refusal = g.Refuses(Race.Moweyds, Ring(StartingHex), "It is not your turn");
			g.Expect("refused without an exception", true, refusal.Clean);
			g.Expect("Terrans' institute used", false, g.Player(Race.Terrans).Actions.HasUsedPlanetaryInstitute);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ARollbackReplaysTheRing()
		{
			// A rollback replays the stored moves from the game's start without validation, and nothing Edit arranged is in
			// that start: the Moweyds pay with what they start with, 15 credits and 6 ore (LF-FACTION-04, provisional: open
			// question 1 of the notes; when the owner gives the real numbers, check this test first). Their starting mine on I4-0
			// becomes a trading station (2 ore and at most 6 credits, RB p.13), then their institute (6 credits and 4 ore, LF
			// art Races/Boards_original/Moweyds.webp), after the Terrans pass; then the ring
			var g = RuleGame.StartLostFleet(Race.Moweyds, Race.Terrans).SkipSetupWithDefaults();
			g.Play(Race.Moweyds, UpgradeTo(StartingHex, BuildingType.TradingStation));
			DeclineThePowerOffers(g);
			g.Play(Race.Moweyds, new PassTurnAction());
			g.Play(Race.Terrans, Pass(FreeBooster(g)));
			g.Play(Race.Moweyds, UpgradeTo(StartingHex, BuildingType.PlanetaryInstitute));
			DeclineThePowerOffers(g);
			g.Play(Race.Moweyds, new PassTurnAction());
			g.Play(Race.Moweyds, Ring(StartingHex));
			var ring = g.Game.Actions.Last().Id;
			g.Play(Race.Moweyds, new PassTurnAction());

			var rolledBack = g.GameAtAction(ring);
			var moweyds = rolledBack.Players.Single(p => p.RaceId == Race.Moweyds);
			var institute = rolledBack.BoardState.Map.Hexes.Single(h => h.Id == StartingHex).Buildings.Single(b => b.PlayerId == moweyds.Id);
			g.Expect("Moweyds' rings", StartingHex, string.Join(",", moweyds.State.PowerRingHexIds ?? new List<string>()));
			g.Expect($"the structure on {StartingHex}", BuildingType.PlanetaryInstitute, institute.Type);
			g.Expect($"power value of the institute on {StartingHex}", 5, institute.PowerValue);
			g.Expect("Moweyds' institute used", true, moweyds.Actions.HasUsedPlanetaryInstitute);
		}

		private static MoweydsPlacePowerRingAction Ring(string hexId) => new() { HexId = hexId };

		/// <summary>Round 1, the Moweyds first, their institute on I4-0 in place of their starting mine. A shortcut.</summary>
		private static RuleGame WithTheInstitute()
		{
			return RuleGame.StartLostFleet(Race.Moweyds, Race.Terrans).SkipSetupWithDefaults()
				.PlaceBuilding(Race.Moweyds, StartingHex, BuildingType.PlanetaryInstitute);
		}

		/// <summary>The Moweyds end their turn and the Terrans pass for the round, so that the Moweyds play on.</summary>
		private static void EndTheTurn(RuleGame g)
		{
			g.Play(Race.Moweyds, new PassTurnAction());
			PassUntilTurnOf(g, Race.Moweyds);
		}

		private static void DeclineThePowerOffers(RuleGame g)
		{
			while (g.Game.ActivePlayer?.Actions.PendingDecision is ChargePowerDecision)
			{
				g.Play(g.ActiveRace, new ChargePowerAction { Accepted = false });
			}
		}

		/// <summary>
		/// The Terrans build a mine on the standard planet target from their mine put by a shortcut on from, at distance 1. Its
		/// cost is given: at most 3 terraforming steps of 3 ore, then 1 ore and 2 credits (RB p.11). The Moweyds' power is set to
		/// 6 tokens in area I and their VP to 10, so that their offer is the power value alone.
		/// </summary>
		private static void TheTerransBuildAMine(RuleGame g, string target, string from)
		{
			g.PlaceBuilding(Race.Terrans, from, BuildingType.Mine)
				.Edit(Race.Terrans, state => (state.Resources.Ores, state.Resources.Credits) = (20, 10))
				.Edit(Race.Moweyds, state =>
				{
					SetPower(state, 6, 0, 0);
					state.Points = 10;
				});
			g.Play(Race.Terrans, MineOn(target));
		}

		/// <summary>
		/// A free standard planet within 2 spaces of the hex, the Terrans' Terra first, and a free planet at distance 1 of it for
		/// the Terrans' mine that gives them the range, neither the hex itself.
		/// </summary>
		private static (string Target, string From) StandardPlanetWithinTwoOf(RuleGame g, string hexId)
		{
			var hex = g.Hex(hexId);
			var pair = g.Game.BoardState.Map.Hexes
				.Where(t => t.PlanetType is { } type && TerraformingBoard.StandardTypes.Contains(type) && t.Buildings.Count == 0 && MapService.Distance(t, hex) <= 2)
				.OrderBy(t => t.PlanetType == PlanetType.Terra ? 0 : 1)
				.Select(t => (Target: t.Id, From: g.Game.BoardState.Map.Hexes
					.FirstOrDefault(f => f.Id != hexId && f.Id != t.Id && IsFreeForAMine(f) && MapService.Distance(f, t) == 1)?.Id))
				.FirstOrDefault(p => p.From != null);
			if (pair.Target == null)
			{
				throw new InvalidOperationException($"The board has no free standard planet within 2 spaces of {hexId} with a free planet beside it: it changed");
			}
			return (pair.Target, pair.From!);
		}

		/// <summary>A free planet at distance 1 of either hex; the distance is asserted, so the three structures are one group.</summary>
		private static string FreePlanetBesideEither(RuleGame g, string first, string second)
		{
			var a = g.Hex(first);
			var b = g.Hex(second);
			var lab = g.Game.BoardState.Map.Hexes
				.FirstOrDefault(h => IsFreeForAMine(h) && (MapService.Distance(h, a) == 1 || MapService.Distance(h, b) == 1))
				?? throw new InvalidOperationException($"The board has no free planet beside {first} or {second}: it changed");
			g.Expect($"distance of {lab.Id} from {first} or {second}", 1, Math.Min(MapService.Distance(lab, a), MapService.Distance(lab, b)));
			return lab.Id;
		}

		/// <summary>A free planet within 2 spaces of the hex, not the Moweyds' institute.</summary>
		private static string FreePlanetWithinTwoOf(RuleGame g, string hexId)
		{
			var hex = g.Hex(hexId);
			var near = g.Game.BoardState.Map.Hexes
				.FirstOrDefault(h => h.Id != StartingHex && IsFreeForAMine(h) && MapService.Distance(h, hex) <= 2)
				?? throw new InvalidOperationException($"The board has no free planet within 2 spaces of {hexId}: it changed");
			return near.Id;
		}

		private static bool IsFreeForAMine(Hex h)
		{
			return h.PlanetType is { } type && type != PlanetType.Transdim && type != PlanetType.LostPlanet && h.Buildings.Count == 0;
		}

		private static Building OwnBuilding(RuleGame g, Race race, string hexId)
		{
			var playerId = g.Player(race).Id;
			return g.Hex(hexId).Buildings.Single(b => b.PlayerId == playerId);
		}

		private static string Rings(RuleGame g)
		{
			return string.Join(",", g.Player(Race.Moweyds).State.PowerRingHexIds ?? new List<string>());
		}
	}
}
