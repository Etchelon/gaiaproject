using System.Globalization;

namespace GaiaProject.Server;

/// <summary>
/// The server's settings, read once at start through .NET configuration (appsettings.Development.json locally,
/// Section__Key environment variables in a container) and checked: a missing or malformed one throws, naming the
/// setting in both spellings, so the server does not start.
/// </summary>
public sealed class ServerSettings
{
	/// <summary>The hosts a project may be reached on over plain HTTP outside Development: this machine.</summary>
	private static readonly string[] LocalHosts = ["localhost", "127.0.0.1", "host.docker.internal"];

	/// <summary>The Supabase project's address, without a trailing slash.</summary>
	public required string ProjectUrl { get; init; }

	/// <summary>The project's secret key: never logged.</summary>
	public required string SecretKey { get; init; }

	/// <summary>The website addresses allowed to call the server (CORS).</summary>
	public required string[] AllowedOrigins { get; init; }

	public required string ValidIssuer { get; init; }
	public required string ValidAudience { get; init; }

	/// <summary>Whether the sign-in keys must be downloaded over HTTPS: always, except in Development and from this machine.</summary>
	public required bool KeysRequireHttps { get; init; }

	/// <summary>The port to listen on, on every interface; null in Development, where the launch profile decides.</summary>
	public required int? Port { get; init; }

	/// <summary>Where the project publishes the keys its sign-in tokens are signed with.</summary>
	public string KeySetUrl => $"{ProjectUrl}/auth/v1/.well-known/jwks.json";

	public static ServerSettings Read(IConfiguration configuration, IHostEnvironment environment)
	{
		var development = environment.IsDevelopment();

		var projectUrl = TrimOneSlash(Required(configuration, "Database:ProjectUrl"));
		if (!IsHttpAddress(projectUrl, out var project))
		{
			throw Invalid("Database:ProjectUrl", $"'{projectUrl}' is not an absolute http or https address");
		}
		var local = LocalHosts.Contains(project.Host, StringComparer.OrdinalIgnoreCase);
		if (!development && project.Scheme == Uri.UriSchemeHttp && !local)
		{
			throw Invalid("Database:ProjectUrl",
				$"'{projectUrl}' is plain http on a host other than {string.Join(", ", LocalHosts)}: the sign-in keys would be fetched unprotected");
		}

		var secretKey = Required(configuration, "Database:SecretKey");

		var allowedOrigins = Required(configuration, "App:AllowedOrigins")
			.Split(',')
			.Select(origin => TrimOneSlash(origin.Trim()))
			.Where(origin => origin.Length > 0)
			.ToArray();
		if (allowedOrigins.Length == 0)
		{
			throw Missing("App:AllowedOrigins");
		}
		// In Development the list is used as it is (it holds capacitor:// and wildcard entries)
		var badOrigin = development ? null : allowedOrigins.FirstOrDefault(origin => !IsHttpAddress(origin, out var uri) || uri.PathAndQuery != "/" || uri.Fragment != "");
		if (badOrigin != null)
		{
			throw Invalid("App:AllowedOrigins", $"'{badOrigin}' is not an absolute http or https address without a path");
		}

		var validIssuer = configuration["Authentication:ValidIssuer"];
		var validAudience = configuration["Authentication:ValidAudience"];

		return new ServerSettings
		{
			ProjectUrl = projectUrl,
			SecretKey = secretKey,
			AllowedOrigins = allowedOrigins,
			ValidIssuer = string.IsNullOrWhiteSpace(validIssuer) ? $"{projectUrl}/auth/v1" : validIssuer,
			ValidAudience = string.IsNullOrWhiteSpace(validAudience) ? "authenticated" : validAudience,
			KeysRequireHttps = !development && !local,
			Port = development ? null : ReadPort(configuration["PORT"]),
		};
	}

	private static int ReadPort(string? value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return 8080;
		}
		if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var port) || port is < 1 or > 65535)
		{
			throw Invalid("PORT", $"'{value}' is not a port number (1 to 65535)");
		}
		return port;
	}

	private static string Required(IConfiguration configuration, string key)
	{
		var value = configuration[key];
		return string.IsNullOrWhiteSpace(value) ? throw Missing(key) : value;
	}

	private static bool IsHttpAddress(string text, out Uri uri)
	{
		return Uri.TryCreate(text, UriKind.Absolute, out uri!) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
	}

	private static string TrimOneSlash(string text) => text.EndsWith('/') ? text[..^1] : text;

	private static InvalidOperationException Missing(string key) => new($"The setting {Name(key)} is missing or empty.");

	private static InvalidOperationException Invalid(string key, string reason) => new($"The setting {Name(key)} is invalid: {reason}.");

	/// <summary>Both spellings: the configuration key and the environment variable a container is given.</summary>
	private static string Name(string key) => key.Contains(':') ? $"{key} (environment variable {key.Replace(":", "__")})" : key;
}
