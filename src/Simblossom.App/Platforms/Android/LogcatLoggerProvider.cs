using Microsoft.Extensions.Logging;

namespace Simblossom.App;

/// <summary>Sends Microsoft.Extensions.Logging output to logcat under the tag "Simblossom". Nothing leaves the device.</summary>
public sealed class LogcatLoggerProvider : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new LogcatLogger(categoryName);

    public void Dispose()
    {
    }

    private sealed class LogcatLogger(string category) : ILogger
    {
        private readonly string _category = Shorten(category);

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel)) return;
            string message = $"[{_category}] {formatter(state, exception)}";
            if (exception is not null) message += $"\n{exception}";
            switch (logLevel)
            {
                case LogLevel.Warning: Android.Util.Log.Warn(Diagnostics.Tag, message); break;
                case LogLevel.Error or LogLevel.Critical: Android.Util.Log.Error(Diagnostics.Tag, message); break;
                default: Android.Util.Log.Info(Diagnostics.Tag, message); break;
            }
        }

        private static string Shorten(string category)
        {
            int dot = category.LastIndexOf('.');
            return dot >= 0 ? category[(dot + 1)..] : category;
        }
    }
}
