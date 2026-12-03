using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using GaiaProject.Engine.DataAccess.Rows;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using Xunit;

namespace Engine.Test.DataAccess
{
	public class ExpansionColumnTests
	{
		[Fact]
		public void ABaseGameIsNone()
		{
			Assert.Equal("none", ExpansionColumn.Of(new GameOptions()));
		}

		[Fact]
		public void ALostFleetGameIsLostFleet()
		{
			Assert.Equal("lost_fleet", ExpansionColumn.Of(new GameOptions { Expansion = Expansion.LostFleet }));
		}

		[Fact]
		public void AGameWithoutOptionsIsNone()
		{
			Assert.Equal("none", ExpansionColumn.Of(null));
		}

		[Fact]
		public void EveryExpansionHasAColumnValue()
		{
			var line = File.ReadAllLines(MigrationPath()).Single(l => l.Contains("check (expansion in"));
			var allowed = Regex.Matches(line, "'([a-z_]+)'").Select(m => m.Groups[1].Value).ToList();

			foreach (var expansion in Enum.GetValues<Expansion>())
			{
				Assert.Contains(ExpansionColumn.Of(new GameOptions { Expansion = expansion }), allowed);
			}
		}

		private static string MigrationPath()
		{
			var folder = new DirectoryInfo(AppContext.BaseDirectory);
			while (folder != null && !File.Exists(Path.Combine(folder.FullName, "Backend", "Backend.sln")))
			{
				folder = folder.Parent;
			}
			var root = folder?.FullName ?? throw new InvalidOperationException($"no Backend/Backend.sln above {AppContext.BaseDirectory}");
			return Directory.EnumerateFiles(Path.Combine(root, "supabase", "migrations"), "*_game_expansion.sql").Single();
		}
	}
}
