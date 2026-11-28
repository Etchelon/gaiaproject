using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;
using Xunit.Abstractions;
using Xunit.Sdk;

[assembly: TestFramework("Server.Test.UnclaimedSnapshotsLast", "Server.Test")]

namespace Server.Test
{
	/// <summary>
	/// The server's answers to the requests of one case, one file per request under Snapshots/: where the storage comes
	/// from, the request and the answer. With UPDATE_SNAPSHOTS=1 the files are written, otherwise each answer is compared
	/// with its file, and a missing file fails.
	/// </summary>
	public sealed class Snapshots
	{
		/// <summary>Written by the run that sets it, read by every other run.</summary>
		internal static bool Updating => Environment.GetEnvironmentVariable("UPDATE_SNAPSHOTS") == "1";

		/// <summary>The files used by this run, lower case: two requests must not share one (macOS ignores case).</summary>
		private static readonly ConcurrentDictionary<string, string> Claimed = new();

		private static readonly Lazy<string> DefaultRoot = new(() => Path.Combine(ProjectFolder(), "Snapshots"));

		/// <summary>A body longer than this, written compact, is kept on one line.</summary>
		private const int LargeBody = 4096;

		/// <summary>Stands for a large body while the rest of the file is indented.</summary>
		private const string OneLineBody = "(body on one line)";

		private readonly string _root;
		private readonly bool _updating;
		private readonly JObject _storage;
		private readonly bool _numbered;
		private readonly bool _wallClock;
		private readonly Dictionary<string, string> _aliases = new();
		private readonly ConcurrentDictionary<string, string> _claimed = new();
		private int _count;

		/// <param name="folder">The case's folder under Snapshots/, named after the test and its parameters.</param>
		/// <param name="storage">Where the storage the requests are sent to comes from, and whether it holds wall-clock values: see At and Built.</param>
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
			_wallClock = (bool)storage["wallClockWritten"]!;
		}

		public string Folder { get; }

		/// <summary>
		/// A recording's game once every line up to the one at index has been sent. A line after the created one is sent
		/// to a server during the test, which writes the wall-clock time of the request (log timestamps, "ended").
		/// </summary>
		/// <param name="change">What the test changes in it afterwards, if anything.</param>
		public static JObject At(Recording recording, int index, string? change = null)
		{
			var storage = new JObject { ["recording"] = recording.Name, ["line"] = recording.Lines[index]["seq"] };
			if (change != null)
			{
				storage["change"] = change;
			}
			storage["wallClockWritten"] = index > 0;
			return storage;
		}

		/// <summary>Storage the test builds without a recorded game.</summary>
		/// <param name="wallClockWritten">The test creates or changes a game, which writes the wall-clock time of its requests.</param>
		public static JObject Built(string how, bool wallClockWritten) => new() { ["built"] = how, ["wallClockWritten"] = wallClockWritten };

		/// <summary>True once a request of this run has used a file under Snapshots/.</summary>
		internal static bool AnyClaimed => !Claimed.IsEmpty;

		/// <summary>The files under Snapshots/ that no request of this run used, in order.</summary>
		internal static IReadOnlyList<string> Unclaimed()
		{
			var root = DefaultRoot.Value;
			return Directory.Exists(root)
				? Directory.GetFiles(root, "*.json", SearchOption.AllDirectories)
					.Where(f => !Claimed.ContainsKey(Path.GetFullPath(f).ToLowerInvariant()))
					.OrderBy(f => f, StringComparer.Ordinal)
					.ToList()
				: new List<string>();
		}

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
			if (!_claimed.TryAdd(Path.GetFullPath(file).ToLowerInvariant(), label))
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
				["response"] = Answer(response, responseBody, bodyNotStored, _wallClock),
			};
			var text = Text(actual);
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
		/// What is kept of an answer: the status always; the content type and the body for a 2xx, a 400 or a 401, except
		/// the body of an application/problem+json. When the storage holds wall-clock values written during
		/// the test, a JSON body is kept as JsonContract's normal mode sees it (a view's "ended" and log timestamps, set or
		/// null; each game of a list is a view), and says so; otherwise it is kept as it is and compared strictly.
		/// </summary>
		private static JObject Answer(HttpResponseMessage response, string body, string? bodyNotStored, bool wallClock)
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
				answer["bodyCompared"] = wallClock ? "normal" : "strict";
				answer["body"] = wallClock ? Normal(json) : json;
			}
			else
			{
				answer["bodyCompared"] = "text";
				answer["body"] = body;
			}
			return answer;
		}

		private static JToken Normal(JToken json)
		{
			var normal = JsonContract.Normalised(json, strict: false);
			// UserGames answers an array of games, AllGames a page { items, hasMore }
			var games = normal as JArray ?? (normal as JObject)?["items"] as JArray;
			foreach (var game in games?.ToList() ?? new List<JToken>())
			{
				game.Replace(JsonContract.Normalised(game, strict: false));
			}
			return normal;
		}

		/// <summary>The file's text: indented, except a large JSON body, compact on one line; LF line ends.</summary>
		private static string Text(JObject snapshot)
		{
			var response = (JObject)snapshot["response"]!;
			var compact = response["body"] is JContainer body ? body.ToString(Formatting.None) : null;
			var large = compact?.Length > LargeBody;
			if (large)
			{
				response["body"] = OneLineBody;
			}
			var text = snapshot.ToString(Formatting.Indented).Replace("\r\n", "\n");
			return (large ? text.Replace(JsonConvert.ToString(OneLineBody), compact) : text) + "\n";
		}

		/// <summary>Only the characters every file system accepts.</summary>
		private static string FileName(string text) => Regex.Replace(text, @"[^A-Za-z0-9 ,.=()\[\]{}_-]", "_");

		private string Aliased(string text)
		{
			return _aliases.Aggregate(text, (current, alias) => current.Replace(alias.Key, alias.Value));
		}

		/// <summary>The folder of the test project's source, found up from the build output.</summary>
		internal static string ProjectFolder()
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

		private static readonly JObject Storage = Snapshots.Built("nothing", wallClockWritten: false);

		private static readonly JObject WallClock = Snapshots.Built("a game changed by the test", wallClockWritten: true);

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
			Check(new Snapshots(_root, updating: true, "same", WallClock, numbered: false), """{"ended":"2026-11-28T12:00:00Z","value":1}""");

			Check(new Snapshots(_root, updating: false, "same", WallClock, numbered: false), """{"ended":"2026-11-28T13:00:00Z","value":1}""");
			var failure = Assert.ThrowsAny<Exception>(() =>
				Check(new Snapshots(_root, updating: false, "same", WallClock, numbered: false), """{"ended":"2026-11-28T13:00:00Z","value":2}"""));
			Assert.Contains("response.body.value: expected 1, actual 2", failure.Message);
		}

		/// <summary>Without wall-clock values written during the test, a recorded instant is a value like any other.</summary>
		[Fact]
		public void FixedStorageIsComparedStrictly()
		{
			Check(new Snapshots(_root, updating: true, "fixed", Storage, numbered: false), """{"ended":"2026-11-28T12:00:00Z"}""");

			var failure = Assert.ThrowsAny<Exception>(() =>
				Check(new Snapshots(_root, updating: false, "fixed", Storage, numbered: false), """{"ended":"2026-11-28T13:00:00Z"}"""));
			Assert.Contains("response.body.ended", failure.Message);
		}

		/// <summary>Each game of a list (an array, or a page's items) is a view: its "ended" is compared as set or null.</summary>
		[Theory]
		[InlineData("""[{"id":"a","ended":"{0}"}]""")]
		[InlineData("""{"items":[{"id":"a","ended":"{0}"}],"hasMore":false}""")]
		public void AGameOfAListComparesEndedAsSetOrNull(string list)
		{
			string Ended(string value) => list.Replace("\"{0}\"", value);
			Check(new Snapshots(_root, updating: true, "list", WallClock, numbered: false), Ended("\"2026-11-28T12:00:00Z\""));

			Check(new Snapshots(_root, updating: false, "list", WallClock, numbered: false), Ended("\"2026-11-28T13:00:00Z\""));
			var failure = Assert.ThrowsAny<Exception>(() =>
				Check(new Snapshots(_root, updating: false, "list", WallClock, numbered: false), Ended("null")));
			Assert.Contains("ended: expected \"(instant)\", actual null", failure.Message);
		}

		[Fact]
		public void TwoRequestsOnOneFileFail()
		{
			var snapshots = new Snapshots(_root, updating: true, "twice", Storage, numbered: false);
			Check(snapshots, "1");

			var failure = Assert.ThrowsAny<Exception>(() => Check(snapshots, "1"));

			Assert.Contains(Path.Combine(_root, "twice", "label.json") + ": used by two requests", failure.Message);
		}

		/// <summary>A body over 4 KB is written on one line, and read back as any other.</summary>
		[Fact]
		public void ALargeBodyIsOneLine()
		{
			var large = new JArray(Enumerable.Range(0, 1000).Select(i => new JObject { ["value"] = i })).ToString(Formatting.None);
			Check(new Snapshots(_root, updating: true, "large", Storage, numbered: false), large);

			var lines = File.ReadAllLines(Path.Combine(_root, "large", "label.json"));
			Assert.Contains(lines, l => l == "    \"body\": " + large);
			Check(new Snapshots(_root, updating: false, "large", Storage, numbered: false), large);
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

	/// <summary>Run after every other test by UnclaimedSnapshotsLast.</summary>
	public sealed class UnclaimedSnapshotsTests
	{
		/// <summary>
		/// Every file under Snapshots/ is used by a request of this run: a case that stops sending a request leaves its
		/// file behind. A run with UPDATE_SNAPSHOTS=1 fails here by design: it wrote the files and checked nothing. A run filtered to tests that keep no snapshot uses none and has nothing to check; a run filtered to
		/// some of the snapshot tests, or one where a snapshot test failed half-way, reports the files it did not reach.
		/// </summary>
		[Fact]
		public void EverySnapshotFileIsUsed()
		{
			if (Snapshots.Updating)
			{
				Assert.Fail("snapshots were written, nothing was checked: run again without UPDATE_SNAPSHOTS");
			}
			if (!Snapshots.AnyClaimed)
			{
				return;
			}
			var unclaimed = Snapshots.Unclaimed();
			Assert.True(unclaimed.Count == 0, $"{unclaimed.Count} snapshot files used by no request:\n{string.Join("\n", unclaimed)}");
		}
	}

	/// <summary>
	/// xunit's own framework, except that UnclaimedSnapshotsTests runs once every other test collection has ended (xunit 2
	/// has no assembly fixture, and runs collections in parallel in no set order).
	/// </summary>
	public sealed class UnclaimedSnapshotsLast : XunitTestFramework
	{
		public UnclaimedSnapshotsLast(IMessageSink messageSink)
			: base(messageSink)
		{
		}

		protected override ITestFrameworkExecutor CreateExecutor(AssemblyName assemblyName)
		{
			return new Executor(assemblyName, SourceInformationProvider, DiagnosticMessageSink);
		}

		private sealed class Executor : XunitTestFrameworkExecutor
		{
			public Executor(AssemblyName assemblyName, ISourceInformationProvider sourceInformationProvider, IMessageSink diagnosticMessageSink)
				: base(assemblyName, sourceInformationProvider, diagnosticMessageSink)
			{
			}

			protected override async void RunTestCases(IEnumerable<IXunitTestCase> testCases, IMessageSink executionMessageSink, ITestFrameworkExecutionOptions executionOptions)
			{
				using var runner = new Runner(TestAssembly, testCases, DiagnosticMessageSink, executionMessageSink, executionOptions);
				await runner.RunAsync();
			}
		}

		private sealed class Runner : XunitTestAssemblyRunner
		{
			public Runner(ITestAssembly testAssembly, IEnumerable<IXunitTestCase> testCases, IMessageSink diagnosticMessageSink,
				IMessageSink executionMessageSink, ITestFrameworkExecutionOptions executionOptions)
				: base(testAssembly, testCases, diagnosticMessageSink, executionMessageSink, executionOptions)
			{
			}

			protected override async Task<RunSummary> RunTestCollectionsAsync(IMessageBus messageBus, CancellationTokenSource cancellationTokenSource)
			{
				var last = TestCases.Where(c => c.TestMethod.TestClass.Class.Name == typeof(UnclaimedSnapshotsTests).FullName).ToList();
				TestCases = TestCases.Except(last).ToList();
				var summary = await base.RunTestCollectionsAsync(messageBus, cancellationTokenSource);
				if (last.Count > 0)
				{
					summary.Aggregate(await RunTestCollectionAsync(messageBus, last[0].TestMethod.TestClass.TestCollection, last, cancellationTokenSource));
				}
				return summary;
			}
		}
	}
}
