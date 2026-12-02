using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Federations.FederationSteps;
using static Rules.Test.Races.RaceSteps;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.Races
{
	/// <summary>
	/// The Ivits, their single federation and their space stations (RB p.6, p.19, p.20; FAQ "Can the Ivits place a space
	/// station"). Their faction board, as printed: 4 ore, 15 credits, 3 knowledge and 1 Q.I.C., 2 power tokens in area I
	/// and 4 in area II, no research level. 2-player games on the 2-player introductory map, the Ivits first: their planetary
	/// institute stands on the Oxide planet 1-18, the Terrans' starting mines on 1-7 and 3-16. Around 1-18: the Volcanic
	/// planet 1-17 and the empty spaces 1-16, 2-5 and 3-3 touch it; 2-5 touches the Desert planet 2-10 and the Ice planet 2-7
	/// too, which touch each other; the empty space 2-2 touches 2-7 and the Titanium planet 2-0, which touches the Volcanic
	/// planet 2-1.
	/// </summary>
	public class IvitsTests
	{
		[Fact]
		[Trait("Rule", "RACE-IVITS-01")]
		public void TheIvitsStartWithTheirFactionBoardsResources()
		{
			// RB p.6: ore, knowledge and credits on the printed starting spaces of the resource track (4, 3 and 15 on the Ivits'
			// board), the Q.I.C. below the name (1), the power tokens printed in each area (2 in area I, 4 in area II); the board
			// shows no research level
			var g = ChosenFirst(Race.Ivits);

			ExpectResources(g, Race.Ivits, ore: 4, credits: 15, knowledge: 3, qic: 1);
			ExpectStartingPower(g, Race.Ivits, 2, 4, 0);
			ExpectResearchLevels(g, Race.Ivits, null);
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-02")]
		public void TheIvitsHomePlanetTypeIsOxide()
		{
			// RB p.20: the Ivits' planet type is Oxide, and their planetary institute goes on a red planet at setup. 1-6 is
			// Swamp, 1-18 Oxide
			var g = RuleGame.Start(Race.Ivits, Race.Terrans);
			g.Play(Race.Terrans, Mine("1-7"));
			g.Play(Race.Terrans, Mine("3-16"));

			g.Refuses(Race.Ivits, Mine("1-6"), "not of its native planet type");
			g.Play(Race.Ivits, Mine("1-18"));

			g.Expect("structure on 1-18", BuildingType.PlanetaryInstitute, g.Hex("1-18").Buildings.Single().Type);
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-03")]
		public void TheIvitsPlaceNoStartingMines()
		{
			// RB p.19, p.20: the Ivits place no mines at setup. Though they play first, the Terrans place both their mines first
			var g = RuleGame.Start(Race.Ivits, Race.Terrans);

			g.Expect("first to place", Race.Terrans, g.ActiveRace);
			g.Play(Race.Terrans, Mine("1-7"));
			g.Expect("second to place", Race.Terrans, g.ActiveRace);
			g.Play(Race.Terrans, Mine("3-16"));
			g.Play(Race.Ivits, Mine("1-18"));

			g.Expect("Ivits mines", 0, g.Player(Race.Ivits).State.Buildings.Mines);
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-04")]
		public void TheIvitsPlaceTheirPlanetaryInstituteAfterEveryStartingMineTheXenosThirdIncluded()
		{
			// RB p.19, p.20: after every other player has placed their mines, the Xenos' third included, the Ivits place their
			// planetary institute on a red planet
			var g = RuleGame.Start(Race.Ivits, Race.Xenos);
			g.Play(Race.Xenos, Mine("1-8"));
			g.Play(Race.Xenos, Mine("2-10"));
			g.Expect("player placing after the Xenos' second mine", Race.Xenos, g.ActiveRace);
			g.Play(Race.Xenos, Mine("3-18"));

			g.Expect("player placing after the Xenos' third mine", Race.Ivits, g.ActiveRace);
			g.Play(Race.Ivits, Mine("1-18"));

			g.Expect("structure on 1-18", BuildingType.PlanetaryInstitute, g.Hex("1-18").Buildings.Single().Type);
			g.Expect("Ivits planetary institute", true, g.Player(Race.Ivits).State.Buildings.PlanetaryInstitute);
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-05")]
		public void TheIvitsHaveASingleFederation()
		{
			// RB p.20: the Ivits have only one federation for the whole game: their second federation action leaves them one
			var g = WithFirstFederation();

			g.Play(Race.Ivits, Expansion());

			g.Expect("Ivits federations", 1, g.Player(Race.Ivits).State.Federations.Count);
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-06")]
		public void TheIvitsSecondFederationActionAddsPlanetsToTheirFederation()
		{
			// RB p.20: after the first federation the federation action connects planets to it instead of forming a new one
			var g = WithFirstFederation();

			g.Play(Race.Ivits, Expansion());

			var federation = g.Player(Race.Ivits).State.Federations.Single();
			g.Expect("Ivits federation", "1-17,1-18,2-0,2-1,2-10,2-2,2-5,2-7", Members(federation));
			g.Expect("Ivits federation power value", 14, federation.TotalPowerValue);
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-07")]
		public void AnIvitsExpansionMustBringTheFederationToSevenTimesTokensPlusOne()
		{
			// RB p.20: with 1 token the expansion must bring the federation to at least 7 x 2 = 14. The academies on 2-7 and
			// 2-0 (3 + 3) bring it to 13 only: here 2-1, next to 2-0, holds no mine
			var g = WithFirstFederation().EditGame(game =>
			{
				game.BoardState.Map.Hexes.Single(h => h.Id == "2-1").Buildings.Clear();
				game.Players.Single(p => p.RaceId == Race.Ivits).State.Buildings.Mines -= 1;
			});

			g.Refuses(Race.Ivits, Form(new[] { "2-7", "2-0" }, new[] { "2-2" }, FederationTokenType.Ores), "doesn't have enough power");
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-07")]
		public void TheTerraformingLevelFiveTokenDoesNotRaiseAnIvitsExpansion()
		{
			// RB p.20: X is the federation tokens owned plus one, the token of level 5 of Terraforming not counted. The Ivits'
			// federation has grown to 14 with its one token: besides 1-18, 1-17 and 2-10 (7) it holds the academies on 2-7 and
			// 2-0 (3 + 3), the satellite on 2-2 and a space station on 1-16 (1). They also hold level 5 of Terraforming and its
			// token (RB p.22). X = 1 + 1 = 2, so 14 is needed: an expansion adding only the mine on 2-1 (1), next to 2-0, brings
			// 15 and takes its token. Counting the level-5 token, X would be 3 and 21 needed. The growth, the level and its token
			// are arranged
			var g = WithFirstFederation().EditGame(game =>
			{
				var ivits = game.Players.Single(p => p.RaceId == Race.Ivits);
				game.BoardState.Map.Hexes.Single(h => h.Id == "2-2").Buildings.Add(Building.Factory.Create(BuildingType.Satellite, ivits, "2-2", null));
				game.BoardState.Map.Hexes.Single(h => h.Id == "1-16").Buildings.Add(Building.Factory.Create(BuildingType.IvitsSpaceStation, ivits, "1-16", null));
				ivits.State.Buildings.Satellites += 1;
				ivits.State.Buildings.IvitsSpaceStations += 1;
				var federation = ivits.State.Federations.Single();
				federation.HexIds.AddRange(new[] { "2-7", "2-2", "2-0", "1-16" });
				federation.TotalPowerValue += 7;
				federation.NumBuildings += 2;
				ivits.State.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Terraformation).Steps = 5;
				ivits.State.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Knowledge));
			});
			g.Expect("Ivits federation power value before the expansion", 14, g.Player(Race.Ivits).State.Federations.Single().TotalPowerValue);

			g.Play(Race.Ivits, Form(new[] { "2-1" }, new string[0], FederationTokenType.Ores));

			g.Expect("Ivits Ores tokens", 1, g.Player(Race.Ivits).State.FederationTokens.Count(t => t.Type == FederationTokenType.Ores));
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-07")]
		public void AnUpgradeInTheIvitsFederationRaisesItsPowerValueForTheNextExpansion()
		{
			// RB p.20: the expansion counts the total power value of the federation's structures. After the first federation
			// (7, one token) the Ivits build a mine on the Ice planet 2-7, next to 2-10, which joins it (RB p.14: 8), and upgrade
			// it to a trading station (RB p.13: 2, so 9). The academy on 2-0 (3) and the trading station on 2-1 (2), joined by a
			// satellite on 2-2, then bring it to 14 = 7 x 2. Without the upgrade it would be 13, too little
			var g = WithFederationStructures().Edit(Race.Ivits, state =>
			{
				state.Resources.Qic = 2;
				state.Resources.Ores = 15;
				state.Resources.Credits = 20;
			});
			g.Play(Race.Ivits, FirstFederation());
			EndTurn(g, Race.Ivits);
			g.Play(Race.Ivits, MineOn("2-7"));
			g.Play(Race.Ivits, new PassTurnAction());
			g.Play(Race.Ivits, UpgradeTo("2-7", BuildingType.TradingStation));
			g.Play(Race.Ivits, new PassTurnAction());
			g.PlaceBuilding(Race.Ivits, "2-0", BuildingType.AcademyRight)
				.PlaceBuilding(Race.Ivits, "2-1", BuildingType.TradingStation);

			g.Play(Race.Ivits, Form(new[] { "2-0", "2-1" }, new[] { "2-2" }, FederationTokenType.Ores));

			var federation = g.Player(Race.Ivits).State.Federations.Single();
			g.Expect("Ivits federation power value", 14, federation.TotalPowerValue);
			g.Expect("Ivits Ores tokens", 1, g.Player(Race.Ivits).State.FederationTokens.Count(t => t.Type == FederationTokenType.Ores));
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-07")]
		[Trait("Rule", "TILE-ADV-09")]
		public void WithTheFourPowerTileCoveredAnAcademyUpgradedInTheIvitsFederationAddsOne()
		{
			// RB p.24: once an advanced tile covers the 4-power tile, the institute and the academies are worth 3 again; RB p.14,
			// p.20: the federation counts its structures' power values. The Ivits take the 4-power tile with a research lab on
			// 1-17, then cover it with the advanced tile above Terraforming (its conditions arranged, RB p.13). Their federation
			// of 1-18, 1-17 and 2-10 is worth 3 + 2 + 2 = 7; the lab on 2-10 becomes an academy worth 3 (8); trading stations on
			// 2-0 and 2-1 (satellite on 2-2) and on 4-0 (satellite on 2-15), 6 in all, bring it to 14
			var g = WithLabInFederationStructures();
			g.Play(Race.Ivits, UpgradeTo("1-17", BuildingType.ResearchLab));
			g.Play(Race.Ivits, new ChooseTechnologyTileAction { TileId = (int)StandardTechnologyTileType.PassiveBigBuildingsWorth4Power });
			g.Play(Race.Ivits, new ResearchTechnologyAction { TrackId = ResearchTrackType.Science });
			EndTurn(g, Race.Ivits);
			Technology.TechSteps.ReadyForAdvancedTile(g, Race.Ivits, AdvancedTechnologyTileType.ActionGain1Qic5Credits);
			g.Play(Race.Ivits, Technology.TechSteps.Advanced(AdvancedTechnologyTileType.ActionGain1Qic5Credits, StandardTechnologyTileType.PassiveBigBuildingsWorth4Power));
			g.Play(Race.Ivits, new ResearchTechnologyAction { TrackId = ResearchTrackType.Science });
			g.Play(Race.Ivits, new PassTurnAction());
			g.Edit(Race.Ivits, state => state.Resources.Qic = 3);
			g.Play(Race.Ivits, FirstFederation());
			g.Play(Race.Ivits, new PassTurnAction());
			UpgradeLabToAcademy(g);
			g.PlaceBuilding(Race.Ivits, "4-0", BuildingType.TradingStation);

			g.Play(Race.Ivits, Form(new[] { "2-0", "2-1", "4-0" }, new[] { "2-2", "2-15" }, FederationTokenType.Ores));

			g.Expect("Ivits federation power value", 14, g.Player(Race.Ivits).State.Federations.Single().TotalPowerValue);
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-07")]
		public void AnAcademyUpgradedInTheIvitsFederationAddsOneForTheNextExpansion()
		{
			// RB p.13, p.20: a research lab (2) upgraded to an academy (3) raises the federation by 1. First federation: the
			// institute on 1-18 (3), trading station on 1-17 (2) and research lab on 2-10 (2) by a satellite on 2-5, 7. The lab
			// becomes an academy (8); trading stations on 2-0 and 2-1 (satellite on 2-2) and on the Titanium planet 4-0 (satellite
			// on 2-15, next to 2-10), 6 in all, then bring it to 14 = 7 x 2
			var g = WithLabInFederationStructures();
			g.Play(Race.Ivits, FirstFederation());
			EndTurn(g, Race.Ivits);
			UpgradeLabToAcademy(g);
			g.PlaceBuilding(Race.Ivits, "4-0", BuildingType.TradingStation);

			g.Play(Race.Ivits, Form(new[] { "2-0", "2-1", "4-0" }, new[] { "2-2", "2-15" }, FederationTokenType.Ores));

			g.Expect("Ivits federation power value", 14, g.Player(Race.Ivits).State.Federations.Single().TotalPowerValue);
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-07")]
		[Trait("Rule", "TILE-STD-13")]
		public void WithTheFourPowerTileAnAcademyUpgradedInTheIvitsFederationAddsTwo()
		{
			// RB p.24: with the standard tile, the institute and the academies are worth 4. The Ivits take it first (the Q.I.C.
			// action, RB p.23, with a step in Science), so their federation of 1-18, 1-17 and 2-10 is worth 4 + 2 + 2 = 8. The lab
			// on 2-10 becomes an academy worth 4 (10); trading stations on 2-0 and 2-1 (4, satellite on 2-2) then bring it to 14
			var g = WithLabInFederationStructures();
			g.Play(Race.Ivits, new QicAction { ActionId = QicActionType.GainTechnologyTile });
			g.Play(Race.Ivits, new ChooseTechnologyTileAction { TileId = (int)StandardTechnologyTileType.PassiveBigBuildingsWorth4Power });
			g.Play(Race.Ivits, new ResearchTechnologyAction { TrackId = ResearchTrackType.Science });
			EndTurn(g, Race.Ivits);
			g.Play(Race.Ivits, FirstFederation());
			g.Play(Race.Ivits, new PassTurnAction());
			UpgradeLabToAcademy(g);

			g.Play(Race.Ivits, Form(new[] { "2-0", "2-1" }, new[] { "2-2" }, FederationTokenType.Ores));

			g.Expect("Ivits federation power value", 14, g.Player(Race.Ivits).State.Federations.Single().TotalPowerValue);
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-08")]
		public void EachIvitsExpansionGainsAFederationToken()
		{
			// RB p.20: each expansion gains a federation token by the normal rules (RB p.14): one from the supply
			var g = WithFirstFederation();
			var supply = Supply(g, FederationTokenType.Ores);

			g.Play(Race.Ivits, Expansion());

			var tokens = g.Player(Race.Ivits).State.FederationTokens.Select(t => t.Type).OrderBy(t => t).ToList();
			g.Expect("Ivits federation tokens", "Credits,Ores", string.Join(",", tokens));
			g.Expect("Ores tokens in the supply", supply - 1, Supply(g, FederationTokenType.Ores));
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-09")]
		public void AnIvitsExpansionNeedsNoPlanetNextToTheFederationLeftOut()
		{
			// RB p.14, p.20: a planet next to the federation belongs to it. The Ivits' federation (7, one token) needs 7 more. The
			// trading station on 2-17, the trading station on 4-4 and the academy on 4-0 make 7 and touch 2-10 of the federation
			// by one satellite on 2-15; the lab on 2-7 touches 2-10 too, so it joins whatever is formed. The academy on 2-0 is
			// joined to the lab by a satellite on 2-2: 2 satellites where 1 will do: refused
			var g = WithFederationStructures().Edit(Race.Ivits, state => state.Resources.Qic = 4);
			g.Play(Race.Ivits, FirstFederation());
			g.Play(Race.Ivits, new PassTurnAction());
			PassUntilTurnOf(g, Race.Ivits);
			g.PlaceBuilding(Race.Ivits, "2-7", BuildingType.ResearchLab)
				.PlaceBuilding(Race.Ivits, "2-0", BuildingType.AcademyRight)
				.PlaceBuilding(Race.Ivits, "4-0", BuildingType.AcademyLeft)
				.PlaceBuilding(Race.Ivits, "4-4", BuildingType.TradingStation)
				.PlaceBuilding(Race.Ivits, "2-17", BuildingType.TradingStation);

			g.Refuses(Race.Ivits, Form(new[] { "4-0", "2-0" }, new[] { "2-15", "2-2" }, FederationTokenType.Ores), "fewer buildings");
			g.Play(Race.Ivits, Form(new[] { "4-0" }, new[] { "2-15" }, FederationTokenType.Ores));

			g.Expect("Ivits federation", "1-17,1-18,2-10,2-15,2-17,2-5,2-7,4-0,4-4", Members(g.Player(Race.Ivits).State.Federations.Single()));
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-09")]
		public void AnIvitsExpansionMustConnectItsPlanetsToTheFederation()
		{
			// RB p.20: the other federation rules apply, so the planets added must be connected (RB p.14). Without the satellite
			// on 2-2, 2-0 and 2-1 are a space away from 2-7 and the federation
			var g = WithFirstFederation();

			g.Refuses(Race.Ivits, Form(new[] { "2-7", "2-0", "2-1" }, new string[0], FederationTokenType.Ores), "not connected");
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-10")]
		public void EachIvitsSatelliteCostsOneQic()
		{
			// RB p.20: in the Ivits' federation action each satellite costs 1 Q.I.C. instead of a power token. Their first
			// federation has one satellite, on 2-5
			var g = WithFederationStructures().Edit(Race.Ivits, state => state.Resources.Qic = 2);
			var before = g.Player(Race.Ivits).State.Resources.Clone();

			g.Play(Race.Ivits, FirstFederation());

			var after = g.Player(Race.Ivits).State.Resources;
			g.Expect("Ivits Q.I.C. spent", 1, before.Qic - after.Qic);
			g.Expect("Ivits tokens in areas I, II and III", before.Power.Bowl1 + before.Power.Bowl2 + before.Power.Bowl3, after.Power.Bowl1 + after.Power.Bowl2 + after.Power.Bowl3);
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-11")]
		public void ThePlanetaryInstitutesActionPlacesASpaceStationOnAnEmptySpace()
		{
			// RB p.20: as a special action, the Ivits place a space station on an accessible space with no planet. The Volcanic
			// planet 1-17 is refused; the empty space 1-16, next to 1-18, takes it
			var g = Start();

			g.Refuses(Race.Ivits, Station("1-17"), "actually a planet");
			g.Play(Race.Ivits, Station("1-16"));

			g.Expect("structure on 1-16", BuildingType.IvitsSpaceStation, g.Hex("1-16").Buildings.Single().Type);
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-11")]
		public void ASpaceStationCannotGoWhereASpaceStationStands()
		{
			// RB p.20: the space must hold no other space station. After a station on 1-16 in round 1, the Ivits try the same
			// space, next to 1-18, in round 2. The engine words the refusal as one of range
			var g = Start();
			g.Play(Race.Ivits, Station("1-16"));
			g.Play(Race.Ivits, new PassTurnAction());
			g.Play(Race.Terrans, Pass(FreeBooster(g)));
			g.Play(Race.Ivits, Pass(FreeBooster(g)));
			g.SkipToRound(2);
			PassUntilTurnOf(g, Race.Ivits);

			g.Refuses(Race.Ivits, Station("1-16"), "not in range");
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-11")]
		public void TheIvitsPlaceOneSpaceStationPerRound()
		{
			// RB p.16, p.20: the station is the planetary institute's special action, once per round. After a station on 1-16
			// the Ivits end their turn, the Terrans pass, and a second one on 3-3, next to 1-18, is refused
			var g = Start();
			g.Play(Race.Ivits, Station("1-16"));
			g.Play(Race.Ivits, new PassTurnAction());
			g.Play(Race.Terrans, Pass(FreeBooster(g)));

			g.Refuses(Race.Ivits, Station("3-3"), "already placed");
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-12")]
		public void ASpaceStationIsPlacedWithinRangeLikeAMine()
		{
			// RB p.20: the space must be accessible by the rules of the mine action (RB p.11): range 1 at level 0 of Navigation,
			// 1 more for each Q.I.C. spent. The empty space 2-2 is 2 spaces from 1-18
			var g = Start().Edit(Race.Ivits, state => state.Resources.Qic = 0);
			g.Refuses(Race.Ivits, Station("2-2"), "not in range");
			g.Edit(Race.Ivits, state => state.Resources.Qic = 1);

			g.Play(Race.Ivits, Station("2-2"));

			g.Expect("structure on 2-2", BuildingType.IvitsSpaceStation, g.Hex("2-2").Buildings.Single().Type);
			g.Expect("Ivits Q.I.C. left", 0, g.Player(Race.Ivits).State.Resources.Qic);
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-13")]
		public void TheIvitsHaveSixSpaceStations()
		{
			// RB p.6: the Ivits take six space stations. With six on the board a seventh is refused
			var g = Start().EditGame(game =>
			{
				var ivits = game.Players.Single(p => p.RaceId == Race.Ivits);
				foreach (var hexId in new[] { "4-9", "4-13", "4-14", "4-16", "4-17", "4-18" })
				{
					game.BoardState.Map.Hexes.Single(h => h.Id == hexId).Buildings.Add(Building.Factory.Create(BuildingType.IvitsSpaceStation, ivits, hexId, null));
				}
				ivits.State.Buildings.IvitsSpaceStations = 6;
			});

			g.Refuses(Race.Ivits, Station("1-16"), "space stations left");
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-14")]
		public void ASpaceStationJoinsAFederationWithPowerValueOne()
		{
			// RB p.20: a space station can be connected like a planet and counts as power value 1. The planetary institute on
			// 1-18 (3), a trading station on 1-17 (2), a station on 2-5 (1) and a mine on 2-10 (1) touch in a chain: 7 with no
			// satellite (RB p.14)
			var g = Start()
				.PlaceBuilding(Race.Ivits, "1-17", BuildingType.TradingStation)
				.PlaceBuilding(Race.Ivits, "2-10", BuildingType.Mine);
			g.Play(Race.Ivits, Station("2-5"));
			EndTurn(g, Race.Ivits);
			var qic = g.Player(Race.Ivits).State.Resources.Qic;

			g.Play(Race.Ivits, Form(new[] { "1-18", "1-17", "2-5", "2-10" }, new string[0]));

			var state = g.Player(Race.Ivits).State;
			g.Expect("Ivits federation", "1-17,1-18,2-10,2-5", Members(state.Federations.Single()));
			g.Expect("Ivits federation power value", 7, state.Federations.Single().TotalPowerValue);
			g.Expect("Ivits Q.I.C. spent", 0, qic - state.Resources.Qic);
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-14")]
		public void ASpaceStationAwayFromTheIvitsFederationStaysOutOfIt()
		{
			// RB p.20: a space station is part of a federation only when connected to it (RB p.14: a federation is made of
			// touching planets and satellites). After the first federation of 1-18, 1-17 and 2-10 with its satellite on 2-5 (7),
			// the Ivits place a station on the empty space 1-13, 2 spaces from 1-18 (1 Q.I.C.), touching no member of the
			// federation: the federation keeps its members and its power value
			var g = WithFederationStructures().Edit(Race.Ivits, state => state.Resources.Qic = 2);
			g.Play(Race.Ivits, FirstFederation());
			g.Play(Race.Ivits, new PassTurnAction());
			PassUntilTurnOf(g, Race.Ivits);

			g.Play(Race.Ivits, Station("1-13"));

			var federation = g.Player(Race.Ivits).State.Federations.Single();
			g.Expect("structure on 1-13", BuildingType.IvitsSpaceStation, g.Hex("1-13").Buildings.Single().Type);
			g.Expect("Ivits federation", "1-17,1-18,2-10,2-5", Members(federation));
			g.Expect("Ivits federation power value", 7, federation.TotalPowerValue);
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-15")]
		public void PlacingASpaceStationGivesNoPowerOffers()
		{
			// RB p.20: a space station is not a structure, so its placing lets no opponent charge power. The Terrans' mine on
			// 2-10 touches 2-5; its power value of 1 would charge their token in area I (RB p.17)
			var g = Start()
				.PlaceBuilding(Race.Terrans, "2-10", BuildingType.Mine)
				.Edit(Race.Terrans, state => SetPower(state, 1, 0, 0));

			g.Play(Race.Ivits, Station("2-5"));

			g.Expect("Terrans decision after the station", null, g.Player(Race.Terrans).Actions.PendingDecision?.Type);
			ExpectPower(g, Race.Terrans, 1, 0, 0);
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-16")]
		public void RangeCountsFromASpaceStation()
		{
			// RB p.20: range can be counted from a space station. The Ice planet 2-7 is 2 spaces from 1-18 but touches the station
			// on 2-5: with no Q.I.C. the Ivits build there
			var g = Start();
			g.Play(Race.Ivits, Station("2-5"));
			EndTurn(g, Race.Ivits);
			g.Edit(Race.Ivits, state =>
			{
				state.Resources.Qic = 0;
				state.Resources.Ores = 15;
				state.Resources.Credits = 15;
			});

			g.Play(Race.Ivits, new ColonizePlanetAction { TargetHexId = "2-7" });

			g.Expect("structure on 2-7", BuildingType.Mine, g.Hex("2-7").Buildings.Single().Type);
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-16")]
		[Trait("Rule", "ACT-MINE-11")]
		public void RangeCountsFromASpaceStationSharingItsSpaceWithASatellite()
		{
			// RB p.20: range can be counted from a space station; FAQ "Can the Ivits place a space station": the station may share
			// its space with satellites. With a Terrans satellite on 2-5, the station there still reaches the Ice planet 2-7 with
			// no Q.I.C.; RB p.11 rules out only a satellite of the player's own as a starting point
			var g = Start().EditGame(game =>
			{
				var terrans = game.Players.Single(p => p.RaceId == Race.Terrans);
				game.BoardState.Map.Hexes.Single(h => h.Id == "2-5").Buildings.Add(Building.Factory.Create(BuildingType.Satellite, terrans, "2-5", null));
				terrans.State.Buildings.Satellites += 1;
			});
			g.Play(Race.Ivits, Station("2-5"));
			EndTurn(g, Race.Ivits);
			g.Edit(Race.Ivits, state =>
			{
				state.Resources.Qic = 0;
				state.Resources.Ores = 15;
				state.Resources.Credits = 15;
			});

			List<string> offered = null;
			g.EditGame(game => offered = new MapService(game.BoardState.Map)
				.GetHexesColonizableBy(game.Players.Single(p => p.RaceId == Race.Ivits))
				.Select(h => h.hex.Id)
				.ToList());
			g.Expect("2-7 among the planets the website offers", true, offered.Contains("2-7"));

			g.Play(Race.Ivits, new ColonizePlanetAction { TargetHexId = "2-7" });

			g.Expect("structure on 2-7", BuildingType.Mine, g.Hex("2-7").Buildings.Single().Type);
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-16")]
		public void ASpaceStationIsNoColonizedPlanetToUpgrade()
		{
			// RB p.20: a space station does not count as a colonized planet: there is no structure on it to upgrade (RB p.13). The
			// Ivits can pay a trading station
			var g = Start();
			g.Play(Race.Ivits, Station("2-5"));
			EndTurn(g, Race.Ivits);
			g.Edit(Race.Ivits, state =>
			{
				state.Resources.Ores = 15;
				state.Resources.Credits = 15;
			});

			g.Refuses(Race.Ivits, UpgradeTo("2-5", BuildingType.TradingStation), "cannot be upgraded");
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-17")]
		public void ASpaceStationGoesOnASpaceWithASatellite()
		{
			// FAQ "Can the Ivits place a space station": a space station can go on a space holding satellites. The Terrans have a
			// satellite on 2-5
			var g = Start().EditGame(game =>
			{
				var terrans = game.Players.Single(p => p.RaceId == Race.Terrans);
				game.BoardState.Map.Hexes.Single(h => h.Id == "2-5").Buildings.Add(Building.Factory.Create(BuildingType.Satellite, terrans, "2-5", null));
				terrans.State.Buildings.Satellites += 1;
			});

			g.Play(Race.Ivits, Station("2-5"));

			g.Expect("Ivits structure on 2-5", BuildingType.IvitsSpaceStation, g.Hex("2-5").Buildings.Single(b => b.RaceId == Race.Ivits).Type);
		}

		[Fact]
		[Trait("Rule", "RACE-IVITS-17")]
		public void ASatelliteGoesOnASpaceWithASpaceStation()
		{
			// RB p.20, FAQ "Can the Ivits place a space station": opponents can place satellites on a space with a space station.
			// The Ivits place a station on 3-14 from their mine on 3-10, 2 spaces away, with 1 Q.I.C.; the Terrans' federation of
			// 3-16, 3-18 and 3-12 takes its satellite there
			var g = Start()
				.PlaceBuilding(Race.Ivits, "3-10", BuildingType.Mine)
				.Edit(Race.Ivits, state => state.Resources.Qic = 1);
			g.Play(Race.Ivits, Station("3-14"));
			g.Play(Race.Ivits, new PassTurnAction());
			WithBaseStructures(g);

			g.Play(Race.Terrans, Base());

			g.Expect("Terrans structure on 3-14", BuildingType.Satellite, g.Hex("3-14").Buildings.Single(b => b.RaceId == Race.Terrans).Type);
			g.Expect("Terrans federation", "3-12,3-14,3-16,3-18", Members(g.Player(Race.Terrans).State.Federations.Single()));
		}

		private static RuleGame Start() => RuleGame.Start(Race.Ivits, Race.Terrans).SkipSetupWithDefaults();

		/// <summary>The Ivits' structures of their first federation: a trading station on 1-17 and one on 2-10, with 1-18.</summary>
		private static RuleGame WithFederationStructures()
		{
			return Start()
				.PlaceBuilding(Race.Ivits, "1-17", BuildingType.TradingStation)
				.PlaceBuilding(Race.Ivits, "2-10", BuildingType.TradingStation);
		}

		/// <summary>
		/// The Ivits with a trading station on 1-17 and a research lab on 2-10, Q.I.C. for the tile action and satellites, and
		/// credits and ore for an academy.
		/// </summary>
		private static RuleGame WithLabInFederationStructures()
		{
			return Start()
				.PlaceBuilding(Race.Ivits, "1-17", BuildingType.TradingStation)
				.PlaceBuilding(Race.Ivits, "2-10", BuildingType.ResearchLab)
				.Edit(Race.Ivits, state =>
				{
					state.Resources.Qic = 6;
					state.Resources.Ores = 15;
					state.Resources.Credits = 20;
				});
		}

		/// <summary>
		/// The Ivits upgrade the research lab on 2-10 to the knowledge academy, take the 4 credits tile with a step in Science
		/// and end their turn; then they have trading stations on 2-0 and 2-1 for the expansion.
		/// </summary>
		private static void UpgradeLabToAcademy(RuleGame g)
		{
			g.Play(Race.Ivits, UpgradeTo("2-10", BuildingType.AcademyLeft));
			g.Play(Race.Ivits, new ChooseTechnologyTileAction { TileId = (int)StandardTechnologyTileType.Income4Coins });
			g.Play(Race.Ivits, new ResearchTechnologyAction { TrackId = ResearchTrackType.Science });
			g.Play(Race.Ivits, new PassTurnAction());
			g.PlaceBuilding(Race.Ivits, "2-0", BuildingType.TradingStation)
				.PlaceBuilding(Race.Ivits, "2-1", BuildingType.TradingStation);
		}

		/// <summary>The planetary institute on 1-18 (3) and the trading stations on 1-17 and 2-10 (2 + 2), a satellite on 2-5: 7.</summary>
		private static FormFederationAction FirstFederation() => Form(new[] { "1-18", "1-17", "2-10" }, new[] { "2-5" });

		/// <summary>
		/// The Ivits form their first federation, end their turn, the Terrans pass; the Ivits then have academies on 2-7 and
		/// 2-0 and a mine on 2-1, and Q.I.C. for a satellite.
		/// </summary>
		private static RuleGame WithFirstFederation()
		{
			var g = WithFederationStructures().Edit(Race.Ivits, state => state.Resources.Qic = 2);
			g.Play(Race.Ivits, FirstFederation());
			g.Play(Race.Ivits, new PassTurnAction());
			PassUntilTurnOf(g, Race.Ivits);
			return g.PlaceBuilding(Race.Ivits, "2-7", BuildingType.AcademyLeft)
				.PlaceBuilding(Race.Ivits, "2-0", BuildingType.AcademyRight)
				.PlaceBuilding(Race.Ivits, "2-1", BuildingType.Mine);
		}

		/// <summary>2-7 (3) touches 2-10; 2-0 (3) and 2-1 (1) join by a satellite on 2-2: 7 more, 14 in all.</summary>
		private static FormFederationAction Expansion() => Form(new[] { "2-7", "2-0", "2-1" }, new[] { "2-2" }, FederationTokenType.Ores);

		private static IvitsPlaceSpaceStationAction Station(string hexId) => new() { HexId = hexId };
	}
}
