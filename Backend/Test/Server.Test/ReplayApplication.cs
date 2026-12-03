using Server.Test.Fakes;
using GaiaProject.Core.DataAccess.Abstractions;
using GaiaProject.Engine.DataAccess.Abstractions;
using GaiaProject.Server;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Server.Test
{
	/// <summary>
	/// The real API (Backend/Server, found through ServerAssembly) in memory: storage and sign-in are replaced, the recorder
	/// is off, and Supabase's address is a dead port, so nothing reaches the network. Routing, endpoints, views and JSON
	/// are the real ones.
	/// </summary>
	public class ReplayApplication : WebApplicationFactory<ServerAssembly>
	{
		private readonly InMemoryGameData _gameData;
		private readonly InMemoryUserData _userData;
		private readonly string _environment;

		/// <param name="environment">Outside Development the setting the Development file would hold is given here instead.</param>
		public ReplayApplication(InMemoryGameData gameData, InMemoryUserData userData, string environment = "Development")
		{
			_environment = environment;
			_gameData = gameData;
			_userData = userData;
		}

		protected override void ConfigureWebHost(IWebHostBuilder builder)
		{
			builder.UseEnvironment(_environment);
			if (_environment != "Development")
			{
				// appsettings.Development.json holds it and is read in Development only
				builder.UseSetting("App:AllowedOrigins", "https://a.example");
			}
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
