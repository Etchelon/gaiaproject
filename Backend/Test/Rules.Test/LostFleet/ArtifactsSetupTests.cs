using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Catalog;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.LostFleet
{
	/// <summary>The Twilight's Artifact tokens at setup (LF p.2, p.6, p.11).</summary>
	public class ArtifactsSetupTests
	{
		[Fact]
		[Trait("Rule", "LF-SHIP-55")]
		public void TheTwilightHoldsAsManyArtifactsAsPlayers()
		{
			// LF p.2: 13 Artifact tokens; LF p.6: as many as players, at random, face up on the Twilight, the others back to the box
			var all = GameCatalog.OnShips<ArtifactType>(Expansion.LostFleet);
			Assert.Equal(13, all.Count);
			var games = Enumerable.Range(0, 30)
				.Select(_ => RuleGame.Create(2, new GameOptions { GameName = "Artifacts", Expansion = Expansion.LostFleet }))
				.ToList();
			var seen = new HashSet<ArtifactType>();
			foreach (var g in games)
			{
				var ships = g.Game.BoardState.LostFleet.Ships;
				var twilight = ships.Single(s => s.Id == Spaceship.Twilight);
				g.Expect("artifacts on the Twilight", 2, twilight.Artifacts?.Count);
				var places = twilight.Artifacts!;
				g.Expect("every place holds an artifact", true, places.All(a => a.HasValue));
				var artifacts = places.Select(a => a!.Value).ToList();
				g.Expect("different artifacts", 2, artifacts.Distinct().Count());
				g.Expect("each one of the 13", true, artifacts.All(all.Contains));
				foreach (var other in ships.Where(s => s.Id != Spaceship.Twilight))
				{
					g.Expect($"artifacts on the {other.Id}", null, other.Artifacts);
				}
				g.Expect("the artifacts on the Twilight, in order", string.Join(",", artifacts), string.Join(",", ArtifactRules.OnTheTwilight(g.Game)));
				seen.UnionWith(artifacts);
			}
			Assert.True(seen.Count >= 8, $"artifacts seen across the games, drawn at random: {seen.Count}");
		}

		[Theory]
		[Trait("Rule", "LF-SHIP-55")]
		[InlineData(3)]
		[InlineData(4)]
		public void WithThreeOrFourPlayersTheTwilightHoldsAsManyArtifactsAsPlayers(int players)
		{
			// LF p.6: "Take as many Artifact tokens at random as there are players"
			var all = GameCatalog.OnShips<ArtifactType>(Expansion.LostFleet);
			var seen = new HashSet<ArtifactType>();
			for (var i = 0; i < 20; i++)
			{
				var g = RuleGame.Create(players, new GameOptions { GameName = "Artifacts", Expansion = Expansion.LostFleet });
				var twilight = g.Game.BoardState.LostFleet.Ships.Single(s => s.Id == Spaceship.Twilight);
				g.Expect("artifacts on the Twilight", players, twilight.Artifacts?.Count);
				var places = twilight.Artifacts!;
				g.Expect("every place holds an artifact", true, places.All(a => a.HasValue));
				var artifacts = places.Select(a => a!.Value).ToList();
				g.Expect("different artifacts", players, artifacts.Distinct().Count());
				g.Expect("each one of the 13", true, artifacts.All(all.Contains));
				seen.UnionWith(artifacts);
			}
			Assert.True(seen.Count >= 8, $"artifacts seen across the games, drawn at random: {seen.Count}");
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-56")]
		public void TheSoloGameHasNoArtifacts()
		{
			// LF p.11: "Return the Twilight spaceship ... to the box. Artifacts are not used in the solo game."
			for (var i = 0; i < 20; i++)
			{
				var g = RuleGame.Create(1, new GameOptions { GameName = "Artifacts", Expansion = Expansion.LostFleet, Automa = new AutomaOptions() });
				var ships = g.Game.BoardState.LostFleet.Ships;
				g.Expect("the Twilight in the solo game", false, ships.Any(s => s.Id == Spaceship.Twilight));
				g.Expect("ships with artifacts", false, ships.Any(s => s.Artifacts != null));
				g.Expect("artifacts on the Twilight", 0, ArtifactRules.OnTheTwilight(g.Game).Count);
			}
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ABaseGameHasNoArtifacts()
		{
			var game = RuleGame.Create(2, new GameOptions { GameName = "Base" }).Game;

			Assert.Empty(ArtifactRules.OnTheTwilight(game));
			Assert.Empty(GameCatalog.OnShips<ArtifactType>(Expansion.None));
			// No general draw ever sees an artifact
			Assert.Empty(GameCatalog.InPlay<ArtifactType>(Expansion.None));
			Assert.Empty(GameCatalog.InPlay<ArtifactType>(Expansion.LostFleet));
			Assert.DoesNotContain("Artifacts", GameDocumentSerializer.ToJson(game));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheRuleTestsBoardHoldsItsArtifacts()
		{
			var board = RuleGame.StartLostFleet(Race.Terrans, Race.Xenos);
			ExpectArtifacts(board, Spaceship.Twilight, ArtifactType.Immediate3Credits3Ores, ArtifactType.AsteroidMine);
			ExpectArtifacts(board, Spaceship.TFMars, null);
			ExpectArtifacts(board, Spaceship.Eclipse, null);

			var dictated = RuleGame.StartLostFleet(
				s => s.Artifacts = new[] { ArtifactType.Immediate3PointsPerScienceLevel, ArtifactType.RescoreFederationToken },
				Race.Terrans,
				Race.Xenos);
			ExpectArtifacts(dictated, Spaceship.Twilight, ArtifactType.Immediate3PointsPerScienceLevel, ArtifactType.RescoreFederationToken);

			var solo = RuleGame.StartLostFleetSolo(Race.Terrans, Race.Itars);
			solo.Expect("ships with artifacts in the solo game", false, solo.Game.BoardState.LostFleet.Ships.Any(s => s.Artifacts != null));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ATwilightStoredBeforeTheArtifactsHasNone()
		{
			var g = RuleGame.StartLostFleet(Race.Terrans, Race.Xenos)
				.EditGame(game => LostFleetRules.Ship(game, Spaceship.Twilight).Artifacts = null);

			Assert.Empty(ArtifactRules.OnTheTwilight(g.Game));
		}

		/// <summary>The ship's artifact places in order; no list at all when none is named.</summary>
		private static void ExpectArtifacts(RuleGame g, Spaceship id, params ArtifactType[]? artifacts)
		{
			var ship = g.Game.BoardState.LostFleet.Ships.Single(s => s.Id == id);
			var expected = artifacts == null ? null : string.Join(",", artifacts);
			var actual = ship.Artifacts == null ? null : string.Join(",", ship.Artifacts);
			g.Expect($"artifacts on the {id}", expected, actual);
		}
	}
}
