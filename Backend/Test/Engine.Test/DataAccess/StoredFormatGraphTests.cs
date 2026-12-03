using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Decisions;
using Xunit;

namespace Engine.Test.DataAccess
{
	/// <summary>
	/// Every class a game document stores, reached by reflection from the two stored roots, goes through
	/// the serializer: what the recordings never contain is covered here.
	/// </summary>
	public class StoredFormatGraphTests
	{
		[Fact]
		public void AFullGraphRoundTrips()
		{
			// A single-valued polymorphic member (a player's pending decision) takes one subclass per graph
			var variants = 1;
			for (var variant = 0; variant < variants; variant++)
			{
				var builder = new GraphBuilder(variant);
				var game = builder.Root<GaiaProjectGame>();
				var initialState = builder.Root<InitialGaiaProjectGameState>();
				StoredFormat.AssertRoundTrips(game, $"full game, variant {variant}");
				StoredFormat.AssertRoundTrips(initialState, $"full initial state, variant {variant}");
				// No member of a full graph is null, so even the first generation is stored unchanged
				Assert.Equal(GameDocumentSerializer.ToJson(game), GameDocumentSerializer.ToJson(GameDocumentSerializer.FromJson<GaiaProjectGame>(GameDocumentSerializer.ToJson(game))));
				Assert.Equal(GameDocumentSerializer.ToJson(initialState), GameDocumentSerializer.ToJson(GameDocumentSerializer.FromJson<InitialGaiaProjectGameState>(GameDocumentSerializer.ToJson(initialState))));
				variants = builder.Variants;
			}
		}

		[Fact]
		public void AnEmptyGraphRoundTrips()
		{
			// One graph per stored class: that class's nullable members are null and its bools false, the rest is full
			foreach (var emptied in StoredTypes.All.Where(t => !t.IsAbstract))
			{
				var gameBuilder = new GraphBuilder(0, emptied);
				var game = gameBuilder.Root<GaiaProjectGame>();
				if (gameBuilder.EmptiedBuilt)
				{
					StoredFormat.AssertRoundTrips(game, $"game with an empty {emptied.Name}");
				}
				var stateBuilder = new GraphBuilder(0, emptied);
				var state = stateBuilder.Root<InitialGaiaProjectGameState>();
				if (stateBuilder.EmptiedBuilt)
				{
					StoredFormat.AssertRoundTrips(state, $"initial state with an empty {emptied.Name}");
				}
				Assert.True(gameBuilder.EmptiedBuilt || stateBuilder.EmptiedBuilt, $"{emptied.Name} was never built");
			}
		}

		[Fact]
		public void AnEndedGamesActionsComeBackEmpty()
		{
			var game = new GaiaProjectGame { Id = GameIds.New(), Actions = null };

			var json = GameDocumentSerializer.ToJson(game);

			Assert.False(JsonNode.Parse(json).AsObject().ContainsKey(nameof(GaiaProjectGame.Actions)));
			var back = GameDocumentSerializer.FromJson<GaiaProjectGame>(json);
			Assert.NotNull(back.Actions);
			Assert.Empty(back.Actions);
		}

		[Theory]
		[InlineData(DateTimeKind.Local)]
		[InlineData(DateTimeKind.Unspecified)]
		public void ADateComesBackAsUtcMilliseconds(DateTimeKind kind)
		{
			// 30.6501234 seconds: sub-millisecond ticks
			var date = new DateTime(2026, 11, 28, 10, 20, 30, kind).AddTicks(6_501_234);
			var game = new GaiaProjectGame { Id = GameIds.New(), Created = date, Ended = date };

			var back = GameDocumentSerializer.FromJson<GaiaProjectGame>(GameDocumentSerializer.ToJson(game));

			// UTC, truncated to the millisecond; an unspecified date is read as local time
			var expected = date.ToUniversalTime().AddTicks(-(date.ToUniversalTime().Ticks % TimeSpan.TicksPerMillisecond));
			Assert.Equal(DateTimeKind.Utc, back.Created.Kind);
			Assert.Equal(expected, back.Created);
			Assert.Equal(DateTimeKind.Utc, back.Ended!.Value.Kind);
			Assert.Equal(expected, back.Ended);
		}

		[Theory]
		[InlineData("2026-11-28T10:20:30.650Z")]
		[InlineData("2026-11-28T10:20:30.65Z")]
		[InlineData("2026-11-28T10:20:30.650+00:00")]
		[InlineData("2026-11-28T11:20:30.650+01:00")]
		public void ADateReadsFromAnyIsoForm(string text)
		{
			var game = GameDocumentSerializer.FromJson<GaiaProjectGame>($"{{\"Created\":\"{text}\"}}");

			Assert.Equal(DateTimeKind.Utc, game.Created.Kind);
			Assert.Equal(new DateTime(2026, 11, 28, 10, 20, 30, 650, DateTimeKind.Utc), game.Created);
		}

		[Theory]
		[InlineData("2026-11-28T10:20:30.650")]
		[InlineData("2026-11-28T10:20:30")]
		public void ADateWithoutOffsetReadsAsUtc(string text)
		{
			var game = GameDocumentSerializer.FromJson<GaiaProjectGame>($"{{\"Created\":\"{text}\"}}");

			Assert.Equal(DateTimeKind.Utc, game.Created.Kind);
			Assert.Equal(new DateTime(2026, 11, 28, 10, 20, 30, text.EndsWith(".650") ? 650 : 0, DateTimeKind.Utc), game.Created);
		}

		[Theory]
		[InlineData(DateTimeKind.Unspecified)]
		[InlineData(DateTimeKind.Utc)]
		[InlineData(DateTimeKind.Local)]
		public void TheLargestDateIsStoredAsItself(DateTimeKind kind)
		{
			var game = new GaiaProjectGame { Created = DateTime.SpecifyKind(DateTime.MaxValue, kind) };

			var json = GameDocumentSerializer.ToJson(game);

			Assert.Equal("9999-12-31T23:59:59.999Z", (string)JsonNode.Parse(json)[nameof(GaiaProjectGame.Created)]);
		}

		[Fact]
		public void PendingDecisionPlayerIdIsStored()
		{
			var action = new ColonizePlanetAction { Id = 1, PlayerId = "player-1" };
			PendingDecision decision = ChargePowerDecision.FromBuildOrUpgrade(action, 2);

			var json = GameDocumentSerializer.ToJson(decision);

			Assert.Equal("player-1", (string)JsonNode.Parse(json)[nameof(PendingDecision.PlayerId)]);
			Assert.Equal("player-1", GameDocumentSerializer.FromJson<PendingDecision>(json).PlayerId);
		}

		[Fact]
		public void NoComputedMemberIsWritten()
		{
			var failures = new List<string>();
			foreach (var type in StoredTypes.All.Where(t => !t.IsAbstract))
			{
				string json;
				try
				{
					// Written as its own type: no discriminator
					json = (string)typeof(GameDocumentSerializer).GetMethod(nameof(GameDocumentSerializer.ToJson))!
						.MakeGenericMethod(type)
						.Invoke(null, new[] { new GraphBuilder(0).Build(type) });
				}
				catch (TargetInvocationException e)
				{
					failures.Add($"{type.Name} cannot be written: {e.InnerException!.Message}");
					continue;
				}
				var written = JsonNode.Parse(json).AsObject().Select(p => p.Key).ToHashSet();
				var stored = StoredTypes.Members(type)
					.Where(m => m.Attribute<JsonIgnoreAttribute>()?.Condition != JsonIgnoreCondition.Always)
					.Select(m => m.Name)
					.ToHashSet();
				var computed = written.Except(stored).ToList();
				var lost = stored.Except(written).ToList();
				if (computed.Count > 0 || lost.Count > 0)
				{
					failures.Add($"{type.Name} writes [{string.Join(", ", computed)}] that it does not store and misses [{string.Join(", ", lost)}]");
				}
			}
			Assert.True(failures.Count == 0, string.Join("\n", failures));
		}

		/// <summary>
		/// The members a stored class keeps: properties with a setter of any visibility, and public fields
		/// </summary>
		internal sealed record StoredMember(MemberInfo Member, Type Type, Action<object, object> Set)
		{
			public string Name => Member.Name;
			public T Attribute<T>() where T : Attribute => Member.GetCustomAttribute<T>();
		}

		internal static class StoredTypes
		{
			private static readonly Type[] Roots = { typeof(GaiaProjectGame), typeof(InitialGaiaProjectGameState) };

			/// <summary>
			/// Every class reachable from the two roots, the concrete subclasses of abstract ones included
			/// </summary>
			public static readonly IReadOnlyList<Type> All = Reach();

			public static IEnumerable<StoredMember> Members(Type type)
			{
				const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance;
				foreach (var property in type.GetProperties(flags).Where(p => p.GetIndexParameters().Length == 0))
				{
					// A private setter declared on a base class is only visible from the declaring type
					var setter = property.DeclaringType!.GetProperty(property.Name, flags)!.SetMethod;
					if (setter != null)
					{
						yield return new StoredMember(property, property.PropertyType, (o, v) => setter.Invoke(o, new[] { v }));
					}
				}
				foreach (var field in type.GetFields(flags).Where(f => !f.IsInitOnly))
				{
					yield return new StoredMember(field, field.FieldType, field.SetValue);
				}
			}

			public static IReadOnlyList<Type> ConcreteSubclasses(Type type)
			{
				// NullAction is concrete but not a stored type
				return type.Assembly.GetTypes()
					.Where(t => !t.IsAbstract && type.IsAssignableFrom(t) && t != typeof(NullAction))
					.OrderBy(t => t.Name, StringComparer.Ordinal)
					.ToList();
			}

			public static Type ElementType(Type type)
			{
				if (type.IsArray)
				{
					return type.GetElementType();
				}
				return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>)
					? type.GetGenericArguments()[0]
					: null;
			}

			/// <summary>
			/// The class a member leads to, if any
			/// </summary>
			public static Type ClassOf(Type type)
			{
				var inner = ElementType(type) ?? type;
				return inner.IsClass && inner != typeof(string) ? inner : null;
			}

			private static List<Type> Reach()
			{
				var reached = new List<Type>();
				var queue = new Queue<Type>(Roots);
				while (queue.Count > 0)
				{
					var type = queue.Dequeue();
					if (reached.Contains(type))
					{
						continue;
					}
					reached.Add(type);
					var next = type.IsAbstract
						? ConcreteSubclasses(type)
						: Members(type).Select(m => ClassOf(m.Type)).Where(t => t != null);
					foreach (var t in next)
					{
						queue.Enqueue(t);
					}
				}
				return reached;
			}
		}

		/// <summary>
		/// Builds a stored class with every member set to a non-default value and every list non-empty;
		/// a list of an abstract class holds one instance of each concrete subclass. A class is built inside
		/// itself only once (a log has sub-logs, which have none).
		/// </summary>
		private sealed class GraphBuilder
		{
			private readonly int _variant;
			private readonly Type _emptied;
			private readonly List<Type> _path = new List<Type>();
			private int _counter;

			public GraphBuilder(int variant, Type emptied = null)
			{
				_variant = variant;
				_emptied = emptied;
			}

			/// <summary>
			/// How many graphs it takes for each subclass to fill each single-valued polymorphic member
			/// </summary>
			public int Variants { get; private set; } = 1;

			public bool EmptiedBuilt { get; private set; }

			public T Root<T>()
			{
				var root = Build(typeof(T));
				if (typeof(T) != _emptied)
				{
					// A root stored in the database has an id of the kind GameIds.New makes
					typeof(T).GetProperty("Id")!.SetValue(root, GameIds.New());
				}
				return (T)root;
			}

			public object Build(Type type)
			{
				var instance = Activator.CreateInstance(type, nonPublic: true);
				var empty = type == _emptied;
				EmptiedBuilt |= empty;
				_path.Add(type);
				foreach (var member in StoredTypes.Members(type))
				{
					var canBeNull = !member.Type.IsValueType || Nullable.GetUnderlyingType(member.Type) != null;
					if (empty)
					{
						if (member.Type == typeof(bool))
						{
							member.Set(instance, false);
						}
						else if (canBeNull)
						{
							member.Set(instance, null);
						}
						continue;
					}
					var leadsTo = StoredTypes.ClassOf(member.Type);
					if (leadsTo != null && _path.Count(t => leadsTo.IsAssignableFrom(t)) >= 2)
					{
						member.Set(instance, null);
						continue;
					}
					member.Set(instance, Value(member.Type));
				}
				_path.RemoveAt(_path.Count - 1);
				return instance;
			}

			private object Value(Type type)
			{
				type = Nullable.GetUnderlyingType(type) ?? type;
				if (type == typeof(string))
				{
					return $"text{++_counter}";
				}
				if (type == typeof(bool))
				{
					return true;
				}
				if (type == typeof(int) || type == typeof(short) || type == typeof(long))
				{
					return Convert.ChangeType(++_counter, type, CultureInfo.InvariantCulture);
				}
				if (type == typeof(DateTime))
				{
					// Local time with sub-millisecond ticks: the format keeps UTC milliseconds
					return new DateTime(2026, 11, 28, 10, 20, 30, DateTimeKind.Local).AddTicks(++_counter * 6_501_234L);
				}
				if (type.IsEnum)
				{
					var values = Enum.GetValues(type).Cast<object>().Where(v => Convert.ToInt64(v, CultureInfo.InvariantCulture) != 0).ToList();
					return values[++_counter % values.Count];
				}
				var elementType = StoredTypes.ElementType(type);
				if (elementType != null)
				{
					var elements = elementType.IsAbstract
						? StoredTypes.ConcreteSubclasses(elementType).Select(Build).ToList()
						: new List<object> { Value(elementType) };
					if (type.IsArray)
					{
						var array = Array.CreateInstance(elementType, elements.Count);
						for (var i = 0; i < elements.Count; i++)
						{
							array.SetValue(elements[i], i);
						}
						return array;
					}
					var list = (IList)Activator.CreateInstance(type);
					elements.ForEach(e => list.Add(e));
					return list;
				}
				if (type.IsAbstract)
				{
					var subclasses = StoredTypes.ConcreteSubclasses(type);
					Variants = Math.Max(Variants, subclasses.Count);
					return Build(subclasses.Contains(_emptied) ? _emptied : subclasses[_variant % subclasses.Count]);
				}
				if (type.IsClass)
				{
					return Build(type);
				}
				throw new NotSupportedException($"The graph builder has no value for {type}");
			}
		}
	}
}
