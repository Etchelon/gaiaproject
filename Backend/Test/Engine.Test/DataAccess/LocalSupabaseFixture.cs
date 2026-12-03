using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace Engine.Test.DataAccess
{
	/// <summary>
	/// Connects to the local Supabase stack with the secret key, which bypasses row level security.
	/// Every test creates and identifies its own rows: the database may hold other data.
	/// </summary>
	public class LocalSupabaseFixture : IAsyncLifetime
	{
		private const string NotRunning = "Local Supabase is not running: npm run supabase:start";
		// The local stack's secret key is the same on every machine (pnpm exec supabase status -o json -> SECRET_KEY)
		private const string LocalSecretKey = "sb_secret_N7UND0UgjKTVK-Uodkm0Hg_xSvEMPvz";

		private readonly string _url = Environment.GetEnvironmentVariable("SUPABASE_URL") ?? "http://127.0.0.1:55321";
		private readonly string _secretKey = Environment.GetEnvironmentVariable("SUPABASE_SECRET_KEY") ?? LocalSecretKey;

		public Supabase.Client Client { get; private set; }

		/// <summary>
		/// Calls the REST API (`/rest/v1/...`) with the secret key.
		/// </summary>
		public HttpClient Rest { get; private set; }

		public async Task InitializeAsync()
		{
			Rest = new HttpClient { BaseAddress = new Uri($"{_url}/rest/v1/") };
			Rest.DefaultRequestHeaders.Add("apikey", _secretKey);
			Rest.DefaultRequestHeaders.Add("Authorization", $"Bearer {_secretKey}");
			try
			{
				using var response = await Rest.GetAsync($"{_url}/auth/v1/health");
				response.EnsureSuccessStatusCode();
			}
			catch (HttpRequestException e)
			{
				throw new InvalidOperationException(NotRunning, e);
			}

			Client = new Supabase.Client(_url, _secretKey, new Supabase.SupabaseOptions { AutoConnectRealtime = false });
			await Client.InitializeAsync();
		}

		public Task DisposeAsync()
		{
			Rest?.Dispose();
			return Task.CompletedTask;
		}

		/// <summary>
		/// Creates a confirmed auth user and its profile row, and returns the user's id.
		/// </summary>
		public async Task<Guid> CreateUserWithProfile(string usernamePrefix)
		{
			var name = $"{usernamePrefix}-{Guid.NewGuid():N}".Substring(0, usernamePrefix.Length + 13);
			using var created = await Rest.PostAsJsonAsync($"{_url}/auth/v1/admin/users", new
			{
				email = $"{name}@example.com",
				password = Guid.NewGuid().ToString("N"),
				email_confirm = true,
			});
			var createdBody = await created.Content.ReadAsStringAsync();
			if (!created.IsSuccessStatusCode)
			{
				throw new InvalidOperationException($"Creating the auth user failed: {(int)created.StatusCode} {createdBody}");
			}
			var id = JsonDocument.Parse(createdBody).RootElement.GetProperty("id").GetGuid();

			using var profile = await Rest.PostAsJsonAsync("profiles", new { id, username = name });
			if (!profile.IsSuccessStatusCode)
			{
				throw new InvalidOperationException($"Creating the profile failed: {(int)profile.StatusCode} {await profile.Content.ReadAsStringAsync()}");
			}
			return id;
		}
	}
}
