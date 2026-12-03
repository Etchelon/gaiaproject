using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Engine.Test.Logic.Automa;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using Xunit;

namespace Engine.Test.DataAccess
{
	/// <summary>
	/// The members a game document stores today, kept in StoredMembers.baseline.txt. A member added later must be
	/// left out of the document when empty, so that a base game is stored as it is today. With
	/// UPDATE_STORED_MEMBERS=1 the first test rewrites the baseline: only a change of the base game itself may do that.
	/// </summary>
	[Collection(SoloCreationCollection.Name)]
	public class StoredMembersBaselineTests : IDisposable
	{
		private const string BaselineFile = "StoredMembers.baseline.txt";

		private readonly TextWriter _console = Console.Out;

		// Creating a game may write to the console, like SoloCreationTests
		public StoredMembersBaselineTests()
		{
			Console.SetOut(TextWriter.Null);
		}

		public void Dispose()
		{
			Console.SetOut(_console);
		}

		[Fact]
		public void AMemberAddedSinceTheBaselineIsLeftOutWhenEmpty()
		{
			var current = CurrentMembers();
			if (Environment.GetEnvironmentVariable("UPDATE_STORED_MEMBERS") == "1")
			{
				File.WriteAllLines(SourcePath(), current.Select(c => c.Line));
				Assert.Fail("the baseline was written, nothing was checked: run again without UPDATE_STORED_MEMBERS");
			}
			var baseline = Baseline().ToHashSet();
			// A class the baseline does not know is reached only through a new member, and that member is checked
			var knownClasses = baseline.Select(ClassOf).ToHashSet();
			var offenders = current
				.Where(c => !baseline.Contains(c.Line) && knownClasses.Contains(ClassOf(c.Line)))
				.Select(c => (c.Line, Reason: WhyWritten(c.Type, c.Member)))
				.Where(c => c.Reason != null)
				.Select(c => $"{c.Line} ({c.Reason})")
				.ToList();
			Assert.True(offenders.Count == 0, "written for base games too: " + string.Join(", ", offenders));
		}

		private static string ClassOf(string line) => line[..line.LastIndexOf('.')];

		/// <summary>Null when the member is left out of a base game's document, otherwise why it is not.</summary>
		private static string WhyWritten(Type type, StoredFormatGraphTests.StoredMember member)
		{
			switch (member.Attribute<JsonIgnoreAttribute>()?.Condition)
			{
				case JsonIgnoreCondition.WhenWritingNull:
					return !member.Type.IsValueType || Nullable.GetUnderlyingType(member.Type) != null
						? null
						: "WhenWritingNull on a type that cannot be null, so it is always written";
				case JsonIgnoreCondition.WhenWritingDefault:
					if (type.IsAbstract || type.GetConstructor(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, Type.EmptyTypes) == null)
					{
						return "its class has no parameterless constructor, so its initializer cannot be checked";
					}
					var fresh = Activator.CreateInstance(type, nonPublic: true);
					var value = member.Member is PropertyInfo property ? property.GetValue(fresh) : ((FieldInfo)member.Member).GetValue(fresh);
					var empty = member.Type.IsValueType ? Activator.CreateInstance(member.Type) : null;
					return Equals(value, empty)
						? null
						: "its initializer is not the type's default, so a stored 0/false would read back as the initializer";
				default:
					return "written for every game, so for base games too";
			}
		}

		[Fact]
		public void NoBaselineMemberIsGone()
		{
			var current = CurrentMembers().Select(c => c.Line).ToHashSet();
			var gone = Baseline().Where(line => !current.Contains(line)).ToList();
			Assert.True(gone.Count == 0, "no longer stored: " + string.Join(", ", gone));
		}

		[Fact]
		public async Task ABaseGameWritesOnlyBaselineMembers()
		{
			var store = new SoloStore();
			var game = await store.Manager.CreateGame(SoloStore.Solo(null, AutomaDifficulty.Automa, RaceSelectionMode.Random), SoloStore.PersonId);
			var names = Baseline().Select(line => line[(line.LastIndexOf('.') + 1)..]).ToHashSet();

			var unknown = new SortedSet<string>(StringComparer.Ordinal);
			Keys(JsonNode.Parse(store.StoredJson(game.Id)), unknown);
			unknown.RemoveWhere(key => key == "$type" || names.Contains(key));

			Assert.True(unknown.Count == 0, "keys a base game writes that the baseline does not know: " + string.Join(", ", unknown));
		}

		private static void Keys(JsonNode node, ISet<string> keys)
		{
			switch (node)
			{
				case JsonObject o:
					foreach (var p in o)
					{
						keys.Add(p.Key);
						Keys(p.Value, keys);
					}
					break;
				case JsonArray a:
					foreach (var e in a)
					{
						Keys(e, keys);
					}
					break;
			}
		}

		private static List<(string Line, Type Type, StoredFormatGraphTests.StoredMember Member)> CurrentMembers()
		{
			return StoredFormatGraphTests.StoredTypes.All
				.SelectMany(type => StoredFormatGraphTests.StoredTypes.Members(type)
					.Where(m => m.Attribute<JsonIgnoreAttribute>()?.Condition != JsonIgnoreCondition.Always)
					.Select(m => ($"{type.FullName}.{m.Name}", type, m)))
				.GroupBy(c => c.Item1)
				.Select(g => g.First())
				.OrderBy(c => c.Item1, StringComparer.Ordinal)
				.ToList();
		}

		// The source file, not the copy in the output directory
		private static string SourcePath([CallerFilePath] string source = "") => Path.Combine(Path.GetDirectoryName(source)!, BaselineFile);

		private static string[] Baseline() => File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "DataAccess", BaselineFile));
	}
}
