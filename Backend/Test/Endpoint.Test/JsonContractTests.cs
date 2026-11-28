using Xunit;

namespace Endpoint.Test
{
	public class JsonContractTests
	{
		private static string? Difference(string expected, string actual)
		{
			return JsonContract.FirstDifference(JsonContract.Parse(expected), JsonContract.Parse(actual));
		}

		private static string? Strict(string expected, string actual)
		{
			return JsonContract.FirstDifference(JsonContract.Parse(expected), JsonContract.Parse(actual), strict: true);
		}

		[Fact]
		public void EqualIgnoringPropertyOrder_ReturnsNull()
		{
			Assert.Null(Difference(
				"""{ "a": 1, "b": { "c": [1, 2], "d": "x" } }""",
				"""{ "b": { "d": "x", "c": [1, 2] }, "a": 1 }"""));
		}

		[Fact]
		public void DifferentNumber_NamesThePathAndBothValues()
		{
			Assert.Equal("players[1].state.resources.ores: expected 4, actual 5", Difference(
				"""{ "players": [{ "state": { "resources": { "ores": 4 } } }, { "state": { "resources": { "ores": 4 } } }] }""",
				"""{ "players": [{ "state": { "resources": { "ores": 4 } } }, { "state": { "resources": { "ores": 5 } } }] }"""));
		}

		[Fact]
		public void ArrayOrderMatters()
		{
			Assert.Equal("items[0]: expected 1, actual 2", Difference("""{ "items": [1, 2] }""", """{ "items": [2, 1] }"""));
		}

		[Fact]
		public void MissingProperty_IsADifference()
		{
			Assert.Equal("a.b: expected 2, actual (missing)", Difference("""{ "a": { "b": 2, "c": 3 } }""", """{ "a": { "c": 3 } }"""));
			Assert.Equal("a.b: expected (missing), actual 2", Difference("""{ "a": { "c": 3 } }""", """{ "a": { "b": 2, "c": 3 } }"""));
		}

		[Fact]
		public void TypeAnnotationsAreIgnored()
		{
			Assert.Null(Difference(
				"""{ "$type": "A, X", "a": { "$type": "B, X", "b": [{ "$type": "C, X", "c": 1 }] } }""",
				"""{ "a": { "$type": "D, Y", "b": [{ "c": 1 }] } }"""));
		}

		[Fact]
		public void LogTimestampsAndEndedAreIgnored()
		{
			Assert.Null(Difference(
				"""{ "ended": "2026-11-27T10:00:00Z", "gameLogs": [{ "timestamp": "2026-11-27T10:00:00Z", "message": "m", "subLogs": [{ "timestamp": "2026-11-27T10:00:00Z", "message": "s" }] }] }""",
				"""{ "ended": "2026-11-28T09:30:00Z", "gameLogs": [{ "timestamp": "2026-11-28T09:30:00Z", "message": "m", "subLogs": [{ "timestamp": "2026-11-28T09:30:01Z", "message": "s" }] }] }"""));
		}

		[Fact]
		public void Strict_ComparesLogTimestampsAndEnded()
		{
			Assert.Equal("ended: expected \"2026-11-27T10:00:00+00:00\", actual \"2026-11-28T09:30:00+00:00\"", Strict(
				"""{ "ended": "2026-11-27T10:00:00Z" }""",
				"""{ "ended": "2026-11-28T09:30:00Z" }"""));
			Assert.Equal("gameLogs[0].timestamp: expected \"2026-11-27T10:00:00+00:00\", actual \"2026-11-27T10:00:01+00:00\"", Strict(
				"""{ "gameLogs": [{ "timestamp": "2026-11-27T10:00:00Z", "subLogs": [] }] }""",
				"""{ "gameLogs": [{ "timestamp": "2026-11-27T10:00:01Z", "subLogs": [] }] }"""));
			Assert.Equal("gameLogs[0].subLogs[0].timestamp: expected \"2026-11-27T10:00:00+00:00\", actual \"2026-11-27T10:00:01+00:00\"", Strict(
				"""{ "gameLogs": [{ "subLogs": [{ "timestamp": "2026-11-27T10:00:00Z" }] }] }""",
				"""{ "gameLogs": [{ "subLogs": [{ "timestamp": "2026-11-27T10:00:01Z" }] }] }"""));
			Assert.Null(Strict("""{ "ended": "2026-11-27T10:00:00Z" }""", """{ "ended": "2026-11-27T11:00:00+01:00" }"""));
		}

		[Fact]
		public void Strict_StillIgnoresTypeAnnotations()
		{
			Assert.Null(Strict(
				"""{ "$type": "A, X", "a": { "$type": "B, X", "b": [{ "$type": "C, X", "c": 1 }] } }""",
				"""{ "a": { "$type": "D, Y", "b": [{ "c": 1 }] } }"""));
		}

		[Fact]
		public void EndedNullAgainstEndedSet_IsADifference()
		{
			Assert.NotNull(Difference("""{ "ended": null }""", """{ "ended": "2026-11-28T09:30:00Z" }"""));
			Assert.NotNull(Difference("""{ "ended": "2026-11-28T09:30:00Z" }""", """{ "ended": null }"""));
		}

		[Fact]
		public void EndedMissingAgainstEndedPresent_IsADifference()
		{
			Assert.NotNull(Difference("""{ "a": 1 }""", """{ "a": 1, "ended": "2026-11-28T09:30:00Z" }"""));
			Assert.NotNull(Difference("""{ "a": 1, "ended": null }""", """{ "a": 1 }"""));
		}

		[Fact]
		public void TwoDifferentEndedInstants_AreEqual()
		{
			Assert.Null(Difference("""{ "ended": "2026-11-27T10:00:00Z" }""", """{ "ended": "2026-11-28T09:30:00Z" }"""));
		}

		[Fact]
		public void ATimestampOutsideTheLogsIsCompared()
		{
			Assert.Equal("""created: expected "2026-11-27T10:00:00+00:00", actual "2026-11-27T10:00:01+00:00" """.TrimEnd(), Difference(
				"""{ "created": "2026-11-27T10:00:00Z" }""",
				"""{ "created": "2026-11-27T10:00:01Z" }"""));
		}

		[Fact]
		public void TheSameInstantWithAnotherOffsetIsEqual()
		{
			Assert.Null(Difference("""{ "created": "2026-11-27T10:00:00Z" }""", """{ "created": "2026-11-27T11:00:00+01:00" }"""));
		}
	}
}
