using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Server.Test.Fakes;
using Xunit;

namespace Server.Test
{
	/// <summary>The server has no SignalR hub any more: live updates come from the database (Supabase Realtime).</summary>
	public class HubGoneTests
	{
		[Theory]
		[InlineData(null)]
		[InlineData("a-player")]
		public async Task HubNegotiateIsNotFoundWithOrWithoutAUser(string? asUser)
		{
			using var server = new SnapshotServer(new InMemoryGameData(), new InMemoryUserData());

			using var response = await server.Send(HttpMethod.Post, "hubs/gaia/negotiate?negotiateVersion=1", asUser);

			Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
		}
	}
}
