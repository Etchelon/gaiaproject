using System;
using System.Linq;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Entities.Effects.Gains;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Xunit;

namespace Engine.Test.Logic.Utils
{
	/// <summary>A Gaiaformer used up on asteroids (the Lost Fleet) is retired: unlocked for good, never available again.</summary>
	public class GaiaformingUtilsTests
	{
		[Fact]
		public void RetiringTakesTheAvailableGaiaformerWithTheHighestId()
		{
			var player = Player(unlocked: 3);

			var state = GaiaformingUtils.RetireGaiaformer(player);

			Assert.True(state.Gaiaformers.Single(gf => gf.Id == 2).Retired);
			Assert.All(state.Gaiaformers.Where(gf => gf.Id != 2), gf => Assert.False(gf.Retired));
		}

		[Fact]
		public void RetiringSkipsAGaiaformerThatIsNotAvailable()
		{
			var player = Player(unlocked: 3);
			var busy = player.State.Gaiaformers.Single(gf => gf.Id == 2);
			busy.Available = false;
			busy.OnHexId = "1-1";

			var state = GaiaformingUtils.RetireGaiaformer(player);

			Assert.True(state.Gaiaformers.Single(gf => gf.Id == 1).Retired);
			Assert.False(state.Gaiaformers.Single(gf => gf.Id == 2).Retired);
		}

		[Fact]
		public void ARetiredGaiaformerIsUnlockedButNeitherAvailableNorOnAHex()
		{
			var player = Player(unlocked: 3);

			var retired = GaiaformingUtils.RetireGaiaformer(player).Gaiaformers.Single(gf => gf.Retired);

			Assert.True(retired.Unlocked);
			Assert.False(retired.Available);
			Assert.Null(retired.OnHexId);
			Assert.False(retired.SpentInGaiaArea);
		}

		[Fact]
		public void ARetiredGaiaformerIsNotAnAvailableOne()
		{
			var player = Player(unlocked: 2);
			player.State.Gaiaformers.Single(gf => gf.Id == 0).Available = false;
			Assert.True(GaiaformingUtils.HasAvailableGaiaformer(player.State));

			player.State = GaiaformingUtils.RetireGaiaformer(player);

			Assert.False(GaiaformingUtils.HasAvailableGaiaformer(player.State));
		}

		[Fact]
		public void ARetiredGaiaformerNeverCountsAsAvailableEvenIfFlagged()
		{
			var player = Player(unlocked: 1);
			var gaiaformer = player.State.Gaiaformers.Single(gf => gf.Unlocked);
			gaiaformer.Retired = true;

			Assert.False(GaiaformingUtils.HasAvailableGaiaformer(player.State));
		}

		[Fact]
		public void RetiringWithNoAvailableGaiaformerThrows()
		{
			var player = Player(unlocked: 0);

			Assert.Throws<InvalidOperationException>(() => GaiaformingUtils.RetireGaiaformer(player));
		}

		[Fact]
		public void GainingAGaiaformerOnTheResearchTrackLeavesARetiredOneRetired()
		{
			// The gain the research track really uses, not GaiaformingUtils.UnlockGaiaformer alone
			var player = Player(unlocked: 1);
			player.State = GaiaformingUtils.RetireGaiaformer(player);
			var game = new GaiaProjectGame { Players = [player] };

			new UnlockGaiaformerGain { PlayerId = player.Id }.ApplyTo(game, new NullAction { PlayerId = player.Id });

			var gaiaformers = player.State.Gaiaformers.OrderBy(gf => gf.Id).ToList();
			Assert.True(gaiaformers[0].Retired);
			Assert.False(gaiaformers[0].Available);
			Assert.True(gaiaformers[1].Unlocked);
			Assert.True(gaiaformers[1].Available);
			Assert.False(gaiaformers[1].Retired);
		}

		[Fact]
		public void TheCostOfAGaiaProjectStillCountsARetiredGaiaformer()
		{
			var player = Player(unlocked: 3);
			var before = GaiaformingUtils.GetActualCostForGaiaProject(player);

			player.State = GaiaformingUtils.RetireGaiaformer(player);
			var after = GaiaformingUtils.GetActualCostForGaiaProject(player);

			Assert.Equal((before.Bowl1, before.Bowl2, before.Bowl3, before.Brainstone), (after.Bowl1, after.Bowl2, after.Bowl3, after.Brainstone));
			Assert.Equal(3, after.Bowl1 + after.Bowl2 + after.Bowl3 + (after.Brainstone ? 1 : 0));
		}

		[Fact]
		public void ARetiredGaiaformerIsStoredAndABaseOneIsWrittenAsBefore()
		{
			var player = Player(unlocked: 3);
			var fresh = player.State.Gaiaformers[0];
			var retired = GaiaformingUtils.RetireGaiaformer(player).Gaiaformers.Single(gf => gf.Retired);

			var freshJson = GameDocumentSerializer.ToJson(fresh);
			var retiredJson = GameDocumentSerializer.ToJson(retired);

			Assert.DoesNotContain("Retired", freshJson);
			Assert.Contains("\"Retired\":true", retiredJson);
			Assert.True(GameDocumentSerializer.FromJson<Gaiaformer>(retiredJson).Retired);
			Assert.False(GameDocumentSerializer.FromJson<Gaiaformer>(freshJson).Retired);
		}

		[Fact]
		public void CloningKeepsARetiredGaiaformerRetired()
		{
			var player = Player(unlocked: 3);
			player.State = GaiaformingUtils.RetireGaiaformer(player);

			Assert.Single(player.State.Clone().Gaiaformers, gf => gf.Retired);
		}

		/// <summary>A player whose first Gaiaformers are unlocked and available, as the research track and Factory.InitialPlayerState make them.</summary>
		private static PlayerInGame Player(int unlocked)
		{
			var state = Factory.InitialPlayerState(Race.Taklons, 1);
			foreach (var gaiaformer in state.Gaiaformers)
			{
				gaiaformer.Unlocked = gaiaformer.Id < unlocked;
				gaiaformer.Available = gaiaformer.Id < unlocked;
			}
			return new PlayerInGame { Id = "P1", RaceId = Race.Taklons, State = state };
		}
	}
}
