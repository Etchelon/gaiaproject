using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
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
