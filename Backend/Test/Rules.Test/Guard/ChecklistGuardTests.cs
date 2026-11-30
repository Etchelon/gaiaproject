using System;
using System.IO;
using System.Linq;
using Xunit;

namespace Rules.Test.Guard
{
	/// <summary>Ties CHECKLIST.md and the Rule traits of the test methods together.</summary>
	public class ChecklistGuardTests
	{
		[Fact]
		[Trait("Kind", "Guard")]
		public void ChecklistAndTestsAgree()
		{
			var rows = ChecklistParser.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "CHECKLIST.md")));
			// Public types only: the nested private fixtures of the self-tests are not rule tests
			var types = typeof(ChecklistGuardTests).Assembly.GetTypes().Where(t => t.IsVisible).ToList();

			var problems = TraitScan.ClassTraitErrors(types)
				.Concat(TraitScan.UntaggedTests(types))
				.Concat(TraitScan.Mismatches(rows, TraitScan.RuleTests(types)))
				.ToList();

			Assert.True(problems.Count == 0, string.Join("\n", problems));
		}
	}
}
