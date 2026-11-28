using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Endpoint.Test
{
	/// <summary>
	/// Compares what the API sends with what was recorded: parsed JSON, property order ignored, array order kept,
	/// dates compared as instants, after removing the properties that are not part of the contract.
	/// </summary>
	public static class JsonContract
	{
		/// <summary>Removed at any depth before comparing.</summary>
		private static readonly string[] IgnoredProperties =
		{
			"$type", // Newtonsoft's type annotations: the website never reads them and step 3 stops sending them
		};

		/// <summary>Replaces a non-null wall-clock value, so that two instants are equal but set-vs-null is a difference.</summary>
		private const string InstantMarker = "(instant)";

		private const int ShownLength = 120;

		/// <summary>Reads recordings and responses alike: dates as DateTimeOffset, so that their offset is kept, and no depth limit.</summary>
		public static JToken Parse(string json)
		{
			using var reader = new JsonTextReader(new StringReader(json))
			{
				DateParseHandling = DateParseHandling.DateTimeOffset,
				MaxDepth = null,
			};
			return JToken.ReadFrom(reader);
		}

		/// <summary>Null when the two are equal after normalisation, otherwise "&lt;json path&gt;: expected &lt;value&gt;, actual &lt;value&gt;".</summary>
		/// <param name="strict">Masks nothing but "$type": log timestamps and "ended" are compared as values.</param>
		public static string? FirstDifference(JToken expected, JToken actual, bool strict = false)
		{
			return Compare(Normalise(expected, strict), Normalise(actual, strict), "");
		}

		/// <summary>The token as FirstDifference compares it.</summary>
		public static JToken Normalised(JToken token, bool strict) => Normalise(token, strict);

		private static JToken Normalise(JToken token, bool strict)
		{
			var copy = token.DeepClone();
			var objects = copy is JContainer container ? container.DescendantsAndSelf().OfType<JObject>() : Enumerable.Empty<JObject>();
			foreach (var property in objects.SelectMany(o => o.Properties()).Where(p => IgnoredProperties.Contains(p.Name)).ToList())
			{
				property.Remove();
			}
			// ended: when the game ended, wall-clock time of the last action (root of a view only)
			if (!strict && copy is JObject root)
			{
				MarkInstant(root, "ended");
				// timestamp: when a game log or sub-log was written, wall-clock time of the request
				foreach (var log in (root["gameLogs"] as JArray ?? new JArray()).OfType<JObject>())
				{
					MarkInstant(log, "timestamp");
					foreach (var subLog in (log["subLogs"] as JArray ?? new JArray()).OfType<JObject>())
					{
						MarkInstant(subLog, "timestamp");
					}
				}
			}
			return copy;
		}

		private static void MarkInstant(JObject owner, string name)
		{
			if (owner.TryGetValue(name, out var value) && value.Type != JTokenType.Null)
			{
				owner[name] = InstantMarker;
			}
		}

		private static string? Compare(JToken? expected, JToken? actual, string path)
		{
			switch (expected, actual)
			{
				case (JObject e, JObject a):
					foreach (var name in e.Properties().Select(p => p.Name).Union(a.Properties().Select(p => p.Name)))
					{
						var difference = Compare(e[name], a[name], Child(path, name));
						if (difference != null)
						{
							return difference;
						}
					}
					return null;
				case (JArray e, JArray a):
					for (var i = 0; i < Math.Max(e.Count, a.Count); i++)
					{
						var difference = Compare(i < e.Count ? e[i] : null, i < a.Count ? a[i] : null, $"{path}[{i}]");
						if (difference != null)
						{
							return difference;
						}
					}
					return null;
				case (JValue e, JValue a) when SameValue(e, a):
					return null;
				default:
					return $"{(path == "" ? "$" : path)}: expected {Show(expected)}, actual {Show(actual)}";
			}
		}

		private static bool SameValue(JValue expected, JValue actual)
		{
			return expected.Type == JTokenType.Date && actual.Type == JTokenType.Date
				? Instant(expected) == Instant(actual)
				: JToken.DeepEquals(expected, actual);
		}

		private static DateTime Instant(JValue date)
		{
			return date.Value is DateTimeOffset offset ? offset.UtcDateTime : ((DateTime)date.Value!).ToUniversalTime();
		}

		private static string Child(string path, string name)
		{
			var simple = name.Length > 0 && name.All(c => char.IsLetterOrDigit(c) || c == '_');
			return simple
				? (path == "" ? name : $"{path}.{name}")
				: $"{path}['{name}']";
		}

		private static string Show(JToken? token)
		{
			if (token == null)
			{
				return "(missing)";
			}
			var text = token.ToString(Formatting.None);
			return text.Length <= ShownLength ? text : text[..ShownLength] + "...";
		}
	}
}
