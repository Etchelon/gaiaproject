using System.Diagnostics;
using System.Text.Json;
using GaiaProject.Core.Logic;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Logic;
using GaiaProject.Snapshot;
using Microsoft.Extensions.Logging.Abstractions;

// Live game -> Backend/Test/Rules.Test/Snapshots/<name>.json, the file RuleGame.FromSnapshot reads.
// Usage: pnpm rules:snapshot <gameId> <name> [actionNumber]
if (args.Length is < 2 or > 3 || (args.Length == 3 && !int.TryParse(args[2], out _)))
{
	return Fail("Usage: pnpm rules:snapshot <gameId> <name> [actionNumber]");
}

var gameId = args[0];
var name = args[1];
if (name.Length == 0 || name.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.')) || name.StartsWith('.'))
{
	return Fail("The name may only hold letters, digits, '-', '_' and '.' (it becomes Snapshots/<name>.json)");
}

try
{
	var root = Run("git", "rev-parse --show-toplevel");
	var target = Path.Combine(root, "Backend", "Test", "Rules.Test", "Snapshots", $"{name}.json");
	if (File.Exists(target))
	{
		return Fail($"{target} exists; pick another name or delete it first");
	}

	var (url, key) = Credentials();
	// As Backend/Server/Program.cs does
	var supabase = new Supabase.Client(url, key, new Supabase.SupabaseOptions { AutoConnectRealtime = false });
	await supabase.InitializeAsync();
	var manager = new GameManager(NullLogger<GameManager>.Instance, new SupabaseGameDataProvider(supabase), new UserManager(new NoUsers()));

	var game = await manager.GetGame(gameId) ?? throw new Exception($"No game {gameId}");
	if (game.Ended.HasValue)
	{
		return Fail("ended games keep neither actions nor initial state; snapshot a game in progress");
	}
	if (args.Length == 3)
	{
		// Rollback's path, without saving
		game = await manager.GetGameAtAction(gameId, int.Parse(args[2]), persist: false);
	}

	Directory.CreateDirectory(Path.GetDirectoryName(target)!);
	await File.WriteAllTextAsync(target, GameDocumentSerializer.ToJson(game));
	Console.WriteLine($"Wrote {target}");
	return 0;
}
catch (Exception e)
{
	return Fail(e.Message);
}

static int Fail(string message)
{
	Console.Error.WriteLine(message);
	return 1;
}

// SUPABASE_URL and SUPABASE_SECRET_KEY, or else the local stack's (supabase status -o json: API_URL, SECRET_KEY)
static (string url, string key) Credentials()
{
	var url = Environment.GetEnvironmentVariable("SUPABASE_URL");
	var key = Environment.GetEnvironmentVariable("SUPABASE_SECRET_KEY");
	if (!string.IsNullOrWhiteSpace(url) && !string.IsNullOrWhiteSpace(key))
	{
		return (url, key);
	}

	string status;
	try
	{
		status = Run("npx", "supabase status -o json");
	}
	catch
	{
		throw new Exception("Local Supabase is not running: pnpm supabase:start (or set SUPABASE_URL and SUPABASE_SECRET_KEY)");
	}
	using var json = JsonDocument.Parse(status);
	url = string.IsNullOrWhiteSpace(url) && json.RootElement.TryGetProperty("API_URL", out var u) ? u.GetString() : url;
	key = string.IsNullOrWhiteSpace(key) && json.RootElement.TryGetProperty("SECRET_KEY", out var k) ? k.GetString() : key;
	if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(key))
	{
		throw new Exception("Local Supabase is not running: pnpm supabase:start (or set SUPABASE_URL and SUPABASE_SECRET_KEY)");
	}
	return (url, key);
}

static string Run(string file, string arguments)
{
	var info = new ProcessStartInfo(file, arguments) { RedirectStandardOutput = true, RedirectStandardError = true };
	using var process = Process.Start(info) ?? throw new Exception($"Cannot start {file}");
	var output = process.StandardOutput.ReadToEnd();
	process.StandardError.ReadToEnd();
	process.WaitForExit();
	if (process.ExitCode != 0)
	{
		throw new Exception($"{file} {arguments} failed");
	}
	return output.Trim();
}
