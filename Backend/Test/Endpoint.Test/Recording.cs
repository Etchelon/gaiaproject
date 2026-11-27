using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Endpoint.Test
{
	/// <summary>A recording of Recordings/ (see Backend/Endpoint/Recording): one JSON object per line, the created line first.</summary>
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
