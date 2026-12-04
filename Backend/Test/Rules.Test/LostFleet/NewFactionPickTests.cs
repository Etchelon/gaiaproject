using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The four new factions dealt in games made by the engine itself (LF p.7, p.8): one faction per colour, and a new faction
	/// dealt places on its own starting planet type. Properties over random games: no hex or tile is expected. And the
	/// turquoise and the pink pairs picked: never both factions of a pair in one game (LF p.16).
	/// </summary>
	public class NewFactionPickTests
	{
		[Fact]
		[Trait("Rule", "LF-FACTION-01")]
		public void ADrawnNewFactionTakesItsColour()
		{
			// LF p.7: the pink and the turquoise factions share a board with their pair, so a game holds one faction per colour
			var withANewFaction = 0;
			for (var i = 0; i < 60; i++)
			{
				var g = RuleGame.Create(2, new GameOptions { GameName = "Draws", Expansion = Expansion.LostFleet });
				var factions = g.Game.Players.Select(p => p.RaceId!.Value).ToList();
				Assert.Equal(2, factions.Select(RaceUtils.GetColor).Distinct().Count());
				if (!factions.Any(NewFactions.IsNew))
				{
					continue;
				}
				withANewFaction++;
				PlaceTheStartingStructures(g);
			}
			Assert.True(withANewFaction > 0, $"none of the 60 games dealt a new faction: {withANewFaction}");

			// The solo person's faction is dealt among the factions of another colour than the Automa's (LF p.11)
			var personWithANewFaction = 0;
			for (var i = 0; i < 100; i++)
			{
				var game = RuleGame.Create(1, new GameOptions { GameName = "Draws", Expansion = Expansion.LostFleet, Automa = new AutomaOptions() }).Game;
				var automa = game.Players.Single(p => p.IsAutoma).RaceId!.Value;
				var person = game.Players.Single(p => !p.IsAutoma).RaceId!.Value;
				Assert.NotEqual(RaceUtils.GetColor(automa), RaceUtils.GetColor(person));
				if (NewFactions.IsNew(person))
				{
					personWithANewFaction++;
				}
			}
			Assert.True(personWithANewFaction > 0, $"none of the 100 solo games dealt the person a new faction: {personWithANewFaction}");
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-01")]
		public void TheMoweydsAndTheSpaceGiantsAreNeverBothPicked()
		{
			// LF p.16: the Moweyds and the Space Giants share the turquoise board, so a game holds at most one of them. Only the
			// picks are played, so the introductory board of StartWithoutRaces is no obstacle
			foreach (var auction in new[] { false, true })
			{
				foreach (var (first, second) in new[] { (Race.SpaceGiants, Race.Moweyds), (Race.Moweyds, Race.SpaceGiants) })
				{
					var g = RuleGame.StartWithoutRaces(2, new GameOptions
					{
						GameName = "Turquoise",
						Expansion = Expansion.LostFleet,
						FactionSelectionMode = RaceSelectionMode.TurnOrder,
						Auction = auction,
					});
					g.PlayAs(RuleGame.SeatId(1), new SelectRaceAction { Race = first });

					var refusal = g.RefusesAs(RuleGame.SeatId(2), new SelectRaceAction { Race = second }, "other faction of this faction board");

					g.Expect($"{second} after {first}{(auction ? " in an auction" : "")} refused without an exception", true, refusal.Clean);
				}
			}
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-01")]
		public void TheDarkaniansAndTheTinkeroidsAreNeverBothPicked()
		{
			// LF p.16: the Darkanians and the Tinkeroids share the pink board, so a game holds at most one of them. Only the
			// picks are played, so the introductory board of StartWithoutRaces is no obstacle
			foreach (var auction in new[] { false, true })
			{
				foreach (var (first, second) in new[] { (Race.Darkanians, Race.Tinkeroids), (Race.Tinkeroids, Race.Darkanians) })
				{
					var g = RuleGame.StartWithoutRaces(2, new GameOptions
					{
						GameName = "Pink",
						Expansion = Expansion.LostFleet,
						FactionSelectionMode = RaceSelectionMode.TurnOrder,
						Auction = auction,
					});
					g.PlayAs(RuleGame.SeatId(1), new SelectRaceAction { Race = first });

					var refusal = g.RefusesAs(RuleGame.SeatId(2), new SelectRaceAction { Race = second }, "other faction of this faction board");

					g.Expect($"{second} after {first}{(auction ? " in an auction" : "")} refused without an exception", true, refusal.Clean);
				}
			}
		}

		/// <summary>
		/// The starting structures in the order of LF p.8, each on the first free planet of the faction's starting type read from
		/// the game's own map: a new faction's structure is accepted on its starting type (LF p.13).
		/// </summary>
		private static void PlaceTheStartingStructures(RuleGame g)
		{
			var game = g.Game;
			Assert.Equal(SetupSubPhase.InitialPlacement, game.Setup.SubPhase);
			var order = StartingPlacement.Order(game.Players.Select(p => new SeatedFaction(p.Id, p.RaceId!.Value, p.TurnOrder)));
			foreach (var playerId in order)
			{
				game = g.Game;
				var race = game.GetPlayer(playerId).RaceId!.Value;
				var type = StartingPlacement.StartingPlanetType(race);
				var hex = game.BoardState.Map.Hexes.First(h => h.PlanetType == type && !h.Buildings.Any());
				g.PlayAs(playerId, new PlaceInitialStructureAction { TargetHexId = hex.Id });
				g.Expect($"{race}'s structure on {hex.Id}", playerId, g.Hex(hex.Id).Buildings.Single().PlayerId);
			}
		}
	}
}
