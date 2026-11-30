using System;
using System.Linq;
using Xunit;

namespace Rules.Test.Guard
{
	/// <summary>Tests of the checklist guard itself, against in-memory markdown and fixture classes.</summary>
	[Trait("Kind", "Helper")]
	public class ChecklistGuardSelfTests
	{
		[Fact]
		public void ParserReadsRowsUnderEveryHeading()
		{
			var rows = ChecklistParser.Parse(@"# Checklist

## Construction

| Id | Rule | Source | Status |
|----|------|--------|--------|
| ACT-MINE-01 | A mine costs 1 ore | RB p.11 | tested |
| ACT-MINE-02 | Terraforming | RB p.12 | known-bug |

## Gaia

| Id | Rule | Source | Status |
|----|------|--------|--------|
| ACT-GAIA-01 | A gaiaformer | RB p.13 | todo |
");

			Assert.Equal(new[] { "ACT-MINE-01", "ACT-MINE-02", "ACT-GAIA-01" }, rows.Select(r => r.Id));
			Assert.Equal(new[] { "tested", "known-bug", "todo" }, rows.Select(r => r.Status));
			Assert.Equal("RB p.12", rows[1].Source);
		}

		[Fact]
		public void ParserRejectsDuplicateIds()
		{
			var ex = Assert.Throws<FormatException>(() => ChecklistParser.Parse(Table(
				"| ACT-MINE-01 | a | RB p.1 | tested |",
				"| ACT-MINE-01 | b | RB p.2 | todo |")));

			Assert.Contains("ACT-MINE-01", ex.Message);
		}

		[Fact]
		public void ParserRejectsAnUnknownStatus()
		{
			var ex = Assert.Throws<FormatException>(() => ChecklistParser.Parse(Table(
				"| ACT-MINE-01 | a | RB p.1 | done |")));

			Assert.Contains("done", ex.Message);
		}

		[Fact]
		public void ScanIgnoresTraitsOnClasses()
		{
			var types = new[] { typeof(RuleTraitOnClass) };

			Assert.Empty(TraitScan.RuleTests(types));
			var error = Assert.Single(TraitScan.ClassTraitErrors(types));
			Assert.Contains("put Rule traits on test methods", error);
		}

		[Fact]
		public void ScanReadsRuleAndKnownBugTraitsOfTestMethods()
		{
			var tests = TraitScan.RuleTests(new[] { typeof(Fixtures) });

			Assert.Equal(
				new[] { ("Fixtures.Plain", "ACT-MINE-01", false), ("Fixtures.Broken", "ACT-MINE-02", true), ("Fixtures.Themed", "ACT-MINE-03", false) },
				tests.OrderBy(t => t.RuleId).ToArray());
		}

		[Fact]
		public void ScanReportsATestWithNeitherARuleNorAKindTrait()
		{
			var errors = TraitScan.UntaggedTests(new[] { typeof(Fixtures), typeof(KindOnClass), typeof(Untagged) });

			var error = Assert.Single(errors);
			Assert.Equal("Untagged.Bare has neither a Rule nor a Kind trait", error);
		}

		[Fact]
		public void MismatchReportsEveryProblemAtOnce()
		{
			var rows = ChecklistParser.Parse(Table(
				"| ACT-MINE-01 | a | RB p.1 | tested |",
				"| ACT-MINE-02 | b | RB p.1 | known-bug |",
				"| ACT-MINE-03 | c | RB p.1 | tested |",
				"| ACT-GAIA-01 | d | RB p.1 | not-implemented |",
				"| ACT-GAIA-02 | e | RB p.1 | todo |"));
			var tests = new[]
			{
				("T.NoRow", "ACT-FED-01", false),
				("T.NotMarked", "ACT-MINE-02", false),
				("T.MarkedButTested", "ACT-MINE-03", true),
				("T.OnNotImplemented", "ACT-GAIA-01", false),
				("T.OnTodo", "ACT-GAIA-02", false),
			};

			var message = string.Join("\n", TraitScan.Mismatches(rows, tests));

			Assert.Contains("T.NoRow names ACT-FED-01", message);
			Assert.Contains("ACT-MINE-01 is tested but no test", message);
			Assert.Contains("ACT-MINE-02 is known-bug but no test", message);
			Assert.Contains("T.MarkedButTested has Status=KnownBug but ACT-MINE-03", message);
			Assert.Contains("T.OnNotImplemented tests ACT-GAIA-01", message);
			Assert.DoesNotContain("ACT-GAIA-02", message);
			Assert.Equal(5, TraitScan.Mismatches(rows, tests).Count);
		}

		private static string Table(params string[] rows) =>
			"## Chapter\n\n| Id | Rule | Source | Status |\n|---|---|---|---|\n" + string.Join("\n", rows) + "\n";

		// Private on purpose: xunit must not discover these fixtures, and the real guard scans public types only
#pragma warning disable xUnit1000
		[Trait("Rule", "ACT-MINE-01")]
		private class RuleTraitOnClass
		{
			[Fact]
			public void Test() { }
		}

		private class Fixtures
		{
			[Fact]
			[Trait("Rule", "ACT-MINE-01")]
			public void Plain() { }

			[Fact]
			[Trait("Rule", "ACT-MINE-02")]
			[Trait("Status", "KnownBug")]
			public void Broken() { }

			[Theory]
			[InlineData(1)]
			[Trait("Rule", "ACT-MINE-03")]
			[Trait("Kind", "Other")]
			public void Themed(int _) { }

			public void NotATest() { }
		}

		[Trait("Kind", "Helper")]
		private class KindOnClass
		{
			[Fact]
			public void Helper() { }
		}

		private class Untagged
		{
			[Fact]
			[Trait("Status", "KnownBug")]
			public void Bare() { }

			[Fact]
			[Trait("Kind", "Helper")]
			public void Tagged() { }
		}
#pragma warning restore xUnit1000
	}
}
