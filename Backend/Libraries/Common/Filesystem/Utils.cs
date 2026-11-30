using System;
using System.IO;

namespace GaiaProject.Common.Filesystem
{
	public static class Utils
	{
		public static string GetExecutingDirectoryName()
		{
			return Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
		}
	}
}
