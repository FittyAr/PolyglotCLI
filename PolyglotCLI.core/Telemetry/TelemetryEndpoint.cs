using System;
using System.Linq;
using System.Reflection;

namespace PolyglotCLI.Telemetry
{
    /// <summary>
    /// Destino de la telemetría (Atalaya, OTLP/HTTP). La URL y la clave de
    /// ingesta no se escriben en el código: llegan al compilar como
    /// <c>AssemblyMetadata</c> (propiedades MSBuild <c>AtalayaEndpoint</c> y
    /// <c>AtalayaIngestKey</c>, ver PolyglotCLI.core.csproj y release.yml).
    /// Para pruebas locales se pueden sobrescribir con las variables de
    /// entorno <c>POLYGLOTCLI_TELEMETRY_ENDPOINT</c> y
    /// <c>POLYGLOTCLI_TELEMETRY_KEY</c>. Sin clave, la telemetría queda
    /// deshabilitada por completo (compilaciones locales y forks).
    /// </summary>
    public sealed class TelemetryEndpoint
    {
        public const string EndpointMetadataKey = "PolyglotCLI.TelemetryEndpoint";
        public const string KeyMetadataKey = "PolyglotCLI.TelemetryKey";
        public const string EndpointEnvVar = "POLYGLOTCLI_TELEMETRY_ENDPOINT";
        public const string KeyEnvVar = "POLYGLOTCLI_TELEMETRY_KEY";

        /// <summary>Ruta OTLP/HTTP de logs, relativa al endpoint base.</summary>
        public const string LogsPath = "/v1/logs";

        public Uri LogsUri { get; }
        public string IngestKey { get; }

        private TelemetryEndpoint(Uri logsUri, string ingestKey)
        {
            LogsUri = logsUri;
            IngestKey = ingestKey;
        }

        /// <summary>
        /// Destino configurado en este build, o <c>null</c> si falta la clave
        /// o la URL no es válida (en ese caso no se envía nada).
        /// </summary>
        public static TelemetryEndpoint? Resolve()
        {
            var assembly = typeof(TelemetryEndpoint).Assembly;
            string? endpoint = FirstNonEmpty(Environment.GetEnvironmentVariable(EndpointEnvVar), ReadMetadata(assembly, EndpointMetadataKey));
            string? key = FirstNonEmpty(Environment.GetEnvironmentVariable(KeyEnvVar), ReadMetadata(assembly, KeyMetadataKey));
            return Create(endpoint, key);
        }

        /// <summary>
        /// Valida y arma el destino. Solo acepta HTTPS, salvo HTTP hacia
        /// loopback (un Atalaya local de desarrollo).
        /// </summary>
        public static TelemetryEndpoint? Create(string? endpoint, string? key)
        {
            if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(key)) return null;
            if (!Uri.TryCreate(endpoint.Trim(), UriKind.Absolute, out var baseUri)) return null;

            bool secure = baseUri.Scheme == Uri.UriSchemeHttps;
            bool localDev = baseUri.Scheme == Uri.UriSchemeHttp && baseUri.IsLoopback;
            if (!secure && !localDev) return null;

            var logsUri = new Uri(baseUri.GetLeftPart(UriPartial.Authority) + baseUri.AbsolutePath.TrimEnd('/') + LogsPath);
            return new TelemetryEndpoint(logsUri, key.Trim());
        }

        private static string? ReadMetadata(Assembly assembly, string key) =>
            assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
                .FirstOrDefault(a => string.Equals(a.Key, key, StringComparison.Ordinal))
                ?.Value;

        private static string? FirstNonEmpty(params string?[] values) =>
            values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));
    }
}
