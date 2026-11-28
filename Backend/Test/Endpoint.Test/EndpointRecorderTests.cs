using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GaiaProject.Endpoint.Hubs;
using GaiaProject.Endpoint.Recording;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace Endpoint.Test
{
	/// <summary>The old server's recorder is part of it only: the new one has none.</summary>
	public class EndpointRecorderTests
	{
		[Fact]
		public async Task TheRecorderIsOffInTheTestHost()
		{
			var recording = Recording.Load(Recording.Names().First());
			using var app = ReplayTestsBase<GaiaHub>.Host(recording);

			Assert.Null(app.Services.GetService<GameRecorder>());
			var filters = app.Services.GetRequiredService<IOptions<MvcOptions>>().Value.Filters;
			Assert.DoesNotContain(filters, f => f is TypeFilterAttribute { ImplementationType: var type } && type == typeof(RecordingFilter));

			// Where the recorder writes in development: Recording:Directory of appsettings.Development.json, from the content root
			var contentRoot = app.Services.GetRequiredService<IWebHostEnvironment>().ContentRootPath;
			var file = new FileInfo(Path.Combine(Path.GetFullPath("../../.recordings", contentRoot), recording.GameId + ".jsonl"));
			var before = file.Exists ? file.Length : -1;
			await ReplayTestsBase<GaiaHub>.Replay(recording, app);
			file.Refresh();
			Assert.Equal(before, file.Exists ? file.Length : -1);
		}

	}
}
