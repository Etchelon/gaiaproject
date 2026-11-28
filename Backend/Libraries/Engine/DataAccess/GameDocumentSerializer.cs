using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace GaiaProject.Engine.DataAccess
{
	/// <summary>
	/// Turns a game document into JSON text and back with System.Text.Json: the one place that knows the
	/// stored format. It stores the members a game always had: properties with a setter and public fields, by their
	/// C# names, polymorphic families with a "$type" discriminator, dates as UTC milliseconds.
	/// </summary>
	public static class GameDocumentSerializer
	{
		private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
		{
			IncludeFields = true,
			// Postgres jsonb reorders the keys of an object
			AllowOutOfOrderMetadataProperties = true,
			Converters = { new UtcMillisecondsDateTimeConverter() },
			TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { DropPropertiesWithoutSetter } },
		};

		public static string ToJson<T>(T document)
		{
			return JsonSerializer.Serialize(document, Options);
		}

		public static T FromJson<T>(string json)
		{
			return JsonSerializer.Deserialize<T>(json, Options);
		}

		/// <summary>
		/// A property without a setter is computed and never stored, whatever its type: the option for
		/// read-only properties does not cover collections. A non-public setter counts only with [JsonInclude].
		/// </summary>
		private static void DropPropertiesWithoutSetter(JsonTypeInfo typeInfo)
		{
			if (typeInfo.Kind != JsonTypeInfoKind.Object)
			{
				return;
			}
			for (var i = typeInfo.Properties.Count - 1; i >= 0; i--)
			{
				if (typeInfo.Properties[i].Set == null)
				{
					typeInfo.Properties.RemoveAt(i);
				}
			}
		}

		/// <summary>
		/// Dates are written in UTC with millisecond precision, a date of unspecified kind being local time,
		/// and read back as UTC from any ISO 8601 form. It also serves DateTime?.
		/// </summary>
		private sealed class UtcMillisecondsDateTimeConverter : JsonConverter<DateTime>
		{
			public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
			{
				// A text without an offset is UTC
				var date = DateTimeOffset.Parse(reader.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
				return TruncateToMilliseconds(date.UtcDateTime);
			}

			public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
			{
				// The smallest and the largest dates stay themselves whatever the local time zone
				var utc = value == DateTime.MinValue || value == DateTime.MaxValue ? DateTime.SpecifyKind(value, DateTimeKind.Utc) : value.ToUniversalTime();
				writer.WriteStringValue(TruncateToMilliseconds(utc).ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture));
			}

			private static DateTime TruncateToMilliseconds(DateTime value)
			{
				return value.AddTicks(-(value.Ticks % TimeSpan.TicksPerMillisecond));
			}
		}
	}
}
