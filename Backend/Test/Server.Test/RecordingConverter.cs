using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Model;
using Xunit;

namespace Server.Test
{
	/// <summary>
	/// One-off: with CONVERT_RECORDINGS=1, rewrites the two stored documents of the created line of every recording in
	/// the project's source folder from the MongoDB format to the System.Text.Json one. Every other line is copied as
	/// bytes. Without the variable it does nothing.
	/// </summary>
	public class RecordingConverter
	{
		/// <summary>Escapes only what JSON requires, as the recorder writes its lines.</summary>
		private static readonly JsonSerializerOptions LineOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

		[Fact]
		public void ConvertRecordings()
		{
			if (Environment.GetEnvironmentVariable("CONVERT_RECORDINGS") != "1")
			{
				return;
			}
			foreach (var path in Directory.GetFiles(Path.Combine(Snapshots.ProjectFolder(), "Recordings"), "*.jsonl.gz"))
			{
				byte[] bytes;
				using (var input = new GZipStream(File.OpenRead(path), CompressionMode.Decompress))
				using (var buffer = new MemoryStream())
				{
					input.CopyTo(buffer);
					bytes = buffer.ToArray();
				}
				var end = Array.IndexOf(bytes, (byte)'\n');
				var created = JsonNode.Parse(bytes.AsSpan(0, end))!.AsObject();
				created["gameDocument"] = GameDocumentSerializer.ToJson(BsonGameDocumentSerializer.FromJson<GaiaProjectGame>((string)created["gameDocument"]!));
				created["initialStateDocument"] = GameDocumentSerializer.ToJson(BsonGameDocumentSerializer.FromJson<InitialGaiaProjectGameState>((string)created["initialStateDocument"]!));
				var line = new UTF8Encoding(false).GetBytes(created.ToJsonString(LineOptions));

				using var output = new GZipStream(File.Create(path), CompressionLevel.SmallestSize);
				output.Write(line);
				output.Write(bytes.AsSpan(end));
			}
		}
	}
}
