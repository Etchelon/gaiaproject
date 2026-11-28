using System;
using System.Linq;
using System.Threading.Tasks;
using GaiaProject.Core.DataAccess;
using Xunit;

namespace Engine.Test.DataAccess
{
	[Trait("Category", "LocalSupabase")]
	public class SupabaseUserDataProviderTests : IClassFixture<LocalSupabaseFixture>
	{
		private readonly LocalSupabaseFixture _fixture;
		private readonly SupabaseUserDataProvider _provider;

		public SupabaseUserDataProviderTests(LocalSupabaseFixture fixture)
		{
			_fixture = fixture;
			_provider = new SupabaseUserDataProvider(fixture.Client);
		}

		[Fact]
		public async Task GetUser_UnknownGuid_ReturnsNull()
		{
			var id = Guid.NewGuid().ToString();

			Assert.Null(await _provider.GetUser(id));
			Assert.Null(await _provider.GetUsername(id));
		}

		[Fact]
		public async Task GetUser_NotAGuid_ReturnsNull()
		{
			Assert.Null(await _provider.GetUser("not-a-guid"));
			Assert.Null(await _provider.GetUsername("not-a-guid"));
		}

		[Fact]
		public async Task GetUser_Existing_HasUsernameAndMemberSince()
		{
			var id = await _fixture.CreateUserWithProfile("user");

			var user = await _provider.GetUser(id.ToString());

			Assert.NotNull(user);
			Assert.Equal(id, user.Id);
			Assert.StartsWith("user-", user.Username);
			Assert.Equal(user.Username, await _provider.GetUsername(id.ToString()));
			Assert.InRange(user.MemberSince, DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1));
		}

		[Fact]
		public async Task GetAllUsers_ContainsCreatedProfiles()
		{
			var first = await _fixture.CreateUserWithProfile("all");
			var second = await _fixture.CreateUserWithProfile("all");

			var ids = (await _provider.GetAllUsers()).Select(u => u.Id).ToList();

			Assert.Contains(first, ids);
			Assert.Contains(second, ids);
		}
	}
}
