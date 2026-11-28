#nullable disable
using System;
using System.Linq;
using System.Text.Json.Nodes;
using GaiaProject.Engine.DataAccess;
using Xunit;

namespace Engine.Test.DataAccess
{
	/// <summary>
	/// The check every stored class goes through: a document read back from what was stored is stored unchanged by the next round trip.
	/// </summary>
	public static class StoredFormat
	{
		public static void AssertRoundTrips<T>(T document, string context)
		{
			// The first round trip settles what a document built in memory cannot say: a member left out
			// when null reads back as its initialiser (an empty list), which the next write stores
			var expected = GameDocumentSerializer.ToJson(GameDocumentSerializer.FromJson<T>(GameDocumentSerializer.ToJson(document)));
			var actual = GameDocumentSerializer.ToJson(GameDocumentSerializer.FromJson<T>(expected));
			if (actual != expected)
			{
				var path = FirstDifference(JsonNode.Parse(expected), JsonNode.Parse(actual), "$") ?? "$ (member order)";
				Assert.Fail($"{context}: the round trip changes the stored document at {path}");
			}
		}

		private static string FirstDifference(JsonNode a, JsonNode b, string path)
		{
			if (a is JsonObject objectA && b is JsonObject objectB)
			{
				foreach (var name in objectA.Select(p => p.Key).Union(objectB.Select(p => p.Key)))
				{
					if (!objectA.ContainsKey(name) || !objectB.ContainsKey(name))
					{
						return $"{path}.{name}";
					}
					var difference = FirstDifference(objectA[name], objectB[name], $"{path}.{name}");
					if (difference != null)
					{
						return difference;
					}
				}
				return null;
			}
			if (a is JsonArray arrayA && b is JsonArray arrayB)
			{
				if (arrayA.Count != arrayB.Count)
				{
					return path;
				}
				for (var i = 0; i < arrayA.Count; i++)
				{
					var difference = FirstDifference(arrayA[i], arrayB[i], $"{path}[{i}]");
					if (difference != null)
					{
						return difference;
					}
				}
				return null;
			}
			return JsonNode.DeepEquals(a, b) ? null : path;
		}
	}
}
