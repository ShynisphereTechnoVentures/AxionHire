using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;

namespace AxiCore.Diagnostics;

public sealed class FileLoggerProvider : ILoggerProvider
{
    private readonly string _filePath;
    private readonly LogLevel _minimumLevel;

    /// <summary>
    /// Initializes a new instance of FileLoggerProvider.
    /// </summary>
    public FileLoggerProvider(string filePath, LogLevel minimumLevel = LogLevel.Warning)
    {
        _filePath = filePath;
        _minimumLevel = minimumLevel;
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }

    /// <summary>
    /// Creates logger for FileLoggerProvider.
    /// </summary>
    public ILogger CreateLogger(string categoryName)
    {
        return new FileLogger(categoryName, _filePath, _minimumLevel);
    }

    /// <summary>
    /// Performs the dispose operation for FileLoggerProvider.
    /// </summary>
    public void Dispose()
    {
    }

    private sealed class FileLogger : ILogger
    {
        private readonly string _categoryName;
        private readonly string _filePath;
        private readonly LogLevel _minimumLevel;

        /// <summary>
        /// Initializes a new instance of FileLogger.
        /// </summary>
        public FileLogger(string categoryName, string filePath, LogLevel minimumLevel)
        {
            _categoryName = categoryName;
            _filePath = filePath;
            _minimumLevel = minimumLevel;
        }

        /// <summary>
        /// Performs the begin scope operation for FileLogger.
        /// </summary>
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        /// <summary>
        /// Determines whether is enabled for FileLogger.
        /// </summary>
        public bool IsEnabled(LogLevel logLevel)
        {
            return logLevel >= _minimumLevel;
        }

        /// <summary>
        /// Performs the log operation for FileLogger.
        /// </summary>
        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            var message = formatter(state, exception);
            var line =
                $"{DateTimeOffset.Now:O} [{logLevel}] {_categoryName} {message}";

            if (exception != null)
            {
                line += Environment.NewLine + exception;
            }

            AxiCoreLogFile.AppendLine(_filePath, line);
        }
    }
}

public static class FileLoggerExtensions
{
    /// <summary>
    /// Adds axi core file logger for FileLoggerExtensions.
    /// </summary>
    public static ILoggingBuilder AddAxiCoreFileLogger(
        this ILoggingBuilder builder,
        string filePath,
        LogLevel minimumLevel = LogLevel.Warning)
    {
        builder.Services.AddSingleton<ILoggerProvider>(
            new FileLoggerProvider(filePath, minimumLevel));
        return builder;
    }
}
