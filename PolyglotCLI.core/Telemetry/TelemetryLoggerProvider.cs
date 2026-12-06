using System;
using MsLogging = Microsoft.Extensions.Logging;

namespace PolyglotCLI.Telemetry
{
    /// <summary>
    /// Proveedor de <c>Microsoft.Extensions.Logging</c> que reporta a la
    /// telemetría las excepciones que registra el propio framework con
    /// nivel Error o superior (p. ej. un componente Blazor que falla y
    /// muestra la barra de error). Del registro solo usa la excepción y la
    /// categoría (nombre de clase); el mensaje se descarta.
    /// </summary>
    public sealed class TelemetryLoggerProvider : MsLogging.ILoggerProvider
    {
        public MsLogging.ILogger CreateLogger(string categoryName) => new TelemetryLogger(categoryName);

        public void Dispose()
        {
        }

        private sealed class TelemetryLogger : MsLogging.ILogger
        {
            private readonly string _source;

            public TelemetryLogger(string categoryName)
            {
                _source = "logger:" + categoryName;
            }

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(MsLogging.LogLevel logLevel) =>
                logLevel >= MsLogging.LogLevel.Error && AppTelemetry.IsEnabled;

            public void Log<TState>(MsLogging.LogLevel logLevel, MsLogging.EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                if (exception == null || !IsEnabled(logLevel)) return;
                AppTelemetry.TrackException(exception, _source, fatal: logLevel == MsLogging.LogLevel.Critical);
            }
        }
    }
}
