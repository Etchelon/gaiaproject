using Endpoint.Test.Fakes;
using GaiaProject.Core.DataAccess.Abstractions;
using GaiaProject.Engine.DataAccess.Abstractions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Endpoint.Test
{
	/// <summary>
	/// The real API in memory, for one recording; the server under test is the assembly of <typeparamref name="TMarker"/>: storage and sign-in are replaced, the recorder is off, and Supabase's
	/// address is a dead port, so nothing reaches the network. Routing, controllers, mapping and JSON are the real ones.
	/// </summary>
	public class ReplayApplication<TMarker> : WebApplicationFactory<TMarker> where TMarker : class
	{
		private readonly InMemoryGameData _gameData;
		private readonly InMemoryUserData _userData;

		public ReplayApplication(InMemoryGameData gameData, InMemoryUserData userData)
		{
			_gameData = gameData;
			_userData = userData;
		}

		protected override void ConfigureWebHost(IWebHostBuilder builder)
		{
			builder.UseEnvironment("Development");
			// Program.cs reads these before Build(); UseSetting is the way to reach it that early
			builder.UseSetting("Recording:Directory", "");
			builder.UseSetting("Database:ProjectUrl", "http://127.0.0.1:9");
			builder.UseSetting("Database:SecretKey", "replay-test");
			builder.ConfigureTestServices(services =>
			{
				services.RemoveAll<IProvideGameData>();
				services.AddSingleton<IProvideGameData>(_gameData);
				services.RemoveAll<IProvideUserData>();
				services.AddSingleton<IProvideUserData>(_userData);
				services
					.AddAuthentication(TestAuthHandler.SchemeName)
					.AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, null);
			});
		}
	}
}
