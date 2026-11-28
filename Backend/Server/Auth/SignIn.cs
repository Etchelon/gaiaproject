using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace GaiaProject.Server.Auth;

public static class SignIn
{
	/// <summary>
	/// Supabase access tokens: issuer and audience from the settings, signing keys from Supabase's key set, downloaded
	/// when first needed, again when a token names an unknown key (at most every 30 seconds) and every 10 minutes.
	/// </summary>
	public static IServiceCollection AddSupabaseSignIn(this IServiceCollection services, IConfiguration configuration)
	{
		var projectUrl = configuration["Database:ProjectUrl"] ?? throw new ArgumentNullException("Database:ProjectUrl is required");
		services
			.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
			.AddJwtBearer(options =>
			{
				options.TokenValidationParameters = new()
				{
					ValidateIssuerSigningKey = true,
					ValidAudience = configuration["Authentication:ValidAudience"],
					ValidIssuer = configuration["Authentication:ValidIssuer"],
				};
				// The local stack is plain HTTP
				options.ConfigurationManager = new ConfigurationManager<OpenIdConnectConfiguration>(
					$"{projectUrl}/auth/v1/.well-known/jwks.json",
					new SupabaseKeySet(),
					new HttpDocumentRetriever { RequireHttps = false })
				{
					RefreshInterval = TimeSpan.FromSeconds(30),
					AutomaticRefreshInterval = TimeSpan.FromMinutes(10),
				};
				options.Events = new JwtBearerEvents
				{
					// SignalR sends the token in the query string: accepted only for the hubs
					OnMessageReceived = context =>
					{
						if (!context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
						{
							return Task.CompletedTask;
						}
						var accessToken = context.Request.Query["access_token"];
						if (!string.IsNullOrEmpty(accessToken))
						{
							context.Token = accessToken;
						}
						return Task.CompletedTask;
					},
				};
			});
		return services;
	}
}
