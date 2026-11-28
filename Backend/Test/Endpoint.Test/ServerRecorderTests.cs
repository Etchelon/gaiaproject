using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GaiaProject.Server;
using GaiaProject.Server.Recording;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Endpoint.Test
{
	/// <summary>The new server's recorder is off in the test host: no recorder, and a replay writes nothing.</summary>
	public class ServerRecorderTests
	{
		[Fact]
		public async Task TheRecorderIsOffInTheTestHost()
		{
			var recording = Recording.Load(Recording.Names().First());
			using var app = ReplayTestsBase<ServerAssembly>.Host(recording);

			Assert.Null(app.Services.GetService<GameRecorder>());

			// Where the recorder writes in development: Recording:Directory of appsettings.Development.json, from the content root
			var contentRoot = app.Services.GetRequiredService<IWebHostEnvironment>().ContentRootPath;
			var file = new FileInfo(Path.Combine(Path.GetFullPath("../../.recordings", contentRoot), recording.GameId + ".jsonl"));
			var before = file.Exists ? file.Length : -1;
			await ReplayTestsBase<ServerAssembly>.Replay(recording, app);
			file.Refresh();
			Assert.Equal(before, file.Exists ? file.Length : -1);
		}
	}
}
