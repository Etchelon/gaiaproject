using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Endpoint.Test.Fakes;
using GaiaProject.Endpoint.Hubs;
using GaiaProject.Server;
using Newtonsoft.Json;
using Xunit;

namespace Endpoint.Test
{
	/// <summary>
	/// The old server (Backend/Endpoint) and the new one (Backend/Server) in memory side by side, each on its own fakes
	/// loaded with the same content, so that a request can be sent to both and their answers compared.
	/// </summary>
	public sealed class TwoServers : IDisposable
	{
		private readonly ReplayApplication<GaiaHub> _old;
		private readonly ReplayApplication<ServerAssembly> _new;
		private readonly HttpClient _oldClient;
		private readonly HttpClient _newClient;

		public InMemoryGameData OldGameData { get; } = new();
		public InMemoryUserData OldUserData { get; } = new();
		public InMemoryGameData NewGameData { get; } = new();
		public InMemoryUserData NewUserData { get; } = new();

		/// <summary>Where AssertSame keeps the new server's answers; null: they are compared with the old server's only.</summary>
		public Snapshots? Snapshots { get; set; }

		/// <param name="gameData">Copied into each server's game storage.</param>
		/// <param name="userData">Copied into each server's user storage.</param>
		public TwoServers(InMemoryGameData gameData, InMemoryUserData userData)
		{
			OldGameData.CopyFrom(gameData);
			OldUserData.CopyFrom(userData);
			NewGameData.CopyFrom(gameData);
			NewUserData.CopyFrom(userData);
			_old = new ReplayApplication<GaiaHub>(OldGameData, OldUserData);
			_new = new ReplayApplication<ServerAssembly>(NewGameData, NewUserData);
			_oldClient = _old.CreateClient();
			_newClient = _new.CreateClient();
		}

		/// <summary>Sends the same request to the old server, then to the new one.</summary>
		/// <param name="asUser">The signed-in user's id; null sends the request anonymously.</param>
		/// <param name="body">Sent as JSON: a string as it is, anything else serialized.</param>
		public async Task<(HttpResponseMessage old, HttpResponseMessage @new)> Send(HttpMethod method, string path, string? asUser, object? body = null)
		{
			var old = await _oldClient.SendAsync(Request(method, path, asUser, body));
			var @new = await _newClient.SendAsync(Request(method, path, asUser, body));
			return (old, @new);
		}

		/// <summary>Sends a request to the old server only, to drive it through a recording.</summary>
		public Task<HttpResponseMessage> SendOld(HttpMethod method, string path, string? asUser, object? body = null)
		{
			return _oldClient.SendAsync(Request(method, path, asUser, body));
		}

		/// <summary>
		/// Sends the request to both servers and fails unless they answer the same (see AssertAnswersEqual); then checks
		/// or writes the new server's answer in Snapshots, when set.
		/// </summary>
		/// <param name="context">Put before the failure message, to say where in a test the request was sent; names the snapshot file.</param>
		/// <param name="strict">False when each server wrote its own wall-clock values: JsonContract's normal mode.</param>
		/// <param name="bodyNotStored">Why the snapshot does not keep the body, when it differs per run.</param>
		/// <returns>The new server's status.</returns>
		public async Task<HttpStatusCode> AssertSame(HttpMethod method, string path, string? asUser, object? body = null, string? context = null,
			bool strict = true, string? bodyNotStored = null)
		{
			var (old, @new) = await Send(method, path, asUser, body);
			using (old)
			using (@new)
			{
				var label = context ?? $"{method} {path} as {asUser ?? "anonymous"}";
				var where = $"{(Snapshots == null ? "" : Snapshots.Folder + ": ")}{(context == null ? "" : context + ": ")}{method} {path} as {asUser ?? "anonymous"}";
				var newBody = await @new.Content.ReadAsStringAsync();
				await AssertAnswersEqual(where, old, @new, newBody, strict);
				Snapshots?.Check(method, path, asUser, Json(body), label, @new, newBody, bodyNotStored);
				return @new.StatusCode;
			}
		}

		/// <summary>
		/// The status always; the content type and the body for a 2xx, and for a 400 or 401 that is not a framework
		/// problem (application/problem+json, whose trace id changes per request: status and content type only). A JSON
		/// body is compared with JsonContract, any other body as text.
		/// </summary>
		private static async Task AssertAnswersEqual(string where, HttpResponseMessage old, HttpResponseMessage @new, string newBody, bool strict)
		{
			var oldBody = await old.Content.ReadAsStringAsync();
			if (old.StatusCode != @new.StatusCode)
			{
				Assert.Fail($"{where}: status: old {(int)old.StatusCode} {oldBody}, new {(int)@new.StatusCode} {newBody}");
			}

			var status = (int)old.StatusCode;
			var oldType = old.Content.Headers.ContentType;
			var problem = oldType?.MediaType == "application/problem+json";
			var comparesType = status is >= 200 and < 300 || status is 400 or 401;
			if (!comparesType)
			{
				return;
			}
			Assert.True(oldType?.ToString() == @new.Content.Headers.ContentType?.ToString(),
				$"{where}: content type: old {oldType}, new {@new.Content.Headers.ContentType}");
			if (problem)
			{
				return;
			}

			if (oldType?.MediaType?.Contains("json") == true && oldBody.Length > 0)
			{
				var difference = JsonContract.FirstDifference(JsonContract.Parse(oldBody), JsonContract.Parse(newBody), strict);
				if (difference != null)
				{
					Assert.Fail($"{where}: {difference}");
				}
			}
			else
			{
				Assert.True(oldBody == newBody, $"{where}: body: old {oldBody}, new {newBody}");
			}
		}

		private static HttpRequestMessage Request(HttpMethod method, string path, string? asUser, object? body)
		{
			var request = new HttpRequestMessage(method, path);
			if (asUser != null)
			{
				request.Headers.Add(TestAuthHandler.UserHeader, asUser);
			}
			if (body != null)
			{
				request.Content = new StringContent(Json(body)!, Encoding.UTF8, "application/json");
			}
			return request;
		}

		/// <summary>A request body as sent: a string as it is, anything else serialized.</summary>
		private static string? Json(object? body) => body == null ? null : body as string ?? JsonConvert.SerializeObject(body);

		public void Dispose()
		{
			_oldClient.Dispose();
			_newClient.Dispose();
			_old.Dispose();
			_new.Dispose();
		}
	}
}
