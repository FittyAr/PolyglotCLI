using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Serilog;

namespace PolyglotCLI.Telemetry
{
    /// <summary>
    /// Telemetría anónima y <b>opcional</b> hacia Atalaya (OTLP/HTTP logs).
    ///
    /// <para>Reglas:</para>
    /// <list type="bullet">
    ///   <item>Solo envía si el usuario la activó y lo GUARDÓ
    ///   (<see cref="AppConfig.TelemetryEnabled"/>, <c>false</c> por defecto) y
    ///   el build trae destino (<see cref="TelemetryEndpoint"/>).
    ///   Mientras esté apagada no se encola nada; si se apaga con registros
    ///   pendientes, se descartan sin enviarse.</item>
    ///   <item>Solo se envían eventos con atributos de una lista cerrada
    ///   (<see cref="TelemetryResource"/>, <see cref="JobTelemetry"/>,
    ///   <see cref="ExceptionSanitizer"/>). Los logs de la app NO se
    ///   reenvían: sus mensajes incluyen rutas, nombres de archivo y texto.</item>
    ///   <item>Nunca bloquea ni rompe la app: cola acotada, envío en segundo
    ///   plano y cualquier fallo de red se descarta.</item>
    ///   <item>Cada lote enviado queda copiado en el log local
    ///   <c>logs\telemetry.log</c> para que el usuario pueda auditarlo.</item>
    /// </list>
    /// </summary>
    public static class AppTelemetry
    {
        private const int MaxPending = 200;
        private const int MaxRecordsPerSession = 300;
        private const int MaxReportsPerException = 3;
        private const int BatchSize = 50;
        private const string LogProcessType = "Telemetry";
        private static readonly TimeSpan FlushInterval = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan HttpTimeout = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan ExitFlushTimeout = TimeSpan.FromSeconds(3);

        private static readonly object InitGate = new();
        private static readonly object Marker = new();
        private static readonly ConcurrentQueue<TelemetryRecord> Pending = new();
        private static readonly ConcurrentDictionary<string, int> ExceptionCounts = new();
        private static readonly ConditionalWeakTable<Exception, object> Reported = new();
        private static readonly SemaphoreSlim SendLock = new(1, 1);

        private static AppConfig? _config;
        private static TelemetryEndpoint? _endpoint;
        private static IReadOnlyDictionary<string, object> _resource = new Dictionary<string, object>();
        private static string _version = "0.0.0";
        private static HttpClient? _http;
        private static Timer? _timer;
        private static int _acceptedThisSession;
        private static bool _initialized;
        private static volatile bool _consented;

        /// <summary>
        /// <c>true</c> si este build puede enviar telemetría (trae clave de
        /// ingesta). La UI solo ofrece la opción en ese caso.
        /// </summary>
        public static bool IsAvailable => _endpoint != null;

        /// <summary>Disponible y aceptada por el usuario (valor guardado).</summary>
        public static bool IsEnabled => _endpoint != null && _consented;

        /// <summary>Registros en cola, solo para pruebas.</summary>
        internal static int PendingCount => Pending.Count;

        /// <summary>
        /// Arranca la telemetría. Idempotente. <paramref name="config"/> es
        /// la instancia compartida de la app: activar o desactivar la opción
        /// tiene efecto al guardar la configuración (<see cref="OnConfigSaved"/>).
        /// </summary>
        public static void Initialize(AppConfig config, TelemetryAppInfo info) =>
            Initialize(config, info, TelemetryEndpoint.Resolve());

        internal static void Initialize(AppConfig config, TelemetryAppInfo info, TelemetryEndpoint? endpoint)
        {
            lock (InitGate)
            {
                if (_initialized) return;
                _initialized = true;
                _config = config;
                _consented = config.TelemetryEnabled;
                _endpoint = endpoint;
                _version = info.Version;
                _resource = TelemetryResource.Build(info);
                if (_endpoint == null) return;

                _http = new HttpClient(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) })
                {
                    Timeout = HttpTimeout
                };
                _http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("PolyglotCLI", _version));

                _timer = new Timer(_ => _ = FlushAsync(), null, FlushInterval, FlushInterval);
                AppDomain.CurrentDomain.ProcessExit += (_, _) => Flush(ExitFlushTimeout);
            }

            TrackEvent("app.started", AppStartedAttributes(config));
        }

        /// <summary>
        /// Lo llama <see cref="AppConfig.Save"/> tras escribir config.json.
        /// Solo cuenta la configuración de la app (no copias por trabajo):
        /// si el usuario apagó la telemetría, lo pendiente se descarta.
        /// </summary>
        public static void OnConfigSaved(AppConfig config)
        {
            if (!ReferenceEquals(config, _config)) return;
            _consented = config.TelemetryEnabled;
            if (!_consented) Pending.Clear();
        }

        /// <summary>Registra un evento de uso con atributos ya saneados.</summary>
        public static void TrackEvent(string eventName, IReadOnlyDictionary<string, object>? attributes = null)
        {
            if (!IsEnabled) return;
            Enqueue(new TelemetryRecord(eventName, TelemetrySeverity.Info, attributes ?? new Dictionary<string, object>()));
        }

        /// <summary>
        /// Reporta una excepción (solo tipo y pila saneada, nunca el mensaje).
        /// Las cancelaciones se ignoran; los problemas del entorno (red,
        /// proveedor de IA, archivos) van como WARN y no abren incidencia.
        /// Con <paramref name="fatal"/> se envía de inmediato, porque el
        /// proceso probablemente está por terminar.
        /// </summary>
        public static void TrackException(Exception? exception, string source, bool fatal = false)
        {
            if (exception == null || !IsEnabled) return;
            try
            {
                var disposition = ExceptionSanitizer.Classify(exception);
                if (disposition == ExceptionDisposition.Ignore) return;
                if (!Reported.TryAdd(exception, Marker)) return;

                string fingerprint = ExceptionSanitizer.Fingerprint(exception);
                if (ExceptionCounts.AddOrUpdate(fingerprint, 1, (_, n) => n + 1) > MaxReportsPerException) return;

                var attributes = ExceptionSanitizer.ToAttributes(exception);
                attributes["exception.source"] = source;
                attributes["exception.handled"] = !fatal;

                var severity = fatal
                    ? TelemetrySeverity.Fatal
                    : disposition == ExceptionDisposition.Defect ? TelemetrySeverity.Error : TelemetrySeverity.Warn;
                Enqueue(new TelemetryRecord("exception", severity, attributes));

                if (fatal) Flush(ExitFlushTimeout);
            }
            catch
            {
                // La telemetría nunca debe provocar errores propios.
            }
        }

        /// <summary>Envío sincrónico acotado (cierre de la app o fallo fatal).</summary>
        public static void Flush(TimeSpan timeout)
        {
            try
            {
                Task.Run(() => FlushAsync()).Wait(timeout);
            }
            catch
            {
                // Sin red o tiempo agotado: se pierde el lote.
            }
        }

        /// <summary>Envía lo pendiente. Si la opción está apagada, lo descarta.</summary>
        public static async Task FlushAsync()
        {
            if (!IsEnabled)
            {
                Pending.Clear();
                return;
            }
            if (Pending.IsEmpty || _http == null || _endpoint == null) return;

            await SendLock.WaitAsync().ConfigureAwait(false);
            try
            {
                while (!Pending.IsEmpty && IsEnabled)
                {
                    var batch = new List<TelemetryRecord>(BatchSize);
                    while (batch.Count < BatchSize && Pending.TryDequeue(out var record))
                    {
                        batch.Add(record);
                    }
                    if (batch.Count == 0) break;
                    if (!await SendAsync(batch).ConfigureAwait(false)) break;
                }
                if (!IsEnabled) Pending.Clear();
            }
            finally
            {
                SendLock.Release();
            }
        }

        private static async Task<bool> SendAsync(List<TelemetryRecord> batch)
        {
            string payload = OtlpJsonSerializer.SerializeToString(_resource, batch, _version);
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, _endpoint!.LogsUri)
                {
                    Content = new StringContent(payload, System.Text.Encoding.UTF8, "application/json")
                };
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _endpoint.IngestKey);

                using var response = await _http!.SendAsync(request).ConfigureAwait(false);
                AuditLog().Debug("Telemetry batch ({Count} records, HTTP {Status}): {Payload}", batch.Count, (int)response.StatusCode, payload);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                AuditLog().Debug("Telemetry batch not sent ({Count} records): {Error}", batch.Count, ex.GetType().Name);
                return false;
            }
        }

        private static void Enqueue(TelemetryRecord record)
        {
            if (Interlocked.Increment(ref _acceptedThisSession) > MaxRecordsPerSession) return;
            if (Pending.Count >= MaxPending) return;
            Pending.Enqueue(record);
        }

        /// <summary>
        /// Escribe en el log local (logs\telemetry.log), nunca en el panel de
        /// la UI ni de vuelta a la telemetría.
        /// </summary>
        private static ILogger AuditLog() => Log.ForContext("ProcessType", LogProcessType);

        private static Dictionary<string, object> AppStartedAttributes(AppConfig config) => new()
        {
            ["config.ocr_provider"] = JobTelemetry.ProviderName(config.OcrProvider),
            ["config.translation_provider"] = JobTelemetry.ProviderName(config.TranslationProvider),
            ["config.review_provider"] = JobTelemetry.ProviderName(config.ReviewProvider),
            ["config.review_enabled"] = config.EnableReview
        };

        /// <summary>Vuelve al estado inicial (solo pruebas).</summary>
        internal static void ResetForTests()
        {
            lock (InitGate)
            {
                _timer?.Dispose();
                _timer = null;
                _http?.Dispose();
                _http = null;
                _endpoint = null;
                _config = null;
                _consented = false;
                _initialized = false;
                Pending.Clear();
                ExceptionCounts.Clear();
                Reported.Clear();
                _acceptedThisSession = 0;
            }
        }
    }
}
