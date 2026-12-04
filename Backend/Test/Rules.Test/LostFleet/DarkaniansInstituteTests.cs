using System;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Decisions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Races.RaceSteps;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The Darkanians' planetary institute. LF p.13, "Appendix I: New Factions": "Planetary Institute: The first time the
	/// Darkanians colonize a planet in a Space sector or Deep Space sector, they always gain 2 credits and 1 knowledge.
	/// Interspace tiles do not count as sectors." LF art Races/Boards_original/Darkanians.webp: the institute's box shows two
	/// sector hexes leading to 1 knowledge and 2 credits, so "the first time" is read per sector, from the institute on (the
	/// author's call 6).
	///
	/// The games: Boards.LostFleet(2) in round 1, the Darkanians first with their starting mine on the asteroids I2-0, the
	/// Terrans second on 1-7 and 3-16. The institute replaces the Darkanians' own mine on I2-0, an interspace tile, so it marks
	/// no sector. The costs (RB p.11, Terraformation at level 0: a step costs 3 ore; a mine 1 ore and 2 credits): a standard
	/// planet takes the Darkanians 1 step (LF p.13), so 4 ore and 2 credits; a protoplanet 3 steps (LF p.10), so 10 ore and 2
	/// credits, and 6 VP. With the institute's gain the credits change by -2 + 2 = 0 and the knowledge by +1.
	/// </summary>
	public class DarkaniansInstituteTests
	{
		private static readonly PlanetType[] StandardTypes =
		{
			PlanetType.Terra, PlanetType.Swamp, PlanetType.Desert, PlanetType.Oxide, PlanetType.Titanium, PlanetType.Volcanic, PlanetType.Ice,
		};

		[Fact]
		[Trait("Rule", "LF-FACTION-17")]
		public void TheFirstMineInASpaceSectorPays()
		{
			var g = WithTheInstitute();
			var (from, target) = BesideInAnotherTile(g, TileKind.SpaceSector);
			g.PlaceBuilding(Race.Darkanians, from, BuildingType.Mine);

			ExpectAMine(g, target, ore: -4, credits: 0, knowledge: +1);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-17")]
		public void TheSameSectorPaysOnce()
		{
			// The second mine stands beside the first, in the same sector: no new sector, no gain; the mine's 2 credits are paid
			var g = WithTheInstitute();
			var (from, target) = BesideInAnotherTile(g, TileKind.SpaceSector, t => SameSectorNeighbour(g, t.Id) != null);
			var second = SameSectorNeighbour(g, target)!;
			g.PlaceBuilding(Race.Darkanians, from, BuildingType.Mine);

			ExpectAMine(g, target, ore: -4, credits: 0, knowledge: +1);
			EndTheTurn(g);
			ExpectAMine(g, second, ore: -4, credits: -2, knowledge: 0);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-17")]
		public void ASectorColonizedBeforeTheInstitutePaysNothing()
		{
			// The author's call 6: the Darkanians' mine on another planet of the target's sector, before the institute, makes
			// the sector theirs already
			var g = Start();
			var (from, target) = BesideInAnotherTile(g, TileKind.SpaceSector, t => AnotherPlanetOfItsSector(g, t) != null);
			var earlier = AnotherPlanetOfItsSector(g, g.Hex(target))!;
			g.PlaceBuilding(Race.Darkanians, earlier, BuildingType.Mine)
				.PlaceBuilding(Race.Darkanians, from, BuildingType.Mine);
			BuildTheInstitute(g);

			ExpectAMine(g, target, ore: -4, credits: -2, knowledge: 0);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-17")]
		public void ADeepSpaceTilePaysAndInterspaceDoesNot()
		{
			// The protoplanet 11a-0 of deep space tile 11 is a deep space sector: 10 ore, 2 credits paid and gained back, 1
			// knowledge, 6 VP (LF p.10). The protoplanet I4-0, reached from the Ice planet 5outlined-0, is on an interspace tile:
			// no sector (LF p.13), no gain
			var g = WithTheInstitute();
			var from = FreePlanetBeside(g, "11a-0") ?? throw new InvalidOperationException("The board has no free planet beside 11a-0 on another tile: it changed");
			g.PlaceBuilding(Race.Darkanians, from, BuildingType.Mine)
				.PlaceBuilding(Race.Darkanians, "5outlined-0", BuildingType.Mine);
			g.Expect("tile of 11a-0", TileKind.DeepSpace, g.Hex("11a-0").TileKind);
			g.Expect("tile of I4-0", TileKind.Interspace, g.Hex("I4-0").TileKind);

			var points = g.Player(Race.Darkanians).State.Points;
			ExpectAMine(g, "11a-0", ore: -10, credits: 0, knowledge: +1);
			g.Expect("Darkanians' VP for the protoplanet 11a-0", points + 6, g.Player(Race.Darkanians).State.Points);
			EndTheTurn(g);
			g.Edit(Race.Darkanians, state => state.Resources.Ores = MostOre);
			ExpectAMine(g, "I4-0", ore: -10, credits: -2, knowledge: 0);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-17")]
		public void TheSameDeepSpaceTilePaysOnce()
		{
			// Deep space tile 11 is one sector: the protoplanet 11a-0 pays (10 ore, 2 credits paid and gained back, 1 knowledge),
			// then the asteroids 11a-1 on the same tile pay nothing. A mine on asteroids takes an available Gaiaformer and costs
			// no ore and no credits (LF p.10), so with no gain nothing changes
			var g = WithTheInstitute();
			var from = FreePlanetBeside(g, "11a-0") ?? throw new InvalidOperationException("The board has no free planet beside 11a-0 on another tile: it changed");
			g.PlaceBuilding(Race.Darkanians, from, BuildingType.Mine)
				.Edit(Race.Darkanians, WithAGaiaformer);
			g.Expect("tile of 11a-1", TileKind.DeepSpace, g.Hex("11a-1").TileKind);
			g.Expect("sector of 11a-1", g.Hex("11a-0").SectorId, g.Hex("11a-1").SectorId);
			var distance = MapService.Distance(g.Hex("11a-0"), g.Hex("11a-1"));
			Assert.True(distance == 1, $"11a-1 is {distance} spaces from 11a-0, beyond range 1: the board changed");

			ExpectAMine(g, "11a-0", ore: -10, credits: 0, knowledge: +1);
			EndTheTurn(g);
			ExpectAMine(g, "11a-1", ore: 0, credits: 0, knowledge: 0);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-17")]
		public void ADeepSpaceTileColonizedBeforeTheInstitutePaysNothing()
		{
			// The author's call 6, on deep space tile 11: the Darkanians' mine on its asteroids 11a-1, before the institute, makes
			// the tile theirs already; the protoplanet 11a-0 then costs 10 ore and 2 credits and gains nothing
			var g = Start();
			var from = FreePlanetBeside(g, "11a-0") ?? throw new InvalidOperationException("The board has no free planet beside 11a-0 on another tile: it changed");
			g.PlaceBuilding(Race.Darkanians, "11a-1", BuildingType.Mine)
				.PlaceBuilding(Race.Darkanians, from, BuildingType.Mine);
			BuildTheInstitute(g);
			g.Expect("tile of 11a-1", TileKind.DeepSpace, g.Hex("11a-1").TileKind);
			g.Expect("sector of 11a-1", g.Hex("11a-0").SectorId, g.Hex("11a-1").SectorId);

			ExpectAMine(g, "11a-0", ore: -10, credits: -2, knowledge: 0);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-17")]
		public void TheLostPlanetPays()
		{
			// LF p.15: the Lost Planet counts as a colonized planet. Level 5 of Navigation gives range 4 and the Lost Planet
			// (RB p.15); the empty space 12b-0 of deep space tile 12 is within 4 spaces of the institute on I2-0
			var g = WithTheInstitute();
			var distance = MapService.Distance(g.Hex("I2-0"), g.Hex("12b-0"));
			Assert.True(distance <= 4, $"12b-0 is {distance} spaces from I2-0, beyond range 4: the board changed");
			ResearchTo(g, Race.Darkanians, ResearchTrackType.Navigation, 1, 4);
			g.Edit(Race.Darkanians, state =>
			{
				state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits));
				state.Resources.Knowledge = 4;
			});
			PassUntilTurnOf(g, Race.Darkanians);
			g.Play(Race.Darkanians, new ResearchTechnologyAction { TrackId = ResearchTrackType.Navigation });
			g.Expect("tile of 12b-0", TileKind.DeepSpace, g.Hex("12b-0").TileKind);

			// The research spent knowledge: compare from here
			var before = g.Player(Race.Darkanians).State.Resources.Clone();
			g.Play(Race.Darkanians, new PlaceLostPlanetAction { HexId = "12b-0" });

			var after = g.Player(Race.Darkanians).State.Resources;
			g.Expect("structure on 12b-0", BuildingType.LostPlanet, g.Hex("12b-0").Buildings.Single().Type);
			g.Expect("Darkanians' credits after the Lost Planet", before.Credits + 2, after.Credits);
			g.Expect("Darkanians' knowledge after the Lost Planet", before.Knowledge + 1, after.Knowledge);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void NothingWithoutTheInstituteOrForAnotherFaction()
		{
			// Without the institute the Darkanians pay the mine and gain nothing
			var without = Start();
			var (from, target) = BesideInAnotherTile(without, TileKind.SpaceSector);
			without.PlaceBuilding(Race.Darkanians, from, BuildingType.Mine);
			ExpectAMine(without, target, ore: -4, credits: -2, knowledge: 0);

			// The Terrans with their institute (on their starting mine 1-7) gain nothing in a sector new to them: only the
			// mine's 2 credits are paid. Their steps vary with the planet type, so the ore is not compared
			var terrans = Start();
			terrans.PlaceBuilding(Race.Terrans, "1-7", BuildingType.PlanetaryInstitute);
			var (terransFrom, terransTarget) = BesideInAnotherTile(terrans, TileKind.SpaceSector,
				t => !terrans.Player(Race.Terrans).State.ColonizedSectors.Contains(t.SectorId));
			terrans.PlaceBuilding(Race.Terrans, terransFrom, BuildingType.Mine)
				.Edit(Race.Terrans, state => (state.Resources.Ores, state.Resources.Credits) = (MostOre, 20));
			PassUntilTurnOf(terrans, Race.Terrans);
			var before = terrans.Player(Race.Terrans).State.Resources.Clone();
			terrans.Play(Race.Terrans, MineOn(terransTarget));
			var after = terrans.Player(Race.Terrans).State.Resources;
			terrans.Expect($"structure on {terransTarget}", BuildingType.Mine, terrans.Hex(terransTarget).Buildings.Single().Type);
			terrans.Expect("Terrans' credits after the mine", before.Credits - 2, after.Credits);
			terrans.Expect("Terrans' knowledge after the mine", before.Knowledge, after.Knowledge);
		}

		/// <summary>
		/// The ore the Darkanians are given: the limit of 15 ore of the player board (RB p.10). Any gain clamps the ore to it,
		/// so more would be lost at the institute's gain and blur the ore paid.
		/// </summary>
		private const int MostOre = 15;

		private static RuleGame Start()
		{
			return RuleGame.StartLostFleet(Race.Darkanians, Race.Terrans).SkipSetupWithDefaults()
				.Edit(Race.Darkanians, state => (state.Resources.Ores, state.Resources.Credits) = (MostOre, 20));
		}

		private static RuleGame WithTheInstitute()
		{
			return BuildTheInstitute(Start());
		}

		/// <summary>
		/// The institute replaces the Darkanians' starting mine on the asteroids I2-0, an interspace tile: it marks no sector.
		/// A shortcut.
		/// </summary>
		private static RuleGame BuildTheInstitute(RuleGame g)
		{
			return g.PlaceBuilding(Race.Darkanians, "I2-0", BuildingType.PlanetaryInstitute);
		}

		/// <summary>One Gaiaformer unlocked and available, for a mine on asteroids (LF p.10). A shortcut.</summary>
		private static void WithAGaiaformer(PlayerState state)
		{
			var gaiaformer = state.Gaiaformers.First();
			(gaiaformer.Unlocked, gaiaformer.Available) = (true, true);
		}

		/// <summary>The Darkanians build a mine on the hex; their ore, credits and knowledge change by what is given.</summary>
		private static void ExpectAMine(RuleGame g, string target, int ore, int credits, int knowledge)
		{
			var before = g.Player(Race.Darkanians).State.Resources.Clone();
			g.Play(Race.Darkanians, MineOn(target));
			var after = g.Player(Race.Darkanians).State.Resources;
			g.Expect($"structure on {target}", BuildingType.Mine, g.Hex(target).Buildings.Single().Type);
			g.Expect($"Darkanians' ore after the mine on {target}", before.Ores + ore, after.Ores);
			g.Expect($"Darkanians' credits after the mine on {target}", before.Credits + credits, after.Credits);
			g.Expect($"Darkanians' knowledge after the mine on {target}", before.Knowledge + knowledge, after.Knowledge);
		}

		/// <summary>The Darkanians end their turn; the Terrans answer their power offers and pass until the Darkanians play again.</summary>
		private static void EndTheTurn(RuleGame g)
		{
			AcceptThePowerOffers(g);
			g.Play(Race.Darkanians, new PassTurnAction());
			AcceptThePowerOffers(g);
			PassUntilTurnOf(g, Race.Darkanians);
		}

		private static void AcceptThePowerOffers(RuleGame g)
		{
			while (g.Game.ActivePlayer?.Actions.PendingDecision is ChargePowerDecision)
			{
				g.Play(g.ActiveRace, new ChargePowerAction { Accepted = true });
			}
		}

		/// <summary>
		/// A free planet Target of a standard type on a tile of the kind, with the extra condition when one is given, and a free
		/// planet From at distance 1 on another tile, an interspace tile preferred: a mine put on From brings Target within range
		/// 1, and marks From's sector only. The board only chooses the hexes; no expected value is read from it.
		/// </summary>
		private static (string From, string Target) BesideInAnotherTile(RuleGame g, TileKind kind, Func<Hex, bool>? targetAlso = null)
		{
			var pair = g.Game.BoardState.Map.Hexes
				.Where(t => t.TileKind == kind && t.PlanetType is { } type && StandardTypes.Contains(type) && t.Buildings.Count == 0)
				.Where(t => targetAlso == null || targetAlso(t))
				.Select(t => (From: FreePlanetBeside(g, t.Id), Target: t.Id))
				.FirstOrDefault(p => p.From != null);
			if (pair.Target == null)
			{
				throw new InvalidOperationException($"The board has no free standard planet on a {kind} tile with a free planet beside it on another tile: it changed");
			}
			return (pair.From!, pair.Target);
		}

		/// <summary>A free planet at distance 1 of the hex on another tile, an interspace tile preferred; a Transdim planet, which takes no mine, is left out.</summary>
		private static string? FreePlanetBeside(RuleGame g, string hexId)
		{
			var hex = g.Hex(hexId);
			return g.Game.BoardState.Map.Hexes
				.Where(h => h.SectorId != hex.SectorId && IsFreeForAMine(h) && MapService.Distance(h, hex) == 1)
				.OrderBy(h => h.TileKind == TileKind.Interspace ? 0 : 1)
				.FirstOrDefault()?.Id;
		}

		/// <summary>A free standard planet in the hex's sector at distance 1 of it.</summary>
		private static string? SameSectorNeighbour(RuleGame g, string hexId)
		{
			var hex = g.Hex(hexId);
			return g.Game.BoardState.Map.Hexes
				.FirstOrDefault(h => h.SectorId == hex.SectorId && h.Id != hex.Id && h.PlanetType is { } type && StandardTypes.Contains(type)
					&& h.Buildings.Count == 0 && MapService.Distance(h, hex) == 1)?.Id;
		}

		/// <summary>Another free planet of the hex's sector.</summary>
		private static string? AnotherPlanetOfItsSector(RuleGame g, Hex hex)
		{
			return g.Game.BoardState.Map.Hexes
				.FirstOrDefault(h => h.SectorId == hex.SectorId && h.Id != hex.Id && IsFreeForAMine(h))?.Id;
		}

		private static bool IsFreeForAMine(Hex h)
		{
			return h.PlanetType is { } type && type != PlanetType.Transdim && type != PlanetType.LostPlanet && h.Buildings.Count == 0;
		}
	}
}
