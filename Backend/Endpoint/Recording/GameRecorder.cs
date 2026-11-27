using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace GaiaProject.Endpoint.Recording
{
	/// <summary>
	/// Writes the recordings, one file per game: &lt;directory&gt;/&lt;game id&gt;.jsonl, one JSON object per line.
	/// A singleton, because the filter that feeds it is built per request and the lock of a game must be shared.
	/// </summary>
	public class GameRecorder
	{
		private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();
		private readonly string _directory;

		public GameRecorder(string directory)
		{
			_directory = directory;
		}

		public SemaphoreSlim LockFor(string gameId) => _locks.GetOrAdd(gameId, _ => new SemaphoreSlim(1, 1));

		/// <summary>Appends a line numbered after those already in the file. The caller holds the game's lock.</summary>
		public async Task Append(string gameId, JObject line)
		{
			var path = Path.Combine(_directory, $"{gameId}.jsonl");
			var seq = File.Exists(path) ? File.ReadLines(path).Count() + 1 : 1;
			line.AddFirst(new JProperty("seq", seq));
			Directory.CreateDirectory(_directory);
			await File.AppendAllTextAsync(path, line.ToString(Formatting.None) + "\n");
		}
	}
}
