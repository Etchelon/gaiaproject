using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using GaiaProject.Core.DataAccess.Abstractions;
using GaiaProject.Engine.DataAccess.Abstractions;
using GaiaProject.Server;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Server.Test.Fakes;

namespace Server.Test
{
	/// <summary>
	/// The real API (Backend/Server) in memory as a host runs it: the environment and the settings are the test's, sign-in
	/// is the server's own (no TestAuthHandler), storage is in memory, and every log line is kept in Logs.
	/// </summary>
	public sealed class SettingsApplication : WebApplicationFactory<ServerAssembly>
	{
		public const string SecretKey = "settings-test-secret-key";

		private readonly string _environment;
		private readonly IReadOnlyDictionary<string, string?> _settings;
		private readonly Action<IServiceCollection>? _services;

		public CapturedLogs Logs { get; } = new();

		/// <param name="settings">Given with UseSetting, which Program.cs sees before Build().</param>
		/// <param name="services">Changes the server's services after its own registrations.</param>
		public SettingsApplication(string environment, IReadOnlyDictionary<string, string?> settings, Action<IServiceCollection>? services = null)
		{
			_environment = environment;
			_settings = settings;
			_services = services;
		}

		/// <summary>Settings a host gives in Production, all valid: a test changes or removes some.</summary>
		public static Dictionary<string, string?> Production() => new()
		{
			["Database:ProjectUrl"] = "http://127.0.0.1:9",
			["Database:SecretKey"] = SecretKey,
			["App:AllowedOrigins"] = "https://a.example",
		};

		protected override void ConfigureWebHost(IWebHostBuilder builder)
		{
			builder.UseEnvironment(_environment);
			foreach (var (key, value) in _settings)
			{
				builder.UseSetting(key, value);
			}
			builder.ConfigureLogging(logging => logging.AddProvider(Logs));
			builder.ConfigureTestServices(services =>
			{
				services.RemoveAll<IProvideGameData>();
				services.AddSingleton<IProvideGameData>(new InMemoryGameData());
				services.RemoveAll<IProvideUserData>();
				services.AddSingleton<IProvideUserData>(new InMemoryUserData());
				_services?.Invoke(services);
			});
		}
	}

	/// <summary>A signing key of the test's own: makes ES256 sign-in tokens, and makes the server trust them.</summary>
	public sealed class SigningKey
	{
		public const string UserId = "00000000-0000-4000-8000-00000000a11c";

		private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP256);

		public string Token(string issuer, string audience)
		{
			return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
			{
				Subject = new ClaimsIdentity(new[] { new Claim("sub", UserId) }),
				Issuer = issuer,
				Audience = audience,
				Expires = DateTime.UtcNow.AddMinutes(5),
				SigningCredentials = new SigningCredentials(new ECDsaSecurityKey(_key), SecurityAlgorithms.EcdsaSha256),
			});
		}

		/// <summary>The server checks tokens with this key's public half instead of downloading the project's keys.</summary>
		public void Trust(IServiceCollection services)
		{
			var configuration = new OpenIdConnectConfiguration();
			configuration.SigningKeys.Add(new ECDsaSecurityKey(ECDsa.Create(_key.ExportParameters(false))));
			services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme,
				o => o.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration));
		}
	}

	/// <summary>Answers every download with the same document: stands in for the project's key set.</summary>
	public sealed class FixedDocument : IDocumentRetriever
	{
		private readonly string _json;

		public FixedDocument(string json)
		{
			_json = json;
		}

		public Task<string> GetDocumentAsync(string address, CancellationToken cancel) => Task.FromResult(_json);

		/// <summary>The server's key download gets this document.</summary>
		public static Action<IServiceCollection> Serve(string json) => services =>
		{
			services.RemoveAll<IDocumentRetriever>();
			services.AddSingleton<IDocumentRetriever>(new FixedDocument(json));
		};
	}
}
