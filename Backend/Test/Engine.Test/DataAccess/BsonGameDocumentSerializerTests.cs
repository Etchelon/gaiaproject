using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Engine.Test.Logic.ActionHandlers;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Decisions;
using MongoDB.Bson;
using Xunit;

namespace Engine.Test.DataAccess
{
	public class BsonGameDocumentSerializerTests
	{
		[Fact]
		public async Task RoundTripIsStable()
		{
			var game = await new TestGameDataProvider().GetGame("ROUNDS_GAME");
			game.Id = ObjectId.GenerateNewId().ToString();
			var firstPlayer = game.Players[0];
			var secondPlayer = game.Players[1];
			var action = new ColonizePlanetAction
			{
				Id = 1,
				PlayerId = firstPlayer.Id,
				TargetHexId = game.BoardState.Map.Hexes.First().Id,
			};
			game.Actions.Add(action);
			// PendingDecision.PlayerId has no public setter: the factory fills it
			var decision = ChargePowerDecision.FromBuildOrUpgrade(action, 2);
			secondPlayer.Actions.MustTakeDecision(decision);

			var json1 = BsonGameDocumentSerializer.ToJson(game);
			using (JsonDocument.Parse(json1)) { }
			var back = BsonGameDocumentSerializer.FromJson<GaiaProjectGame>(json1);

			Assert.Equal(json1, BsonGameDocumentSerializer.ToJson(back));
			Assert.IsType<ColonizePlanetAction>(back.Actions.Single());
			Assert.IsType<ChargePowerDecision>(back.Players[1].Actions.PendingDecision);
		}
	}
}
