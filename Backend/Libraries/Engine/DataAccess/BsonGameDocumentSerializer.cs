using MongoDB.Bson;
using MongoDB.Bson.IO;
using MongoDB.Bson.Serialization;

namespace GaiaProject.Engine.DataAccess
{
	/// <summary>
	/// Turns a game document into JSON text and back with MongoDB.Bson, so the Bson* attributes
	/// of the Engine's classes keep driving the format. A stopgap until plain .NET JSON replaces it.
	/// </summary>
	public static class BsonGameDocumentSerializer
	{
		private static readonly JsonWriterSettings Settings = new JsonWriterSettings { OutputMode = JsonOutputMode.CanonicalExtendedJson };

		public static string ToJson<T>(T document)
		{
			return document.ToJson(Settings);
		}

		public static T FromJson<T>(string json)
		{
			return BsonSerializer.Deserialize<T>(json);
		}
	}
}
