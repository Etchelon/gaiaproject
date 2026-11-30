using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit;

namespace Rules.Test.Guard
{
	/// <summary>
	/// Finds the rule tests by reflection over [Trait("Rule", id)] on test methods, and checks them against the checklist.
	/// </summary>
	public static class TraitScan
	{
		public static IReadOnlyList<(string TestName, string RuleId, bool KnownBug)> RuleTests(IEnumerable<Type> types)
		{
			var found = new List<(string, string, bool)>();
			foreach (var method in TestMethods(types))
			{
				var traits = Traits(method.GetCustomAttributesData()).ToList();
				var knownBug = traits.Any(t => t.Name == "Status" && t.Value == "KnownBug");
				foreach (var trait in traits.Where(t => t.Name == "Rule"))
				{
					found.Add(($"{method.DeclaringType!.Name}.{method.Name}", trait.Value, knownBug));
				}
			}
			return found;
		}

		/// <summary>A Rule trait on a class is not seen by the scan of methods: report it instead of ignoring it.</summary>
		public static IReadOnlyList<string> ClassTraitErrors(IEnumerable<Type> types) =>
			types
				.Where(t => Traits(t.GetCustomAttributesData()).Any(tr => tr.Name == "Rule"))
				.Select(t => $"{t.Name} has a Rule trait on the class: put Rule traits on test methods")
				.ToList();

		/// <summary>
		/// A test method with neither a Rule trait nor a Kind trait (on the method or its class) is tied to no checklist row
		/// and is not a helper or guard test either: report it, so a rule test cannot forget its row.
		/// </summary>
		public static IReadOnlyList<string> UntaggedTests(IEnumerable<Type> types) =>
			TestMethods(types)
				.Where(m => !Traits(m.GetCustomAttributesData()).Any(t => t.Name is "Rule" or "Kind")
					&& !Traits(m.DeclaringType!.GetCustomAttributesData()).Any(t => t.Name == "Kind"))
				.Select(m => $"{m.DeclaringType!.Name}.{m.Name} has neither a Rule nor a Kind trait")
				.ToList();

		public static IReadOnlyList<string> Mismatches(
			IReadOnlyList<ChecklistRow> rows,
			IReadOnlyList<(string TestName, string RuleId, bool KnownBug)> tests)
		{
			var problems = new List<string>();
			var byId = rows.ToDictionary(r => r.Id);

			foreach (var test in tests.Where(t => !byId.ContainsKey(t.RuleId)))
			{
				problems.Add($"{test.TestName} names {test.RuleId}, which has no row in CHECKLIST.md");
			}

			foreach (var row in rows)
			{
				var own = tests.Where(t => t.RuleId == row.Id).ToList();
				switch (row.Status)
				{
					case "tested" when own.Count == 0:
						problems.Add($"{row.Id} is tested but no test carries its Rule trait");
						break;
					case "tested":
						problems.AddRange(own.Where(t => t.KnownBug).Select(t =>
							$"{t.TestName} has Status=KnownBug but {row.Id} is tested, not known-bug"));
						break;
					case "known-bug" when !own.Any(t => t.KnownBug):
						problems.Add($"{row.Id} is known-bug but no test of it has Status=KnownBug");
						break;
					case "not-implemented" when own.Count > 0:
						problems.AddRange(own.Select(t =>
							$"{t.TestName} tests {row.Id}, which is not-implemented and must have no test"));
						break;
				}
			}
			return problems;
		}

		private static IEnumerable<MethodInfo> TestMethods(IEnumerable<Type> types) =>
			types.SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
				.Where(m => m.GetCustomAttributesData().Any(a => typeof(FactAttribute).IsAssignableFrom(a.AttributeType)));

		private static IEnumerable<(string Name, string Value)> Traits(IEnumerable<CustomAttributeData> attributes) =>
			attributes
				.Where(a => a.AttributeType == typeof(TraitAttribute) && a.ConstructorArguments.Count == 2)
				.Select(a => ((string)a.ConstructorArguments[0].Value!, (string)a.ConstructorArguments[1].Value!));
	}
}
