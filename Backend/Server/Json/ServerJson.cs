using System.Text.Json;
using System.Text.Json.Serialization;

namespace GaiaProject.Server.Json;

public static class ServerJson
{
	/// <summary>
	/// What the old server's Newtonsoft setup wrote and read: camelCase names, enums as numbers, nulls written, no $type;
	/// requests read case-insensitively, with numbers accepted as strings. A member declared as a base class is written
	/// with its actual class's members through [JsonDerivedType] on that base class.
	/// </summary>
	public static void Apply(JsonSerializerOptions options)
	{
		options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
		options.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
		options.PropertyNameCaseInsensitive = true;
		options.NumberHandling = JsonNumberHandling.AllowReadingFromString;
	}
}
