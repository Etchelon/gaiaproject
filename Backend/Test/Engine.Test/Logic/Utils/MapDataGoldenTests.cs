using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.Json;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Board.Map;
using Xunit;

namespace Engine.Test.Logic.Utils
{
	/// <summary>
	/// Pins what MapService loads from MapData.json (every map shape, sector and hex position), not a built map:
	/// a built map is shuffled and rotated at random. WRITE_MAP_GOLDEN=1 rewrites the golden file in the source folder.
	/// </summary>
	public class MapDataGoldenTests
	{
		private const string GoldenFileName = "MapDataGolden.json";

		[Fact]
		public void LoadedMapDataMatchesTheGoldenFile()
		{
			var mapService = new MapService(2, MapShape.IntroductoryGame2P);
			var mapData = typeof(MapService)
				.GetField("_mapData", BindingFlags.Instance | BindingFlags.NonPublic)!
				.GetValue(mapService);
			var options = new JsonSerializerOptions { WriteIndented = true, IncludeFields = true, NewLine = "\n" };
			var text = JsonSerializer.Serialize(mapData, options) + "\n";
			var file = Path.Combine(ProjectFolder(), "Logic", "Utils", GoldenFileName);

			if (Environment.GetEnvironmentVariable("WRITE_MAP_GOLDEN") == "1")
			{
				File.WriteAllText(file, text, new UTF8Encoding(false));
				return;
			}
			Assert.True(File.Exists(file), $"{file} is missing: run the test once with WRITE_MAP_GOLDEN=1");
			Assert.Equal(File.ReadAllText(file).Replace("\r\n", "\n"), text);
		}

		/// <summary>The folder of the test project's source, found up from the build output.</summary>
		private static string ProjectFolder()
		{
			var folder = new DirectoryInfo(Path.GetDirectoryName(typeof(MapDataGoldenTests).Assembly.Location)!);
			while (folder != null && folder.GetFiles("*.csproj").Length == 0)
			{
				folder = folder.Parent;
			}
			return folder?.FullName ?? throw new InvalidOperationException("no project folder above the test assembly");
		}
	}
}
