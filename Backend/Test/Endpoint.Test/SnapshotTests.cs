using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Endpoint.Test
{
	/// <summary>
	/// The new server's answers to the requests of one differential case, one file per request under Snapshots/: where the
	/// storage comes from, the request and the answer. With UPDATE_SNAPSHOTS=1 the files are written, otherwise each answer
	/// is compared with its file as TwoServers.AssertSame compares the two servers, and a missing file fails.
	/// </summary>
	public sealed class Snapshots
	{
		/// <summary>Written by the run that sets it, read by every other run.</summary>
		private static bool Updating => Environment.GetEnvironmentVariable("UPDATE_SNAPSHOTS") == "1";

		/// <summary>The files used by this run, lower case: two requests must not share one (macOS ignores case).</summary>
		private static readonly ConcurrentDictionary<string, string> Claimed = new();

		private static readonly Lazy<string> DefaultRoot = new(() => Path.Combine(ProjectFolder(), "Snapshots"));

		private readonly string _root;
		private readonly bool _updating;
		private readonly JObject _storage;
		private readonly bool _numbered;
		private readonly Dictionary<string, string> _aliases = new();
		private readonly ConcurrentDictionary<string, string> _claimed = new();
		private int _count;

		/// <param name="folder">The case's folder under Snapshots/, named after the test and its parameters.</param>
		/// <param name="storage">Where the storage the requests are sent to comes from: see At and Built.</param>
		/// <param name="numbered">Each request's file is numbered in the order it is sent: for requests that change the storage.</param>
		public Snapshots(string folder, JObject storage, bool numbered = true)
			: this(DefaultRoot.Value, Updating, folder, storage, numbered)
		{
			_claimed = Claimed;
		}

		/// <summary>For SnapshotTests: files under root, claimed by this instance only.</summary>
		internal Snapshots(string root, bool updating, string folder, JObject storage, bool numbered)
		{
			_root = root;
			_updating = updating;
			Folder = folder;
			_storage = storage;
			_numbered = numbered;
		}

		public string Folder { get; }

		/// <summary>A recording's game once every line up to the one at index has been sent.</summary>
		/// <param name="change">What the test changes in it afterwards, if anything.</param>
		public static JObject At(Recording recording, int index, string? change = null)
		{
			var storage = new JObject { ["recording"] = recording.Name, ["line"] = recording.Lines[index]["seq"] };
			if (change != null)
			{
				storage["change"] = change;
			}
			return storage;
		}

		/// <summary>Storage the test builds without a recorded game.</summary>
		public static JObject Built(string how) => new() { ["built"] = how };

		/// <summary>
		/// A value that changes per run (the id of a game created by the test, a player picked at random), written in the
		/// stored request as name: it is described in the storage.
		/// </summary>
		public void Alias(string value, string name) => _aliases[value] = name;

		/// <summary>Writes the answer to its file, or fails unless it is the one the file holds.</summary>
		/// <param name="label">Names the file, after its number for a numbered case.</param>
		/// <param name="bodyNotStored">Why the body is not kept, when it differs per run.</param>
		public void Check(HttpMethod method, string path, string? asUser, string? body, string label, HttpResponseMessage response, string responseBody, string? bodyNotStored = null)
		{
			_count++;
			var folder = Folder.Split('/').Select(FileName).Prepend(_root).ToArray();
			var file = Path.Combine(Path.Combine(folder), (_numbered ? $"{_count:00} " : "") + FileName(Aliased(label)) + ".json");
			if (!_claimed.TryAdd(file.ToLowerInvariant(), label))
			{
				Assert.Fail($"{file}: used by two requests");
			}

			var actual = new JObject
			{
				["storage"] = _storage,
				["request"] = new JObject
				{
					["method"] = method.Method,
					["path"] = Aliased(path),
					["user"] = asUser == null ? null : Aliased(asUser),
					["body"] = body == null ? null : Aliased(body),
				},
				["response"] = Answer(response, responseBody, bodyNotStored),
			};
			var text = actual.ToString(Formatting.Indented).Replace("\r\n", "\n") + "\n";
			if (_updating)
			{
				Directory.CreateDirectory(Path.GetDirectoryName(file)!);
				File.WriteAllText(file, text, new UTF8Encoding(false));
				return;
			}
			if (!File.Exists(file))
			{
				Assert.Fail($"{file}: missing snapshot (UPDATE_SNAPSHOTS=1 writes it)");
			}
			var difference = JsonContract.FirstDifference(JsonContract.Parse(File.ReadAllText(file)), JsonContract.Parse(text), strict: true);
			Assert.True(difference == null, $"{file}: {difference}");
		}

		/// <summary>
		/// What TwoServers.AssertSame compares: the status always; the content type and the body for a 2xx, a 400 or a
		/// 401, except the body of an application/problem+json. A JSON body that holds wall-clock values (a view's "ended",
		/// its log timestamps; each game of a list is a view) is kept as JsonContract's normal mode sees it, set or null,
		/// and says so.
		/// </summary>
		private static JObject Answer(HttpResponseMessage response, string body, string? bodyNotStored)
		{
			var status = (int)response.StatusCode;
			var answer = new JObject { ["status"] = status };
			var type = response.Content.Headers.ContentType;
			if (status is not (>= 200 and < 300 or 400 or 401))
			{
				answer["bodyNotStored"] = "a 404 or 5xx body is not contract: the status only";
				return answer;
			}
			answer["contentType"] = type?.ToString();
			if (type?.MediaType == "application/problem+json")
			{
				answer["bodyNotStored"] = "a framework problem carries a trace id that changes per request";
			}
			else if (bodyNotStored != null)
			{
				answer["bodyNotStored"] = bodyNotStored;
			}
			else if (type?.MediaType?.Contains("json") == true && body.Length > 0)
			{
				var json = JsonContract.Parse(body);
				var normal = JsonContract.Normalised(json, strict: false);
				// UserGames answers an array of games, AllGames a page { items, hasMore }
				var games = normal as JArray ?? (normal as JObject)?["items"] as JArray;
				foreach (var game in games?.ToList() ?? new List<JToken>())
				{
					game.Replace(JsonContract.Normalised(game, strict: false));
				}
				var wallClock = !JToken.DeepEquals(normal, json);
				answer["bodyCompared"] = wallClock ? "normal" : "strict";
				answer["body"] = wallClock ? normal : json;
			}
			else
			{
				answer["bodyCompared"] = "text";
				answer["body"] = body;
			}
			return answer;
		}

		/// <summary>Only the characters every file system accepts.</summary>
		private static string FileName(string text) => Regex.Replace(text, @"[^A-Za-z0-9 ,.=()\[\]{}_-]", "_");

		private string Aliased(string text)
		{
			return _aliases.Aggregate(text, (current, alias) => current.Replace(alias.Key, alias.Value));
		}

		/// <summary>The folder of the test project's source, found up from the build output.</summary>
		private static string ProjectFolder()
		{
			var folder = new DirectoryInfo(AppContext.BaseDirectory);
			while (folder != null && folder.GetFiles("*.csproj").Length == 0)
			{
				folder = folder.Parent;
			}
			return folder?.FullName ?? throw new InvalidOperationException($"no project folder above {AppContext.BaseDirectory}");
		}
	}

	/// <summary>Snapshots in a folder of their own, written and then read back.</summary>
	public sealed class SnapshotTests : IDisposable
	{
		private readonly string _root = Path.Combine(Path.GetTempPath(), "snapshot-tests-" + Guid.NewGuid().ToString("N"));

		private static readonly JObject Storage = Snapshots.Built("nothing");

		[Fact]
		public void AMissingFileFailsNamingIt()
		{
			var snapshots = new Snapshots(_root, updating: false, "missing", Storage, numbered: true);

			var failure = Assert.ThrowsAny<Exception>(() => Check(snapshots, "\"answer\""));

			Assert.Contains(Path.Combine(_root, "missing", "01 label.json"), failure.Message);
			Assert.Contains("missing snapshot", failure.Message);
		}

		[Fact]
		public void TheStoredAnswerPassesAndAnotherFails()
		{
			Check(new Snapshots(_root, updating: true, "same", Storage, numbered: false), """{"ended":"2026-11-28T12:00:00Z","value":1}""");

			Check(new Snapshots(_root, updating: false, "same", Storage, numbered: false), """{"ended":"2026-11-28T13:00:00Z","value":1}""");
			var failure = Assert.ThrowsAny<Exception>(() =>
				Check(new Snapshots(_root, updating: false, "same", Storage, numbered: false), """{"ended":"2026-11-28T13:00:00Z","value":2}"""));
			Assert.Contains("response.body.value: expected 1, actual 2", failure.Message);
		}

		private static void Check(Snapshots snapshots, string body)
		{
			using var response = new HttpResponseMessage(HttpStatusCode.OK)
			{
				Content = new StringContent(body, Encoding.UTF8, "application/json"),
			};
			snapshots.Check(HttpMethod.Get, "api/path", null, null, "label", response, body);
		}

		public void Dispose()
		{
			if (Directory.Exists(_root))
			{
				Directory.Delete(_root, recursive: true);
			}
		}
	}
}
