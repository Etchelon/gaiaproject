using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Server.Test.Fakes;
using Xunit;

namespace Server.Test
{
	/// <summary>The routes that need a signed-in user answer 401 to an anonymous request (status only: nothing is stored).</summary>
	public class AuthorizationTests
	{
		[Fact]
		public async Task UserGamesWithoutAUserIsUnauthorized()
		{
			using var server = new SnapshotServer(new InMemoryGameData(), new InMemoryUserData());

			using var response = await server.Send(HttpMethod.Get, "api/GaiaProject/UserGames?kind=active", null);

			Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		}

		[Fact]
		public async Task HubNegotiateWithoutAUserIsUnauthorized()
		{
			using var server = new SnapshotServer(new InMemoryGameData(), new InMemoryUserData());

			using var response = await server.Send(HttpMethod.Post, "hubs/gaia/negotiate?negotiateVersion=1", null);

			Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		}
	}
}
