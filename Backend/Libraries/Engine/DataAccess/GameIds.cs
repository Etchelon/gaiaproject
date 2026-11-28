using System;
using System.Security.Cryptography;

namespace GaiaProject.Engine.DataAccess
{
	public static class GameIds
	{
		/// <summary>
		/// A new game id: 24 lowercase hexadecimal characters from random bytes
		/// </summary>
		public static string New()
		{
			return Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(12));
		}
	}
}
