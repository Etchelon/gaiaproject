using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;

namespace GaiaProject.Server.Auth;

/// <summary>
/// Downloads the sign-in keys once at start, beside it (the start does not wait, and the server keeps running whatever
/// happens: the project may only be slow to wake). Without keys every signed-in request is refused, so an error line
/// says so. The keys land where the sign-in handler reads them.
/// </summary>
public sealed class SignInKeysCheck : BackgroundService
{
	private const string Meaning = "no sign-in token can be checked; the project must sign with asymmetric keys";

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
				_logger.LogError("The project publishes no sign-in key at {KeySetUrl}: " + Meaning, _settings.KeySetUrl);
			}
		}
		catch (Exception e) when (!stoppingToken.IsCancellationRequested)
		{
			_logger.LogError(e, "The sign-in keys could not be downloaded from {KeySetUrl}: " + Meaning, _settings.KeySetUrl);
		}
	}
}
