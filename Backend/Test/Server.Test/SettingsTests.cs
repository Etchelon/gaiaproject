using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Threading.Tasks;
using GaiaProject.Engine.DataAccess.Abstractions;
using GaiaProject.Server;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Server.Test.Fakes;
using Xunit;

namespace Server.Test
{
	/// <summary>
	/// The server's settings as a host gives them: what it checks at start (and refuses, naming the setting), the defaults,
	/// the allowed website addresses, the health address, and what its log says.
	/// </summary>
	public class SettingsTests
	{
		private const string UserGames = "api/GaiaProject/UserGames?kind=active";
		private const string KeysMeaning = "no sign-in token can be checked";
		private static readonly Action<IServiceCollection> NoKeys = FixedDocument.Serve("{\"keys\":[]}");

		[Fact]
		public async Task HealthzAnswersOkWithoutAUser()
		{
			using var app = new SettingsApplication("Production", SettingsApplication.Production(), NoKeys);
			using var client = app.CreateClient();

			using var response = await client.GetAsync("healthz");

			Assert.Equal(HttpStatusCode.OK, response.StatusCode);
			Assert.Equal("ok", await response.Content.ReadAsStringAsync());
		}

		[Theory]
		[InlineData("GET")]
		[InlineData("HEAD")]
		public async Task HealthzDbAnswersOkWithoutAUserWhenTheDataCanBeRead(string method)
		{
			using var app = new SettingsApplication("Production", SettingsApplication.Production(), NoKeys);
			using var client = app.CreateClient();

			using var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), "healthz/db"));

			Assert.Equal(HttpStatusCode.OK, response.StatusCode);
			if (method == "GET")
			{
				Assert.Equal("ok", await response.Content.ReadAsStringAsync());
			}
		}

		[Fact]
		public async Task HealthzDbAnswers503AndLogsTheDetailWhenTheDataCannotBeRead()
		{
			using var app = new SettingsApplication("Production", SettingsApplication.Production(), services =>
			{
				NoKeys(services);
				services.RemoveAll<IProvideGameData>();
				services.AddSingleton<IProvideGameData>(new BrokenGameData());
			});
			using var client = app.CreateClient();

			using var response = await client.GetAsync("healthz/db");

			Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
			var body = await response.Content.ReadAsStringAsync();
			Assert.NotEmpty(body);
			Assert.DoesNotContain("database is down", body);
			Assert.Contains(app.Logs.Lines, l => l.Level == LogLevel.Error && l.Text.Contains("database is down"));
		}

		[Fact]
		public async Task HealthzDoesNotTouchTheData()
		{
			using var app = new SettingsApplication("Production", SettingsApplication.Production(), services =>
			{
				NoKeys(services);
				services.RemoveAll<IProvideGameData>();
				services.AddSingleton<IProvideGameData>(new BrokenGameData());
			});
			using var client = app.CreateClient();

			using var response = await client.GetAsync("healthz");

			Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		}

		private sealed class BrokenGameData : InMemoryGameData
		{
			public override Task<long> CountAllGames(bool active) => throw new InvalidOperationException("the database is down");
		}

		[Theory]
		[InlineData("http://127.0.0.1:9/auth/v1", "authenticated", HttpStatusCode.OK)]
		[InlineData("https://other.example/auth/v1", "authenticated", HttpStatusCode.Unauthorized)]
		[InlineData("http://127.0.0.1:9/auth/v1", "another-audience", HttpStatusCode.Unauthorized)]
		public async Task WithoutIssuerAndAudienceTheProjectsAuthAndAuthenticatedAreExpected(string issuer, string audience, HttpStatusCode expected)
		{
			var key = new SigningKey();
			using var app = new SettingsApplication("Production", SettingsApplication.Production(), key.Trust);
			using var client = app.CreateClient();

			using var response = await client.SendAsync(Bearer(key.Token(issuer, audience)));

			Assert.Equal(expected, response.StatusCode);
		}

		[Theory]
		[InlineData("Database:SecretKey", null, "Database:SecretKey", "Database__SecretKey")]
		[InlineData("Database:SecretKey", "", "Database:SecretKey", "Database__SecretKey")]
		[InlineData("Database:ProjectUrl", "", "Database:ProjectUrl", "Database__ProjectUrl")]
		[InlineData("Database:ProjectUrl", "not-a-url", "Database:ProjectUrl", "Database__ProjectUrl")]
		[InlineData("Database:ProjectUrl", "http://example.com", "Database:ProjectUrl", "Database__ProjectUrl")]
		[InlineData("App:AllowedOrigins", null, "App:AllowedOrigins", "App__AllowedOrigins")]
		[InlineData("App:AllowedOrigins", "", "App:AllowedOrigins", "App__AllowedOrigins")]
		[InlineData("App:AllowedOrigins", " , ", "App:AllowedOrigins", "App__AllowedOrigins")]
		[InlineData("App:AllowedOrigins", "https://a.example/path", "App:AllowedOrigins", "App__AllowedOrigins")]
		[InlineData("PORT", "abc", "PORT", "PORT")]
		public void InProductionABadSettingStopsTheStartNamingIt(string setting, string? value, string name, string variable)
		{
			var settings = SettingsApplication.Production();
			if (value == null)
			{
				settings.Remove(setting);
			}
			else
			{
				settings[setting] = value;
			}
			using var app = new SettingsApplication("Production", settings, NoKeys);

			var error = Assert.ThrowsAny<Exception>(() => app.CreateClient()).ToString();

			Assert.Contains(name, error);
			Assert.Contains(variable, error);
		}

		[Theory]
		[InlineData("http://host.docker.internal:54321", "http://host.docker.internal:54321/auth/v1")]
		[InlineData("http://127.0.0.1:54321", "http://127.0.0.1:54321/auth/v1")]
		[InlineData("https://localhost:9/", "https://localhost:9/auth/v1")]
		public async Task InProductionALocalOrHttpsProjectStartsAndIsTheDefaultIssuer(string projectUrl, string issuer)
		{
			var settings = SettingsApplication.Production();
			settings["Database:ProjectUrl"] = projectUrl;
			using var app = new SettingsApplication("Production", settings, NoKeys);
			using var client = app.CreateClient();

			using var response = await client.GetAsync("healthz");

			Assert.Equal(HttpStatusCode.OK, response.StatusCode);
			var options = app.Services.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get(JwtBearerDefaults.AuthenticationScheme);
			Assert.Equal(issuer, options.TokenValidationParameters.ValidIssuer);
			Assert.Equal("authenticated", options.TokenValidationParameters.ValidAudience);
		}

		[Theory]
		[InlineData("https://a.example", true)]
		[InlineData("https://b.example", true)]
		[InlineData("https://c.example", false)]
		[InlineData("http://localhost:3000", false)]
		public async Task InProductionOnlyTheListedOriginsAreAllowed(string origin, bool allowed)
		{
			var settings = SettingsApplication.Production();
			settings["App:AllowedOrigins"] = "https://a.example, https://b.example/";
			using var app = new SettingsApplication("Production", settings, NoKeys);

			Assert.Equal(allowed, await IsAllowed(app, origin));
		}

		[Fact]
		public async Task InProductionARefusedTokenIsLoggedWithItsReason()
		{
			var key = new SigningKey();
			using var app = new SettingsApplication("Production", SettingsApplication.Production(), key.Trust);
			using var client = app.CreateClient();

			using var response = await client.SendAsync(Bearer(key.Token("https://wrong.example/auth/v1", "authenticated")));

			Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
			Assert.Contains(app.Logs.Lines, l => l.Category.StartsWith("Microsoft.AspNetCore.Authentication")
				&& (l.Text.Contains("IDX10205") || l.Text.Contains("Failed to validate the token")));
		}

		[Fact]
		public async Task TheStartIsLoggedWithTheEffectiveSettings()
		{
			var settings = SettingsApplication.Production();
			settings["Authentication:ValidIssuer"] = "http://127.0.0.1:54321/auth/v1";
			settings["Authentication:ValidAudience"] = "test-audience";
			settings["App:AllowedOrigins"] = "https://a.example,https://b.example";
			using var app = new SettingsApplication("Production", settings, NoKeys);
			using var client = app.CreateClient();
			using var response = await client.GetAsync("healthz");

			var parts = new[]
			{
				"http://127.0.0.1:9", "http://127.0.0.1:54321/auth/v1", "test-audience", "http://127.0.0.1:9/auth/v1/.well-known/jwks.json",
				"https://a.example", "https://b.example",
			};
			Assert.Contains(app.Logs.Lines, l => parts.All(l.Text.Contains));
		}

		[Fact]
		public async Task SignInKeysThatCannotBeFetchedAreLoggedOnceAndTheServerKeepsRunning()
		{
			// The project's address is a port nothing answers on
			using var app = new SettingsApplication("Production", SettingsApplication.Production());
			using var client = app.CreateClient();

			await AssertKeysErrorLoggedOnce(app);
			using var response = await client.GetAsync("healthz");
			Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		}

		[Fact]
		public async Task AProjectThatPublishesNoSignInKeyIsLoggedOnce()
		{
			using var app = new SettingsApplication("Production", SettingsApplication.Production(), NoKeys);
			using var client = app.CreateClient();

			await AssertKeysErrorLoggedOnce(app);
		}

		[Fact]
		public async Task HealthzAnswersHead()
		{
			using var app = new SettingsApplication("Production", SettingsApplication.Production(), NoKeys);
			using var client = app.CreateClient();

			using var response = await client.SendAsync(new HttpRequestMessage(HttpMethod.Head, "healthz"));

			Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		}

		[Theory]
		[InlineData("Database:ProjectUrl", "https://x.supabase.co/rest/v1", "Database__ProjectUrl")]
		[InlineData("Database:ProjectUrl", "https://x.supabase.co/rest/v1/", "Database__ProjectUrl")]
		[InlineData("Database:ProjectUrl", "https://x.supabase.co?a=1", "Database__ProjectUrl")]
		[InlineData("Database:ProjectUrl", "https://x.supabase.co#top", "Database__ProjectUrl")]
		[InlineData("Database:ProjectUrl", "https://x.supabase.co//", "Database__ProjectUrl")]
		[InlineData("Database:ProjectUrl", " \t\n", "Database__ProjectUrl")]
		[InlineData("Database:SecretKey", " \n", "Database__SecretKey")]
		[InlineData("App:AllowedOrigins", "\n", "App__AllowedOrigins")]
		[InlineData("PORT", "0", "PORT")]
		[InlineData("PORT", "70000", "PORT")]
		public void InProductionTheseValuesStopTheStartNamingTheSetting(string setting, string value, string variable)
		{
			var settings = SettingsApplication.Production();
			settings[setting] = value;
			using var app = new SettingsApplication("Production", settings, NoKeys);

			var error = Assert.ThrowsAny<Exception>(() => app.CreateClient()).ToString();

			Assert.Contains(setting, error);
			Assert.Contains(variable, error);
		}

		[Theory]
		[InlineData("sb_secret_pasted_in_the_wrong_field")]
		[InlineData("http://secret.example")]
		[InlineData("https://secret.example/rest/v1")]
		public void InProductionABadProjectAddressIsNotEchoed(string value)
		{
			var settings = SettingsApplication.Production();
			settings["Database:ProjectUrl"] = value;
			using var app = new SettingsApplication("Production", settings, NoKeys);

			var error = Assert.ThrowsAny<Exception>(() => app.CreateClient()).ToString();

			Assert.Contains("Database__ProjectUrl", error);
			Assert.DoesNotContain("secret", error);
		}

		[Theory]
		[InlineData(" https://localhost:9/ \n", "https://localhost:9")]
		[InlineData("\thttp://127.0.0.1:54321\n", "http://127.0.0.1:54321")]
		[InlineData("HTTPS://LOCALHOST:9", "https://localhost:9")]
		[InlineData("https://localhost:443/", "https://localhost")]
		public async Task InProductionTheProjectAddressIsTrimmedAndItsSchemeAndHostLowerCased(string projectUrl, string expected)
		{
			var settings = SettingsApplication.Production();
			settings["Database:ProjectUrl"] = projectUrl;
			using var app = new SettingsApplication("Production", settings, NoKeys);
			using var client = app.CreateClient();

			var server = app.Services.GetRequiredService<ServerSettings>();
			Assert.Equal(expected, server.ProjectUrl);
			Assert.Equal($"{expected}/auth/v1/.well-known/jwks.json", server.KeySetUrl);
			var options = app.Services.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get(JwtBearerDefaults.AuthenticationScheme);
			Assert.Equal($"{expected}/auth/v1", options.TokenValidationParameters.ValidIssuer);
		}

		[Fact]
		public void EveryValueIsTrimmed()
		{
			var settings = SettingsApplication.Production();
			settings["Database:SecretKey"] = " settings-test-secret-key\n";
			settings["Authentication:ValidIssuer"] = " http://127.0.0.1:54321/auth/v1\n";
			settings["Authentication:ValidAudience"] = "\tauthenticated \r\n";
			using var app = new SettingsApplication("Production", settings, NoKeys);
			using var client = app.CreateClient();

			var server = app.Services.GetRequiredService<ServerSettings>();
			Assert.Equal("settings-test-secret-key", server.SecretKey);
			Assert.Equal("http://127.0.0.1:54321/auth/v1", server.ValidIssuer);
			Assert.Equal("authenticated", server.ValidAudience);
		}

		[Theory]
		[InlineData(" https://a.example \n", "https://a.example")]
		[InlineData("https://a.example\n, https://b.example\n", "https://b.example")]
		[InlineData("https://Game.Example:443", "https://game.example")]
		[InlineData("http://b.example:80/", "http://b.example")]
		[InlineData("https://b.example:8443", "https://b.example:8443")]
		public async Task InProductionAnOriginIsTrimmedAndWrittenAsABrowserSendsIt(string allowedOrigins, string origin)
		{
			var settings = SettingsApplication.Production();
			settings["App:AllowedOrigins"] = allowedOrigins;
			using var app = new SettingsApplication("Production", settings, NoKeys);

			Assert.True(await IsAllowed(app, origin));
		}

		[Theory]
		[InlineData(null, null)]
		[InlineData("9090", 9090)]
		[InlineData(" 9090\n", 9090)]
		public void InProductionThePortIsPortOrLeftToTheHost(string? port, int? expected)
		{
			var settings = SettingsApplication.Production();
			if (port != null)
			{
				settings["PORT"] = port;
			}
			using var app = new SettingsApplication("Production", settings, NoKeys);
			using var client = app.CreateClient();

			Assert.Equal(expected, app.Services.GetRequiredService<ServerSettings>().Port);
		}

		[Fact]
		public async Task SignInKeysThatCannotBeFetchedAreLoggedWithTheReasonOnOneLine()
		{
			// The project's address is a port nothing answers on
			using var app = new SettingsApplication("Production", SettingsApplication.Production());
			using var client = app.CreateClient();

			var lines = await app.Logs.WaitFor(l => l.Category.EndsWith("SignInKeysCheck"), TimeSpan.FromSeconds(10));

			var line = Assert.Single(lines);
			Assert.Equal(LogLevel.Error, line.Level);
			Assert.Contains("could not be fetched from http://127.0.0.1:9/auth/v1/.well-known/jwks.json", line.Text);
			Assert.Matches("jwks\\.json: [^ ]", line.Text);
			Assert.DoesNotContain("asymmetric", line.Text);
			Assert.DoesNotContain("\n", line.Text);
		}

		[Fact]
		public async Task AProjectThatPublishesNoSigningKeysIsLoggedAsSuch()
		{
			using var app = new SettingsApplication("Production", SettingsApplication.Production(), NoKeys);
			using var client = app.CreateClient();

			var lines = await app.Logs.WaitFor(l => l.Category.EndsWith("SignInKeysCheck"), TimeSpan.FromSeconds(10));

			var line = Assert.Single(lines);
			Assert.Equal(LogLevel.Error, line.Level);
			Assert.Contains("the project publishes no signing keys: it must sign with asymmetric keys", line.Text);
		}

		[Fact]
		public async Task SignInKeysThatLoadAreLoggedWithTheirCount()
		{
			using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
			var point = key.ExportParameters(false).Q;
			var jwks = $"{{\"keys\":[{{\"kty\":\"EC\",\"crv\":\"P-256\",\"alg\":\"ES256\",\"use\":\"sig\",\"kid\":\"k1\",\"x\":\"{Base64UrlEncoder.Encode(point.X)}\",\"y\":\"{Base64UrlEncoder.Encode(point.Y)}\"}}]}}";
			using var app = new SettingsApplication("Production", SettingsApplication.Production(), FixedDocument.Serve(jwks));
			using var client = app.CreateClient();

			var lines = await app.Logs.WaitFor(l => l.Category.EndsWith("SignInKeysCheck"), TimeSpan.FromSeconds(10));

			var line = Assert.Single(lines);
			Assert.Equal(LogLevel.Information, line.Level);
			Assert.Contains("1 sign-in key(s) loaded from http://127.0.0.1:9/auth/v1/.well-known/jwks.json", line.Text);
		}

		// Guards: today's behaviour that must stay

		[Fact]
		public async Task DevelopmentWithTheCommittedSettingsStartsAndAllowsTheLocalWebsite()
		{
			using var app = new SettingsApplication("Development", new Dictionary<string, string?>(), NoKeys);

			Assert.True(await IsAllowed(app, "http://localhost:3000"));
		}

		[Fact]
		public async Task DevelopmentIgnoresThePortSetting()
		{
			using var app = new SettingsApplication("Development", new Dictionary<string, string?> { ["PORT"] = "abc" }, NoKeys);
			using var client = app.CreateClient();

			using var response = await client.GetAsync(UserGames);

			Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		}

		[Theory]
		[InlineData("Development")]
		[InlineData("Production")]
		public async Task TheSecretKeyIsNeverLogged(string environment)
		{
			var settings = environment == "Production" ? SettingsApplication.Production() : new Dictionary<string, string?>();
			settings["Database:SecretKey"] = SettingsApplication.SecretKey;
			using var app = new SettingsApplication(environment, settings, NoKeys);
			using var client = app.CreateClient();
			using var response = await client.GetAsync(UserGames);
			await Task.Delay(500);

			Assert.NotEmpty(app.Logs.Lines);
			Assert.DoesNotContain(app.Logs.Lines, l => l.Text.Contains(SettingsApplication.SecretKey));
		}

		private static HttpRequestMessage Bearer(string token)
		{
			var request = new HttpRequestMessage(HttpMethod.Get, UserGames);
			request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
			return request;
		}

		private static async Task<bool> IsAllowed(SettingsApplication app, string origin)
		{
			using var client = app.CreateClient();
			using var request = new HttpRequestMessage(HttpMethod.Get, "api/GaiaProject/AllGames?kind=active");
			request.Headers.Add("Origin", origin);
			using var response = await client.SendAsync(request);
			return response.Headers.TryGetValues("Access-Control-Allow-Origin", out var values) && values.Single() == origin;
		}

		private static async Task AssertKeysErrorLoggedOnce(SettingsApplication app)
		{
			var lines = await app.Logs.WaitFor(l => l.Level == LogLevel.Error && l.Text.Contains(KeysMeaning), TimeSpan.FromSeconds(10));
			Assert.NotEmpty(lines);
			await Task.Delay(500);
			Assert.Single(app.Logs.Lines, l => l.Level == LogLevel.Error && l.Text.Contains(KeysMeaning));
		}
	}
}
