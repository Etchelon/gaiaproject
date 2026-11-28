using System.Collections.Concurrent;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace GaiaProject.Server.Recording;

/// <summary>
/// Writes the recordings, one file per game: &lt;directory&gt;/&lt;game id&gt;.jsonl, one JSON object per line.
/// A singleton, because the lock of a game must be shared by every request.
/// </summary>
public sealed class GameRecorder(string directory)
{
	/// <summary>Escapes only what JSON requires, as Newtonsoft wrote the old server's recordings.</summary>
	private static readonly JsonSerializerOptions LineOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

	private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();

	public SemaphoreSlim LockFor(string gameId) => _locks.GetOrAdd(gameId, _ => new SemaphoreSlim(1, 1));

	/// <summary>Appends a line numbered after those already in the file, its seq first. The caller holds the game's lock.</summary>
	public async Task Append(string gameId, JsonObject line)
	{
		var path = Path.Combine(directory, $"{gameId}.jsonl");
		var seq = File.Exists(path) ? File.ReadLines(path).Count() + 1 : 1;
		line.Insert(0, "seq", seq);
		Directory.CreateDirectory(directory);
		await File.AppendAllTextAsync(path, line.ToJsonString(LineOptions) + "\n");
	}
}
