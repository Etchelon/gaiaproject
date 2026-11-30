using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace GaiaProject.Engine.DataAccess
{
	public static class GameSlugs
	{
		private const int MaxBaseLength = 40;

		/// <summary>
		/// A new game slug: the tidied name, a dash and six digits. <paramref name="digits"/> answers 0..999999.
		/// </summary>
		public static string New(string name, Func<int> digits = null)
		{
			var number = digits?.Invoke() ?? RandomNumberGenerator.GetInt32(1_000_000);
			return $"{Base(name)}-{number:D6}";
		}

		/// <summary>
		/// The readable part of a slug: the name lowercased, accents removed, every other run of characters outside
		/// a-z and 0-9 turned into one dash, cut at 40 characters; "game" when nothing is left.
		/// </summary>
		public static string Base(string name)
		{
			var result = new StringBuilder();
			var pendingDash = false;
			foreach (var c in (name ?? "").Normalize(NormalizationForm.FormD))
			{
				if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
				{
					continue;
				}
				var lower = char.ToLowerInvariant(c);
				if (lower is (>= 'a' and <= 'z') or (>= '0' and <= '9'))
				{
					if (pendingDash && result.Length > 0)
					{
						result.Append('-');
					}
					pendingDash = false;
					result.Append(lower);
				}
				else
				{
					pendingDash = true;
				}
			}
			var cut = result.Length > MaxBaseLength ? result.ToString(0, MaxBaseLength) : result.ToString();
			cut = cut.TrimEnd('-');
			return cut.Length == 0 ? "game" : cut;
		}
	}
}
