using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Catalog;
using Xunit;

namespace Rules.Test.Guard
{
	/// <summary>Keeps every listing of a component enum in GameCatalog, so an expansion's members cannot leak into a base game.</summary>
	public class CatalogGuardTests
	{
		private enum Sample
		{
			Plain,
			[ComponentSet(ComponentSet.BaseOnly)] OnlyBase,
			[ComponentSet(ComponentSet.LostFleet)] Fleet,
			[ComponentSet(ComponentSet.LostFleetShips)] Ships,
		}

		private const string ComponentEnums =
			"(Race|RoundScoringTileType|FinalScoringTileType|StandardTechnologyTileType|AdvancedTechnologyTileType|RoundBoosterType|FederationTokenType|PowerActionType|QicActionType|ArtifactType)";

		// Enum.GetValues/GetNames/GetValuesAsUnderlyingType, generic or with typeof, and typeof(X).GetEnumValues/GetEnumNames;
		// whitespace may hold line breaks, so the pattern runs on the whole file
		private static readonly Regex ComponentEnumListing = new(
			@"\bEnum\s*\.\s*(GetValues|GetNames|GetValuesAsUnderlyingType)\s*(<\s*|\(\s*typeof\s*\(\s*)(\w+\.)*" + ComponentEnums + @"\b"
			+ @"|\btypeof\s*\(\s*(\w+\.)*" + ComponentEnums + @"\s*\)\s*\.\s*GetEnum(Values|Names)\b");

		/// <summary>The 1-based lines of a source text where a component enum is listed; a call may span lines.</summary>
		private static IEnumerable<int> Listings(string source)
		{
			return ComponentEnumListing.Matches(source).Select(m => 1 + source.AsSpan(0, m.Index).Count('\n'));
		}

		[Fact]
		[Trait("Kind", "Guard")]
		public void TheCatalogSortsMembersIntoTheirSets()
		{
			Assert.Equal(new[] { Sample.Plain, Sample.OnlyBase }, GameCatalog.InPlay<Sample>(Expansion.None));
			Assert.Equal(new[] { Sample.Plain, Sample.Fleet }, GameCatalog.InPlay<Sample>(Expansion.LostFleet));
			Assert.False(GameCatalog.IsInPlay(Expansion.None, Sample.Fleet));
			Assert.False(GameCatalog.IsInPlay(Expansion.LostFleet, Sample.OnlyBase));
			Assert.False(GameCatalog.IsInPlay(Expansion.LostFleet, Sample.Ships));
			Assert.True(GameCatalog.IsInPlay(Expansion.LostFleet, Sample.Fleet));
			Assert.False(GameCatalog.IsInPlay(Expansion.None, (Sample)99));
		}

		[Fact]
		[Trait("Kind", "Guard")]
		public void NoComponentEnumIsListedOutsideTheCatalog()
		{
			var root = RepositoryRoot();
			var found = new List<string>();
			foreach (var folder in new[] { Path.Combine(root, "Backend", "Libraries", "Engine"), Path.Combine(root, "Backend", "Server") })
			{
				foreach (var path in Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories))
				{
					var relative = Path.GetRelativePath(root, path).Replace(Path.DirectorySeparatorChar, '/');
					if (relative.Contains("/bin/") || relative.Contains("/obj/") || relative.Contains("Logic/Catalog/"))
					{
						continue;
					}
					found.AddRange(Listings(File.ReadAllText(path)).Select(line => $"{relative}:{line}"));
				}
			}

			Assert.True(found.Count == 0, "ask GameCatalog instead of listing the enum: " + string.Join(", ", found));
		}

		[Theory]
		[Trait("Kind", "Guard")]
		[InlineData("Enum.GetValues<Race>()")]
		[InlineData("Enum.GetValues(typeof(RoundBoosterType))")]
		[InlineData("Enum.GetNames<FinalScoringTileType>()")]
		[InlineData("Enum.GetNames(typeof(QicActionType))")]
		[InlineData("Enum.GetValuesAsUnderlyingType<PowerActionType>()")]
		[InlineData("Enum.GetValuesAsUnderlyingType(typeof(FederationTokenType))")]
		[InlineData("typeof(StandardTechnologyTileType).GetEnumValues()")]
		[InlineData("typeof(AdvancedTechnologyTileType).GetEnumNames()")]
		[InlineData("Enum.GetValues<ArtifactType>()")]
		[InlineData("var all = Enum\n\t\t.GetValues(\n\t\t\ttypeof(RoundScoringTileType));")]
		public void TheGuardFindsEveryWayOfListingAComponentEnum(string source)
		{
			Assert.Equal(new[] { 1 }, Listings(source));
		}

		[Fact]
		[Trait("Kind", "Guard")]
		public void TheGuardLeavesOtherEnumsAndReportsTheLine()
		{
			Assert.Empty(Listings("Enum.GetValues<ResearchTrackType>()"));
			Assert.Equal(new[] { 3 }, Listings("using System;\n\nvar races = Enum.GetNames<Race>();"));
		}

		/// <summary>The folder that holds Backend/Backend.sln, found up from the build output.</summary>
		internal static string RepositoryRoot()
		{
			var folder = new DirectoryInfo(AppContext.BaseDirectory);
			while (folder != null && !File.Exists(Path.Combine(folder.FullName, "Backend", "Backend.sln")))
			{
				folder = folder.Parent;
			}
			return folder?.FullName ?? throw new InvalidOperationException($"no Backend/Backend.sln above {AppContext.BaseDirectory}");
		}
	}
}
