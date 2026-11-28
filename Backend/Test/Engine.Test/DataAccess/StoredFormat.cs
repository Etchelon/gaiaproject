#nullable disable
using System;
using System.Linq;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Model.Board;
using Xunit;

namespace Engine.Test.DataAccess
{
	/// <summary>
	/// The two checks proving that the System.Text.Json format stores what the MongoDB format stores,
	/// for any document read from the MongoDB format.
	/// </summary>
	public static class StoredFormat
	{
		public static void AssertEquivalent<T>(T fromOldFormat, string context)
		{
			var oldJson = BsonGameDocumentSerializer.ToJson(fromOldFormat);
			var newJson = GameDocumentSerializer.ToJson(fromOldFormat);

			// Check 1: a round trip through the new format, compared in the old one with a round trip through
			// the old format. For a document read from the old format, the latter gives back oldJson itself;
			// for one built in memory, a member left out when null reads back as its initialiser in both.
			var expected = BsonGameDocumentSerializer.ToJson(BsonGameDocumentSerializer.FromJson<T>(oldJson));
			var actual = BsonGameDocumentSerializer.ToJson(GameDocumentSerializer.FromJson<T>(newJson));
			if (actual != expected)
			{
				var path = FirstDifference(JsonNode.Parse(expected), JsonNode.Parse(actual), "$") ?? "$ (member order)";
				Assert.Fail($"{context}: the round trip through the new format changes the stored document at {path}");
			}

			// Check 2: the same member names at every level
			AssertSameMembers(JsonNode.Parse(newJson), JsonNode.Parse(oldJson), typeof(T), "$", context);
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

		private static void AssertSameMembers(JsonNode newNode, JsonNode oldNode, Type declaredType, string path, string context)
		{
			declaredType = Nullable.GetUnderlyingType(declaredType) ?? declaredType;
			if (IsValue(oldNode))
			{
				Assert.False(newNode is JsonObject || newNode is JsonArray, $"{context}: {path} is a value in the old format, not in the new one");
				return;
			}
			if (oldNode is JsonArray oldArray)
			{
				var newArray = newNode as JsonArray;
				Assert.True(newArray?.Count == oldArray.Count, $"{context}: {path} is an array of {oldArray.Count} in the old format, not in the new one");
				var elementType = declaredType.IsArray ? declaredType.GetElementType() : declaredType.GetGenericArguments().Single();
				for (var i = 0; i < oldArray.Count; i++)
				{
					AssertSameMembers(newArray[i], oldArray[i], elementType, $"{path}[{i}]", context);
				}
				return;
			}

			var oldObject = (JsonObject)oldNode;
			var newObject = newNode as JsonObject;
			Assert.True(newObject != null, $"{context}: {path} is an object in the old format, not in the new one");
			var isPolymorphic = declaredType.GetCustomAttribute<JsonPolymorphicAttribute>(inherit: false) != null;
			string oldTypeName = null;
			var oldNames = oldObject
				.Where(p => p.Key != "_t" || isPolymorphic)
				// MongoDB also writes Hex.Id, a computed property without a setter (its id convention maps a
				// get-only Id despite [BsonNoId]) that it never reads back: the new format leaves it out
				.Where(p => !(declaredType == typeof(Hex) && p.Key == nameof(Hex.Id)))
				.Select(p => p.Key switch { "_id" => "Id", "_t" => "$type", _ => p.Key })
				.ToHashSet();
			if (isPolymorphic && oldObject["_t"] is JsonNode marker)
			{
				oldTypeName = (string)(marker is JsonArray hierarchy ? hierarchy[^1] : marker);
			}
			var newNames = newObject.Select(p => p.Key).ToHashSet();
			var missing = oldNames.Except(newNames).ToList();
			var added = newNames.Except(oldNames).ToList();
			Assert.True(missing.Count == 0 && added.Count == 0,
				$"{context}: at {path} the new format lacks [{string.Join(", ", missing)}] and adds [{string.Join(", ", added)}]");

			var actualType = declaredType;
			if (isPolymorphic)
			{
				var newTypeName = (string)newObject["$type"];
				Assert.True(newTypeName == oldTypeName, $"{context}: at {path} the new format's $type is {newTypeName}, the old format's _t is {oldTypeName}");
				actualType = declaredType.GetCustomAttributes<JsonDerivedTypeAttribute>(inherit: false)
					.Single(d => (string)d.TypeDiscriminator == newTypeName)
					.DerivedType;
			}
			foreach (var (name, value) in newObject)
			{
				if (name == "$type")
				{
					continue;
				}
				var memberType = actualType.GetProperty(name, BindingFlags.Public | BindingFlags.Instance)?.PropertyType
					?? actualType.GetField(name, BindingFlags.Public | BindingFlags.Instance)?.FieldType
					?? throw new InvalidOperationException($"{context}: {actualType.Name} has no member {name} ({path})");
				var oldName = name == "Id" && oldObject.ContainsKey("_id") ? "_id" : name;
				AssertSameMembers(value, oldObject[oldName], memberType, $"{path}.{name}", context);
			}
		}

		/// <summary>
		/// A value, including MongoDB's wrapped values such as {"$numberInt": "1"} or {"$date": {...}}
		/// </summary>
		private static bool IsValue(JsonNode node)
		{
			return node is JsonValue
				|| node == null
				|| node is JsonObject wrapped && wrapped.Count == 1 && wrapped.Single().Key.StartsWith('$');
		}
	}
}
