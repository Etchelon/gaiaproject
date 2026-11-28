using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace GaiaProject.Server.Auth;

public static class SignIn
{
	/// <summary>
	/// Supabase access tokens: issuer and audience from the settings, signing keys from Supabase's key set, downloaded
	/// once at start (SignInKeysCheck), again when a token names an unknown key (at most every 30 seconds) and every 10
	/// minutes. The download goes through the IDocumentRetriever service.
	/// </summary>
	public static IServiceCollection AddSupabaseSignIn(this IServiceCollection services, ServerSettings settings)
	{
		// Plain HTTP only from this machine (the local stack) or in Development
		services.AddSingleton<IDocumentRetriever>(new HttpDocumentRetriever { RequireHttps = settings.KeysRequireHttps });
		services
			.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
			.AddJwtBearer(options =>
			{
				options.TokenValidationParameters = new()
				{
					ValidateIssuerSigningKey = true,
					ValidAudience = settings.ValidAudience,
					ValidIssuer = settings.ValidIssuer,
				};
			});
		services
			.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
			.Configure<IDocumentRetriever>((options, retriever) =>
			{
				options.ConfigurationManager = new ConfigurationManager<OpenIdConnectConfiguration>(settings.KeySetUrl, new SupabaseKeySet(), retriever)
				{
					RefreshInterval = TimeSpan.FromSeconds(30),
					AutomaticRefreshInterval = TimeSpan.FromMinutes(10),
				};
			});
		services.AddHostedService<SignInKeysCheck>();
		return services;
	}
}
