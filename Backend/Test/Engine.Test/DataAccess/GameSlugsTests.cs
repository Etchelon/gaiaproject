using GaiaProject.Engine.DataAccess;
using Xunit;

namespace Engine.Test.DataAccess
{
	public class GameSlugsTests
	{
		[Fact]
		public void TidiesTheName()
		{
			Assert.Equal("friday-night-clash-482913", GameSlugs.New("Friday Night Clash!", () => 482913));
		}

		[Fact]
		public void StripsAccents()
		{
			Assert.Equal("galassia-e-nostra-007142", GameSlugs.New("Galassia È Nostra", () => 7142));
		}

		[Fact]
		public void EmptyBaseBecomesGame()
		{
			Assert.Equal("game-530981", GameSlugs.New("🚀🚀", () => 530981));
			Assert.StartsWith("game-", GameSlugs.New("銀河"));
			Assert.StartsWith("game-", GameSlugs.New("  "));
		}

		[Fact]
		public void CutsAt40()
		{
			Assert.Equal(new string('a', 39), GameSlugs.Base(new string('a', 39) + " bcd"));
			Assert.Equal(40, GameSlugs.Base(new string('a', 60)).Length);
		}

		[Fact]
		public void SixDigitsByDefault()
		{
			Assert.Matches("^x-[0-9]{6}$", GameSlugs.New("x"));
		}
	}
}
