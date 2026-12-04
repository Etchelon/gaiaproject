using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Decisions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;

namespace Rules.Test.Technology
{
	/// <summary>
	/// The tech tile chapter's game and steps: Terrans and Taklons on the 2-player introductory map in round 1, the Terrans
	/// first, their starting mines on 1-7 and 3-16. The board's standard tiles below the areas, left to right (Boards): 4 power
	/// action, 1 ore and 1 Q.I.C., 1 knowledge per planet type, 7 VP, 1 ore and 1 power income, 1 knowledge and 1 credit
	/// income; the lower row: 4 credits income, power value 4 for big buildings, 3 VP per Gaia planet mine.
	/// </summary>
	internal static class TechSteps
	{
		/// <summary>The standard tile an advanced tile covers in these tests: its 7 VP were immediate, so covering it changes nothing else.</summary>
		public const StandardTechnologyTileType Covered = StandardTechnologyTileType.Immediate7Points;

		public static RuleGame Start()
		{
			return RuleGame.Start(Race.Terrans, Race.Taklons).SkipSetupWithDefaults();
		}

		/// <summary>
		/// Puts an advanced tile on the board above the Terraforming area, unless it lies above an area already; returns its area.
		/// The board shows six of the fifteen advanced tiles (RB p.5): a board arrangement, no rule runs.
		/// </summary>
		public static ResearchTrackType PutOnBoard(RuleGame g, AdvancedTechnologyTileType tile)
		{
			var track = g.Game.BoardState.ResearchBoard.Tracks.SingleOrDefault(t => t.AdvancedTileType == tile);
			if (track != null)
			{
				return track.Id;
			}
			g.EditGame(game =>
			{
				var terraforming = game.BoardState.ResearchBoard.Tracks.Single(t => t.Id == ResearchTrackType.Terraformation);
				terraforming.AdvancedTileType = tile;
				terraforming.IsAdvancedTileAvailable = true;
			});
			return ResearchTrackType.Terraformation;
		}

		/// <summary>
		/// The race meets the three conditions of an advanced tile (RB p.13), by shortcuts: its token at the level (4 by default)
		/// of the tile's area, a federation token green side up, the uncovered standard tile Covered. Then it plays the Q.I.C.
		/// action that gains a tech tile (RB p.23) with 4 Q.I.C. given; the choice of the tile is the test's.
		/// </summary>
		public static RuleGame ReadyForAdvancedTile(RuleGame g, Race race, AdvancedTechnologyTileType tile, int level = 4)
		{
			var track = PutOnBoard(g, tile);
			g.GiveTechnologyTile(race, (int)Covered, advanced: false)
				.Edit(race, state =>
				{
					state.ResearchAdvancements.Single(a => a.Track == track).Steps = level;
					state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits));
					state.Resources.Qic = 4;
				});
			g.Play(race, new QicAction { ActionId = QicActionType.GainTechnologyTile });
			return g;
		}

		/// <summary>The choice of an advanced tile covering a standard tile.</summary>
		public static ChooseTechnologyTileAction Advanced(AdvancedTechnologyTileType tile, StandardTechnologyTileType covered = Covered)
		{
			return new ChooseTechnologyTileAction { TileId = (int)tile, Advanced = true, CoveredTileId = covered };
		}

		/// <summary>The choice of a standard tile.</summary>
		public static ChooseTechnologyTileAction Standard(StandardTechnologyTileType tile)
		{
			return new ChooseTechnologyTileAction { TileId = (int)tile };
		}

		/// <summary>
		/// A federation of the Terrans' planetary institute on 3-16, trading station on 3-18 (next to it) and mine on 3-12, joined
		/// by a satellite on the empty space 3-14, which touches 3-12 and 3-16; it takes the token of 7 VP and 6 credits. Its power
		/// value is 3 + 2 + 1 = 6, or 7 with the planetary institute worth 4 (RB p.14, p.24). The structures are the test's.
		/// </summary>
		public static FormFederationAction BigBuildingsFederation() => new()
		{
			SelectedBuildings = new() { "3-16", "3-18", "3-12" },
			SelectedSatellites = new() { "3-14" },
			SelectedFederationToken = FederationTokenType.Credits,
		};

		/// <summary>
		/// The race gets the standard tile Covered and a federation token green side up, then, in its own turn, upgrades the
		/// trading station put on hexId (one of its starting mines) to a research lab with 3 ore and 5 credits given, or, when
		/// upgradeTo names an academy, the research lab put there to that academy with 6 ore and 6 credits given (RB p.13); the
		/// power offers of the other players are accepted. With the tile choice pending its VP are set to points. The tiles, the
		/// token, the building put on hexId and the VP are shortcuts; the upgrade is played.
		/// </summary>
		public static RuleGame ReadyForATileAfterAnUpgrade(RuleGame g, Race race, string hexId, int points,
			BuildingType upgradeTo = BuildingType.ResearchLab)
		{
			var (from, ores, credits) = upgradeTo == BuildingType.ResearchLab
				? (BuildingType.TradingStation, 3, 5)
				: (BuildingType.ResearchLab, 6, 6);
			g.GiveTechnologyTile(race, (int)Covered, advanced: false)
				.Edit(race, state => state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits)))
				.PlaceBuilding(race, hexId, from)
				.Edit(race, state =>
				{
					state.Resources.Ores += ores;
					state.Resources.Credits += credits;
				});
			g.Play(race, RuleSteps.UpgradeTo(hexId, upgradeTo));
			while (g.Game.ActivePlayer?.Actions.PendingDecision is ChargePowerDecision)
			{
				g.Play(g.ActiveRace, new ChargePowerAction { Accepted = true });
			}
			g.Expect($"{race} decision after the upgrade", PendingDecisionType.ChooseTechnologyTile, g.Player(race).Actions.PendingDecision?.Type);
			return g.Edit(race, state => state.Points = points);
		}

		/// <summary>Gives an advanced tile by the shortcut, covering a standard tile given first. No rule runs.</summary>
		public static RuleGame GiveAdvancedTile(RuleGame g, Race race, AdvancedTechnologyTileType tile, StandardTechnologyTileType covered = Covered)
		{
			PutOnBoard(g, tile);
			g.GiveTechnologyTile(race, (int)covered, advanced: false);
			return g.GiveTechnologyTile(race, (int)tile, advanced: true, covered);
		}
	}
}
