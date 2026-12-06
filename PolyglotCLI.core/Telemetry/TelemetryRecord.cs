using System;
using System.Collections.Generic;

namespace PolyglotCLI.Telemetry
{
    /// <summary>Severidad OTLP (SeverityNumber) de un registro.</summary>
    public enum TelemetrySeverity
    {
        Info = 9,
        Warn = 13,
        Error = 17,
        Fatal = 21
    }

    /// <summary>
    /// Un registro de telemetría ya saneado: nombre de evento, severidad y
    /// atributos. Los valores solo pueden ser <see cref="string"/>,
    /// <see cref="bool"/>, <see cref="long"/> o <see cref="double"/>; quien
    /// lo construye es responsable de que no contengan datos del usuario
    /// (ver <see cref="ExceptionSanitizer"/> y <see cref="JobTelemetry"/>).
    /// </summary>
    public sealed class TelemetryRecord
    {
        public string EventName { get; }
        public TelemetrySeverity Severity { get; }
        public DateTimeOffset Timestamp { get; }
        public IReadOnlyDictionary<string, object> Attributes { get; }

        public TelemetryRecord(string eventName, TelemetrySeverity severity, IReadOnlyDictionary<string, object> attributes, DateTimeOffset? timestamp = null)
        {
            EventName = eventName;
            Severity = severity;
            Attributes = attributes;
            Timestamp = timestamp ?? DateTimeOffset.UtcNow;
        }
    }
}
