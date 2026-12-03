using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;

namespace GaiaProject.Server.Auth;

/// <summary>
/// Downloads the sign-in keys once at start, beside it (the start does not wait, and the server keeps running whatever
/// happens: the project may only be slow to wake). Without keys every signed-in request is refused, so an error line
/// says why (they could not be fetched, or the project publishes none); when they load, an information line says so.
/// The keys land where the sign-in handler reads them.
/// </summary>
public sealed class SignInKeysCheck : BackgroundService
{
	private readonly ServerSettings _settings;
	private readonly IOptionsMonitor<JwtBearerOptions> _options;
	private readonly ILogger<SignInKeysCheck> _logger;

	public SignInKeysCheck(ServerSettings settings, IOptionsMonitor<JwtBearerOptions> options, ILogger<SignInKeysCheck> logger)
	{
		_settings = settings;
		_options = options;
		_logger = logger;
	}

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		try
		{
			var keys = await _options.Get(JwtBearerDefaults.AuthenticationScheme).ConfigurationManager!.GetConfigurationAsync(stoppingToken);
			if (keys.SigningKeys.Count == 0)
			{
				_logger.LogError(
					"The sign-in keys at {KeySetUrl} are empty, so no sign-in token can be checked: the project publishes no signing keys: it must sign with asymmetric keys",
					_settings.KeySetUrl);
			}
			else
			{
				_logger.LogInformation("{Count} sign-in key(s) loaded from {KeySetUrl}", keys.SigningKeys.Count, _settings.KeySetUrl);
			}
		}
		catch (Exception) when (stoppingToken.IsCancellationRequested)
		{
			// Stopping before the fetch ended (on Windows a refused connection takes seconds): nothing to report
		}
		catch (Exception e)
		{
			// The reason on the same line, without the stack trace
			var reason = e.GetBaseException().Message.ReplaceLineEndings(" ");
			_logger.LogError(
				"The sign-in keys could not be fetched from {KeySetUrl}: {Reason}; no sign-in token can be checked until they load (check Database__ProjectUrl: the project may be asleep, or the local stack not started)",
				_settings.KeySetUrl, reason);
		}
	}
}
