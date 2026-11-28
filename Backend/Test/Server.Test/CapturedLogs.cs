using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Server.Test
{
	/// <summary>A log line as the server wrote it: the text is the formatted message, followed by the exception when there is one.</summary>
	public sealed record CapturedLine(string Category, LogLevel Level, string Text);

	/// <summary>Keeps every line the server logs past its log-level filters (the Logging section of its settings).</summary>
	public sealed class CapturedLogs : ILoggerProvider
	{
		private readonly ConcurrentQueue<CapturedLine> _lines = new();

		public CapturedLine[] Lines => _lines.ToArray();

		/// <summary>The lines that match, once at least one does; none when the timeout passes first.</summary>
		public async Task<CapturedLine[]> WaitFor(Func<CapturedLine, bool> match, TimeSpan timeout)
		{
			var until = DateTime.UtcNow + timeout;
			while (!_lines.Any(match) && DateTime.UtcNow < until)
			{
				await Task.Delay(50);
			}
			return _lines.Where(match).ToArray();
		}

		public ILogger CreateLogger(string categoryName) => new Logger(categoryName, _lines);

		public void Dispose()
		{
		}

		private sealed class Logger : ILogger
		{
			private readonly string _category;
			private readonly ConcurrentQueue<CapturedLine> _lines;

			public Logger(string category, ConcurrentQueue<CapturedLine> lines)
			{
				_category = category;
				_lines = lines;
			}

			public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

			public bool IsEnabled(LogLevel logLevel) => true;

			public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
			{
				var text = formatter(state, exception);
				_lines.Enqueue(new CapturedLine(_category, logLevel, exception == null ? text : $"{text} {exception}"));
			}
		}
	}
}
