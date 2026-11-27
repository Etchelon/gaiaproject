using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Endpoint.Test
{
	/// <summary>Signs in the player named by the X-Test-User header; without it the request is anonymous.</summary>
	public class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
	{
		public const string SchemeName = "Test";
		public const string UserHeader = "X-Test-User";

		public TestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
			: base(options, logger, encoder)
		{
		}

		protected override Task<AuthenticateResult> HandleAuthenticateAsync()
		{
			var playerId = Request.Headers[UserHeader].ToString();
			if (string.IsNullOrEmpty(playerId))
			{
				return Task.FromResult(AuthenticateResult.NoResult());
			}
			var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, playerId) }, SchemeName);
			return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
		}
	}
}
