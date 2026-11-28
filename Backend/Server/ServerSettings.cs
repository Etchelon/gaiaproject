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

	/// <summary>The Supabase project's address: scheme, host and port only, the scheme and host in lower case.</summary>
	public required string ProjectUrl { get; init; }

	/// <summary>The project's secret key: never logged.</summary>
	public required string SecretKey { get; init; }

	/// <summary>The website addresses allowed to call the server (CORS).</summary>
	public required string[] AllowedOrigins { get; init; }

	public required string ValidIssuer { get; init; }
	public required string ValidAudience { get; init; }

	/// <summary>Whether the sign-in keys must be downloaded over HTTPS: always, except in Development and from this machine.</summary>
	public required bool KeysRequireHttps { get; init; }

	/// <summary>
	/// The port to listen on, on every interface, when PORT is set outside Development; otherwise null, and the launch
	/// profile (Development) or the base image's ASPNETCORE_HTTP_PORTS decides.
	/// </summary>
	public required int? Port { get; init; }

	/// <summary>Where the project publishes the keys its sign-in tokens are signed with.</summary>
	public string KeySetUrl => $"{ProjectUrl}/auth/v1/.well-known/jwks.json";

	public static ServerSettings Read(IConfiguration configuration, IHostEnvironment environment)
	{
		var development = environment.IsDevelopment();

		// The value is never echoed: a secret pasted into the wrong field must not reach the log
		if (!IsHttpAddress(Required(configuration, "Database:ProjectUrl"), out var project))
		{
			throw Invalid("Database:ProjectUrl", "it is not an absolute http or https address");
		}
		if (project.PathAndQuery != "/" || project.Fragment != "")
		{
			throw Invalid("Database:ProjectUrl", "it must be the project's address without a path, query or fragment (for example https://<ref>.supabase.co)");
		}
		var local = LocalHosts.Contains(project.Host, StringComparer.OrdinalIgnoreCase);
		if (!development && project.Scheme == Uri.UriSchemeHttp && !local)
		{
			throw Invalid("Database:ProjectUrl",
				$"it is plain http on a host other than {string.Join(", ", LocalHosts)}: the sign-in keys would be fetched unprotected");
		}
		// Scheme and host in lower case, as the project writes them in the issuer of its tokens
		var projectUrl = project.GetLeftPart(UriPartial.Authority);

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
		if (!development)
		{
			// As a browser sends it: scheme and host in lower case, no default port
			allowedOrigins = allowedOrigins.Select(origin => new Uri(origin).GetLeftPart(UriPartial.Authority)).ToArray();
		}

		var validIssuer = configuration["Authentication:ValidIssuer"]?.Trim();
		var validAudience = configuration["Authentication:ValidAudience"]?.Trim();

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

	private static int? ReadPort(string? value)
	{
		value = value?.Trim();
		if (string.IsNullOrEmpty(value))
		{
			return null;
		}
		if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var port) || port is < 1 or > 65535)
		{
			throw Invalid("PORT", $"'{value}' is not a port number (1 to 65535)");
		}
		return port;
	}

	private static string Required(IConfiguration configuration, string key)
	{
		var value = configuration[key]?.Trim();
		return string.IsNullOrEmpty(value) ? throw Missing(key) : value;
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
