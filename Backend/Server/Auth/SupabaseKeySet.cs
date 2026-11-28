using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace GaiaProject.Server.Auth;

/// <summary>
/// Reads Supabase's JSON Web Key Set (not an OpenID discovery document) into the configuration the JWT bearer handler
/// takes its signing keys from.
/// </summary>
public sealed class SupabaseKeySet : IConfigurationRetriever<OpenIdConnectConfiguration>
{
	public async Task<OpenIdConnectConfiguration> GetConfigurationAsync(string address, IDocumentRetriever retriever, CancellationToken cancel)
	{
		var json = await retriever.GetDocumentAsync(address, cancel);
		var configuration = new OpenIdConnectConfiguration { JsonWebKeySet = new JsonWebKeySet(json) };
		foreach (var key in configuration.JsonWebKeySet.GetSigningKeys())
		{
			configuration.SigningKeys.Add(key);
		}
		return configuration;
	}
}
