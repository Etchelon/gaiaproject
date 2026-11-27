using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using Microsoft.IdentityModel.Tokens;

namespace GaiaProject.Endpoint.Authentication;

/// <summary>
/// The public keys Supabase signs access tokens with, downloaded from its JSON Web Key Set
/// and downloaded again when a token names a key not seen yet (at most once every 30 seconds).
/// </summary>
public class SupabaseSigningKeys
{
	private static readonly TimeSpan MinRefreshInterval = TimeSpan.FromSeconds(30);

	private readonly HttpClient _http;
	private readonly string _jwksUrl;
	private readonly object _lock = new();
	private IList<SecurityKey> _keys = new List<SecurityKey>();
	private DateTime _lastDownload = DateTime.MinValue;

	public SupabaseSigningKeys(HttpClient http, string jwksUrl)
	{
		_http = http;
		_jwksUrl = jwksUrl;
	}

	public IEnumerable<SecurityKey> Resolve(string kid)
	{
		lock (_lock)
		{
			if (!_keys.Any(k => k.KeyId == kid) && DateTime.UtcNow - _lastDownload >= MinRefreshInterval)
			{
				_lastDownload = DateTime.UtcNow;
				_keys = Download() ?? _keys;
			}
			return _keys.Where(k => k.KeyId == kid).ToList();
		}
	}

	private IList<SecurityKey>? Download()
	{
		try
		{
			var json = _http.GetStringAsync(_jwksUrl).GetAwaiter().GetResult();
			return new JsonWebKeySet(json).GetSigningKeys();
		}
		catch (Exception)
		{
			return null;
		}
	}
}
