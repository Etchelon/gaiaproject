using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.ActionHandlers.Setup;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using Xunit;

namespace Engine.Test.Logic.Automa
{
	[Collection(SoloCreationCollection.Name)]
	public class SoloRaceSelectionTests : IDisposable
	{
		private readonly TextWriter _console = Console.Out;

		public SoloRaceSelectionTests()
		{
			Console.SetOut(TextWriter.Null);
		}

		public void Dispose()
		{
			Console.SetOut(_console);
		}

		private static async Task<string> FirstToPlace(Race personRace)
		{
			var game = await new SoloStore().Manager.CreateGame(SoloStore.Solo(Race.Geodens, AutomaDifficulty.Automa), SoloStore.PersonId);
			var action = new SelectRaceAction { Id = 1, PlayerId = SoloStore.PersonId, PlayerUsername = "Solo", Race = personRace };
			var effects = new SelectRaceActionHandler().Handle(game, action);
			return effects.OfType<PassTurnToPlayerEffect>().Single().PlayerId;
		}

		[Fact]
		public async Task APersonPickingIvitsLetsTheAutomaPlaceFirst()
		{
			Assert.Equal(PlayerInGame.AutomaId, await FirstToPlace(Race.Ivits));
		}

		[Fact]
		public async Task APersonPickingAnotherFactionPlacesFirst()
		{
			Assert.Equal(SoloStore.PersonId, await FirstToPlace(Race.Terrans));
		}
	}
}
