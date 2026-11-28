using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Endpoint.Test
{
	/// <summary>A recording of Recordings/ (see Backend/Server/Recording): one JSON object per line, the created line first.</summary>
	public class Recording
	{
		public string Name { get; }
		public IReadOnlyList<JObject> Lines { get; }

		private Recording(string name, IReadOnlyList<JObject> lines)
		{
			Name = name;
			Lines = lines;
		}

		public JObject Created => Lines[0];
		public string GameId => (string)Created["gameId"]!;

		/// <summary>The players' ids, in the order of the created line.</summary>
		public string[] Players => ((JArray)Created["players"]!).Select(p => (string)p["id"]!).ToArray();

		/// <summary>The request a line (after the created one) stands for.</summary>
		public (HttpMethod method, string path, string? body) RequestOf(JObject line, string where)
		{
			return (string)line["kind"]! switch
			{
				"action" => (HttpMethod.Post, $"api/GaiaProject/Action/{GameId}", line["request"]!.ToString(Formatting.None)),
				"rollback" => (HttpMethod.Get, $"api/GaiaProject/RollbackGameAtAction/{GameId}?actionId={(int)line["actionId"]!}", null),
				var kind => throw new InvalidOperationException($"{where}: unknown kind {kind}"),
			};
		}

		public static string Folder => Path.Combine(System.AppContext.BaseDirectory, "Recordings");

		/// <summary>The names of the recordings, found at run time: adding a file adds a case.</summary>
		public static IEnumerable<string> Names()
		{
			return Directory.GetFiles(Folder, "*.jsonl.gz")
				.Select(f => Path.GetFileName(f)[..^".jsonl.gz".Length])
				.OrderBy(n => n);
		}

		public static Recording Load(string name)
		{
			using var file = File.OpenRead(Path.Combine(Folder, name + ".jsonl.gz"));
			using var reader = new StreamReader(new GZipStream(file, CompressionMode.Decompress));
			var lines = new List<JObject>();
			while (reader.ReadLine() is string line)
			{
				if (line.Length > 0)
				{
					lines.Add((JObject)JsonContract.Parse(line));
				}
			}
			return new Recording(name, lines);
		}
	}
}
