using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;

namespace PolyglotCLI.Telemetry
{
    /// <summary>
    /// Serializa registros al formato OTLP/JSON de logs
    /// (<c>ExportLogsServiceRequest</c>). Los enteros de 64 bits y las
    /// marcas de tiempo van como cadenas, según la especificación OTLP/JSON.
    /// </summary>
    public static class OtlpJsonSerializer
    {
        public const string ScopeName = "PolyglotCLI.Telemetry";

        public static byte[] Serialize(IReadOnlyDictionary<string, object> resource, IReadOnlyList<TelemetryRecord> records, string scopeVersion)
        {
            using var buffer = new MemoryStream();
            using (var w = new Utf8JsonWriter(buffer))
            {
                w.WriteStartObject();
                w.WriteStartArray("resourceLogs");
                w.WriteStartObject();

                w.WriteStartObject("resource");
                WriteAttributes(w, resource);
                w.WriteEndObject();

                w.WriteStartArray("scopeLogs");
                w.WriteStartObject();
                w.WriteStartObject("scope");
                w.WriteString("name", ScopeName);
                w.WriteString("version", scopeVersion);
                w.WriteEndObject();

                w.WriteStartArray("logRecords");
                foreach (var record in records)
                {
                    WriteRecord(w, record);
                }
                w.WriteEndArray();

                w.WriteEndObject();
                w.WriteEndArray();

                w.WriteEndObject();
                w.WriteEndArray();
                w.WriteEndObject();
            }
            return buffer.ToArray();
        }

        public static string SerializeToString(IReadOnlyDictionary<string, object> resource, IReadOnlyList<TelemetryRecord> records, string scopeVersion) =>
            Encoding.UTF8.GetString(Serialize(resource, records, scopeVersion));

        private static void WriteRecord(Utf8JsonWriter w, TelemetryRecord record)
        {
            string nanos = ToUnixNanos(record.Timestamp);
            w.WriteStartObject();
            w.WriteString("timeUnixNano", nanos);
            w.WriteString("observedTimeUnixNano", nanos);
            w.WriteNumber("severityNumber", (int)record.Severity);
            w.WriteString("severityText", SeverityText(record.Severity));
            w.WriteString("eventName", record.EventName);
            w.WriteStartObject("body");
            w.WriteString("stringValue", record.EventName);
            w.WriteEndObject();
            WriteAttributes(w, record.Attributes);
            w.WriteEndObject();
        }

        private static void WriteAttributes(Utf8JsonWriter w, IReadOnlyDictionary<string, object> attributes)
        {
            w.WriteStartArray("attributes");
            foreach (var (key, value) in attributes)
            {
                w.WriteStartObject();
                w.WriteString("key", key);
                w.WriteStartObject("value");
                switch (value)
                {
                    case bool b:
                        w.WriteBoolean("boolValue", b);
                        break;
                    case int i:
                        w.WriteString("intValue", i.ToString(CultureInfo.InvariantCulture));
                        break;
                    case long l:
                        w.WriteString("intValue", l.ToString(CultureInfo.InvariantCulture));
                        break;
                    case double d:
                        w.WriteNumber("doubleValue", d);
                        break;
                    default:
                        w.WriteString("stringValue", Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty);
                        break;
                }
                w.WriteEndObject();
                w.WriteEndObject();
            }
            w.WriteEndArray();
        }

        private static string ToUnixNanos(DateTimeOffset timestamp) =>
            ((timestamp.UtcTicks - DateTimeOffset.UnixEpoch.UtcTicks) * 100L).ToString(CultureInfo.InvariantCulture);

        private static string SeverityText(TelemetrySeverity severity) => severity switch
        {
            TelemetrySeverity.Fatal => "FATAL",
            TelemetrySeverity.Error => "ERROR",
            TelemetrySeverity.Warn => "WARN",
            _ => "INFO"
        };
    }
}
