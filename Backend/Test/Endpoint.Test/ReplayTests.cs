using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Endpoint.Test.Fakes;
using GaiaProject.Endpoint.Recording;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Endpoint.Test
{
	/// <summary>
	/// Replays every recording of Recordings/ against the API through HTTP: each recorded request is sent again as the
	/// recorded player, and its status, its response and what Game/{id} gives every player and an anonymous visitor
	/// afterwards must match the recording.
	/// </summary>
	public class ReplayTests
	{
		private const string Anonymous = "anonymous";

		public static TheoryData<string> Recordings()
		{
			var data = new TheoryData<string>();
			foreach (var name in Recording.Names())
			{
				data.Add(name);
			}
			return data;
		}

		[Theory]
		[MemberData(nameof(Recordings))]
		public async Task Replays(string recording)
		{
			var loaded = Recording.Load(recording);
			using var app = Host(loaded);
			await Replay(loaded, app);
		}

		[Fact]
		public async Task TheRecorderIsOffInTheTestHost()
		{
			var recording = Recording.Load(Recording.Names().First());
			using var app = Host(recording);

			Assert.Null(app.Services.GetService<GameRecorder>());
			var filters = app.Services.GetRequiredService<IOptions<MvcOptions>>().Value.Filters;
			Assert.DoesNotContain(filters, f => f is TypeFilterAttribute { ImplementationType: var type } && type == typeof(RecordingFilter));

			// Where the recorder writes in development: Recording:Directory of appsettings.Development.json, from the content root
			var contentRoot = app.Services.GetRequiredService<IWebHostEnvironment>().ContentRootPath;
			var file = new FileInfo(Path.Combine(Path.GetFullPath("../../.recordings", contentRoot), recording.GameId + ".jsonl"));
			var before = file.Exists ? file.Length : -1;
			await Replay(recording, app);
			file.Refresh();
			Assert.Equal(before, file.Exists ? file.Length : -1);
		}

		private static ReplayApplication Host(Recording recording)
		{
			var created = recording.Created;
			var gameData = new InMemoryGameData();
			gameData.Add(recording.GameId, (string)created["gameDocument"]!, (string)created["initialStateDocument"]!);
			return new ReplayApplication(gameData, new InMemoryUserData((JArray)created["players"]!));
		}

		private static async Task Replay(Recording recording, ReplayApplication app)
		{
			using var client = app.CreateClient();
			var views = (JObject)recording.Created["views"]!;
			await CompareViews(client, recording, recording.Created, views);
			foreach (var line in recording.Lines.Skip(1))
			{
				var seq = (int)line["seq"]!;
				var playerId = (string)line["playerId"]!;
				var request = (string)line["kind"]! switch
				{
					"action" => new HttpRequestMessage(HttpMethod.Post, $"api/GaiaProject/Action/{recording.GameId}")
					{
						Content = new StringContent(line["request"]!.ToString(Formatting.None), Encoding.UTF8, "application/json"),
					},
					"rollback" => new HttpRequestMessage(HttpMethod.Get, $"api/GaiaProject/RollbackGameAtAction/{recording.GameId}?actionId={(int)line["actionId"]!}"),
					var kind => throw new InvalidOperationException($"{recording.Name} line {seq}: unknown kind {kind}"),
				};
				var (status, body) = await Send(client, request, playerId);

				var where = $"{recording.Name} line {seq} viewer {playerId}";
				var recordedStatus = (int)line["status"]!;
				if (status != recordedStatus)
				{
					Assert.Fail($"{where}: status: expected {recordedStatus}, actual {status}");
				}
				// A 5xx is recorded as its status only
				if (recordedStatus < 500)
				{
					AssertSame(where, line["response"]!, body);
				}

				// A request that changed nothing has no views: the last ones recorded must still hold
				if (line["views"] is JObject recorded)
				{
					views = recorded;
				}
				await CompareViews(client, recording, line, views);
			}
		}

		private static async Task CompareViews(HttpClient client, Recording recording, JObject line, JObject views)
		{
			foreach (var view in views.Properties())
			{
				var viewer = view.Name;
				var (status, body) = await Send(client, new HttpRequestMessage(HttpMethod.Get, $"api/GaiaProject/Game/{recording.GameId}"), viewer == Anonymous ? null : viewer);
				var where = $"{recording.Name} line {line["seq"]} viewer {viewer}";
				if (status != 200)
				{
					Assert.Fail($"{where}: status: expected 200, actual {status}");
				}
				AssertSame(where, view.Value, body);
			}
		}

		private static async Task<(int status, JToken body)> Send(HttpClient client, HttpRequestMessage request, string? playerId)
		{
			if (playerId != null)
			{
				request.Headers.Add(TestAuthHandler.UserHeader, playerId);
			}
			using var response = await client.SendAsync(request);
			var text = await response.Content.ReadAsStringAsync();
			return ((int)response.StatusCode, text.Length == 0 ? JValue.CreateNull() : JsonContract.Parse(text));
		}

		private static void AssertSame(string where, JToken expected, JToken actual)
		{
			var difference = JsonContract.FirstDifference(expected, actual);
			if (difference != null)
			{
				Assert.Fail($"{where}: {difference}");
			}
		}
	}
}
