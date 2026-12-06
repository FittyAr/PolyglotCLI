using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using PolyglotCLI.Telemetry;

namespace PolyglotCLI.test
{
    /// <summary>
    /// AppTelemetry es estático: estas pruebas no corren en paralelo con el
    /// resto, para que otro test que registre un error no se cuele en la cola.
    /// </summary>
    [CollectionDefinition(Name, DisableParallelization = true)]
    public sealed class TelemetryCollection
    {
        public const string Name = "Telemetry";
    }

    [Collection(TelemetryCollection.Name)]
    public class TelemetryTests
    {
        private const string SecretPath = @"C:\Users\Juana Pérez\Documents\contrato-confidencial.pdf";
        private const string SecretUnixPath = "/home/juana/contrato-confidencial.pdf";

        // ── ExceptionSanitizer ────────────────────────────────

        [Fact]
        public void Sanitizer_NeverSendsMessageOrPaths()
        {
            var ex = Thrown(() => throw new InvalidOperationException($"No se pudo abrir {SecretPath} ni {SecretUnixPath}"));

            var attributes = ExceptionSanitizer.ToAttributes(ex);
            string all = string.Join("\n", attributes.Values.Select(v => v.ToString()));

            Assert.Equal("System.InvalidOperationException", attributes["exception.type"]);
            Assert.DoesNotContain("contrato", all);
            Assert.DoesNotContain("Juana", all);
            Assert.DoesNotContain("juana", all);
            Assert.Contains(nameof(Sanitizer_NeverSendsMessageOrPaths), (string)attributes["exception.stacktrace"]);
            Assert.StartsWith("HResult 0x", (string)attributes["exception.message"]);
        }

        [Fact]
        public void Sanitizer_StripsFileAndLineFromFrames()
        {
            string stack = "   at PolyglotCLI.Foo.Bar(String path) in D:\\a\\PolyglotCLI\\Foo.cs:line 42\n" +
                           "--- End of stack trace from previous location ---\n" +
                           "   at PolyglotCLI.Baz.Qux() in /home/runner/work/Baz.cs:line 7";

            var frames = ExceptionSanitizer.SanitizedFrames(stack).ToList();

            Assert.Equal(new[]
            {
                "PolyglotCLI.Foo.Bar(String path)",
                "--- End of stack trace from previous location ---",
                "PolyglotCLI.Baz.Qux()"
            }, frames);
        }

        [Fact]
        public void Sanitizer_IncludesHttpStatusOfInnerException()
        {
            var ex = Thrown(() => throw new InvalidOperationException("wrap " + SecretPath,
                new HttpRequestException("body with document text", null, HttpStatusCode.TooManyRequests)));

            var attributes = ExceptionSanitizer.ToAttributes(ex);

            Assert.Contains("HTTP 429", (string)attributes["exception.message"]);
            Assert.Equal("System.Net.Http.HttpRequestException", attributes["exception.inner_types"]);
            Assert.DoesNotContain("document text", (string)attributes["exception.stacktrace"]);
        }

        [Fact]
        public void Sanitizer_ClassifiesCancellationEnvironmentAndDefects()
        {
            Assert.Equal(ExceptionDisposition.Ignore, ExceptionSanitizer.Classify(new OperationCanceledException()));
            Assert.Equal(ExceptionDisposition.Ignore, ExceptionSanitizer.Classify(new AggregateException(new TaskCanceledException())));
            Assert.Equal(ExceptionDisposition.Environmental, ExceptionSanitizer.Classify(new HttpRequestException("refused")));
            Assert.Equal(ExceptionDisposition.Environmental, ExceptionSanitizer.Classify(new FileNotFoundException("x", SecretPath)));
            Assert.Equal(ExceptionDisposition.Environmental, ExceptionSanitizer.Classify(new Exception("HTTP 401 Unauthorized")));
            Assert.Equal(ExceptionDisposition.Defect, ExceptionSanitizer.Classify(new NullReferenceException()));
        }

        // ── JobTelemetry ──────────────────────────────────────

        [Fact]
        public void JobSummary_HasOnlyCountsAndClosedLists()
        {
            var options = new CommandLineOptions
            {
                TranslationProvider = "Ollama",
                TargetLanguage = "Klingon de Juana",
                ModelName = "juana-finetune-secreto",
                AdditionalPrompt = "texto privado del prompt",
                GenerateDoc = true,
                SelectedFormat = "docx, pdf, exe",
                DocumentTargets =
                {
                    new DocumentTarget { FilePath = SecretPath, Mode = "image" },
                    new DocumentTarget { FilePath = "/tmp/notas-juana.weird" }
                }
            };
            var manifest = new JobManifest
            {
                Files =
                {
                    new JobFileManifest
                    {
                        SourceFilePath = SecretPath,
                        OriginalFileName = "contrato-confidencial.pdf",
                        Completed = true,
                        Pages = { new JobPageManifest { PageNumber = 1 }, new JobPageManifest { PageNumber = 2, TranslationError = "error con " + SecretPath } }
                    }
                }
            };

            var config = new AppConfig { Provider = "LmStudio", OcrProvider = "http://mi-servidor-privado:8080", TranslationProvider = "Gemini" };

            var attributes = JobTelemetry.Build(options, config, manifest, JobTelemetry.Outcome.Completed, TimeSpan.FromSeconds(12.345));
            string all = string.Join("\n", attributes.Values.Select(v => v.ToString()));

            Assert.Equal("pdf", attributes["job.file_types"]);
            Assert.Equal("docx,other,pdf", attributes["job.output_formats"]);
            Assert.Equal("Custom", attributes["llm.ocr_provider"]);
            Assert.Equal("Ollama", attributes["llm.translation_provider"]);
            Assert.Equal(2L, attributes["job.pages"]);
            Assert.Equal(1L, attributes["job.pages_failed"]);
            Assert.Equal(12.3, attributes["job.duration_s"]);
            Assert.True((bool)attributes["job.image_mode"]);
            foreach (var secret in new[] { "Juana", "juana", "contrato", "Klingon", "finetune", "privado", "mi-servidor" })
            {
                Assert.DoesNotContain(secret, all);
            }
        }

        [Fact]
        public void FileTypes_MapsUnknownExtensionsToOther()
        {
            Assert.Equal("docx,other,pdf", JobTelemetry.FileTypes(new[] { "a.PDF", "b.docx", "c.secreto", "d.pdf" }));
            Assert.Equal("none", JobTelemetry.FileTypes(Array.Empty<string>()));
        }

        // ── Endpoint ──────────────────────────────────────────

        [Fact]
        public void Endpoint_RequiresKeyAndHttpsOrLoopback()
        {
            Assert.Null(TelemetryEndpoint.Create("https://atalaya.fitty.ar", ""));
            Assert.Null(TelemetryEndpoint.Create("http://atalaya.fitty.ar", "atl_x"));
            Assert.Null(TelemetryEndpoint.Create("no es una url", "atl_x"));
            Assert.Equal("https://atalaya.fitty.ar/v1/logs", TelemetryEndpoint.Create("https://atalaya.fitty.ar/", "atl_x")!.LogsUri.ToString());
            Assert.Equal("http://127.0.0.1:4318/v1/logs", TelemetryEndpoint.Create("http://127.0.0.1:4318", "atl_x")!.LogsUri.ToString());
        }

        // ── OTLP/JSON ─────────────────────────────────────────

        [Fact]
        public void Serializer_ProducesOtlpLogsJson()
        {
            var resource = new Dictionary<string, object> { ["service.name"] = "polyglotcli" };
            var record = new TelemetryRecord("job.finished", TelemetrySeverity.Info,
                new Dictionary<string, object> { ["job.pages"] = 3L, ["job.review"] = true, ["job.duration_s"] = 1.5, ["job.outcome"] = "completed" },
                DateTimeOffset.FromUnixTimeMilliseconds(1_700_000_000_000));

            using var doc = JsonDocument.Parse(OtlpJsonSerializer.Serialize(resource, new[] { record }, "1.2.3"));
            var log = doc.RootElement.GetProperty("resourceLogs")[0].GetProperty("scopeLogs")[0].GetProperty("logRecords")[0];

            Assert.Equal("1700000000000000000", log.GetProperty("timeUnixNano").GetString());
            Assert.Equal(9, log.GetProperty("severityNumber").GetInt32());
            Assert.Equal("job.finished", log.GetProperty("eventName").GetString());
            var attrs = log.GetProperty("attributes").EnumerateArray().ToDictionary(a => a.GetProperty("key").GetString()!, a => a.GetProperty("value"));
            Assert.Equal("3", attrs["job.pages"].GetProperty("intValue").GetString());
            Assert.True(attrs["job.review"].GetProperty("boolValue").GetBoolean());
            Assert.Equal(1.5, attrs["job.duration_s"].GetProperty("doubleValue").GetDouble());
        }

        // ── AppTelemetry (de punta a punta contra un servidor local) ──

        [Fact]
        public async Task Disabled_SendsAndQueuesNothing()
        {
            using var server = new CaptureServer();
            var config = new AppConfig { TelemetryEnabled = false };
            try
            {
                AppTelemetry.Initialize(config, Info(), server.Endpoint);

                AppTelemetry.TrackEvent("job.finished");
                AppTelemetry.TrackException(Thrown(() => throw new InvalidOperationException(SecretPath)), "handled");
                await AppTelemetry.FlushAsync();

                Assert.False(AppTelemetry.IsEnabled);
                Assert.Equal(0, AppTelemetry.PendingCount);
                Assert.Empty(server.Bodies);
            }
            finally
            {
                AppTelemetry.ResetForTests();
            }
        }

        [Fact]
        public async Task UnsavedToggle_DoesNotEnable_SavedToggleDoes()
        {
            using var server = new CaptureServer();
            var config = new AppConfig { TelemetryEnabled = false };
            try
            {
                AppTelemetry.Initialize(config, Info(), server.Endpoint);

                config.TelemetryEnabled = true; // interruptor sin guardar
                Assert.False(AppTelemetry.IsEnabled);

                AppTelemetry.OnConfigSaved(new AppConfig { TelemetryEnabled = true }); // otra instancia: no cuenta
                Assert.False(AppTelemetry.IsEnabled);

                AppTelemetry.OnConfigSaved(config);
                Assert.True(AppTelemetry.IsEnabled);

                AppTelemetry.TrackEvent("job.finished", new Dictionary<string, object> { ["job.pages"] = 1L });
                config.TelemetryEnabled = false;
                AppTelemetry.OnConfigSaved(config); // apagado: lo pendiente se descarta
                await AppTelemetry.FlushAsync();

                Assert.Equal(0, AppTelemetry.PendingCount);
                Assert.Empty(server.Bodies);
            }
            finally
            {
                AppTelemetry.ResetForTests();
            }
        }

        [Fact]
        public async Task Enabled_SendsSanitizedPayloadWithKey()
        {
            using var server = new CaptureServer();
            var config = new AppConfig { TelemetryEnabled = true, OcrProvider = "Gemini" };
            try
            {
                AppTelemetry.Initialize(config, Info(), server.Endpoint);
                var ex = Thrown(() => throw new InvalidOperationException("falló " + SecretPath));
                AppTelemetry.TrackException(ex, "handled");
                AppTelemetry.TrackException(ex, "handled"); // misma instancia: una sola vez
                AppTelemetry.TrackException(Thrown(() => throw new OperationCanceledException()), "handled");
                await AppTelemetry.FlushAsync();

                string body = Assert.Single(server.Bodies);
                Assert.Equal("Bearer atl_test", Assert.Single(server.AuthHeaders));
                Assert.DoesNotContain("contrato", body);
                Assert.DoesNotContain("Juana", body);
                Assert.DoesNotContain(Environment.MachineName, body);
                Assert.DoesNotContain(Environment.UserName, body);

                using var doc = JsonDocument.Parse(body);
                var records = doc.RootElement.GetProperty("resourceLogs")[0].GetProperty("scopeLogs")[0].GetProperty("logRecords").EnumerateArray().ToList();
                Assert.Equal(new[] { "app.started", "exception" }, records.Select(r => r.GetProperty("eventName").GetString()));
                Assert.Equal(17, records[1].GetProperty("severityNumber").GetInt32());
            }
            finally
            {
                AppTelemetry.ResetForTests();
            }
        }

        private static TelemetryAppInfo Info() => new("web", "9.9.9", "es");

        private static Exception Thrown(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                return ex;
            }
            throw new InvalidOperationException("La acción no lanzó.");
        }

        /// <summary>Servidor HTTP en loopback que guarda lo recibido en /v1/logs.</summary>
        private sealed class CaptureServer : IDisposable
        {
            private readonly HttpListener _listener = new();
            private readonly CancellationTokenSource _cts = new();

            public List<string> Bodies { get; } = new();
            public List<string> AuthHeaders { get; } = new();
            public TelemetryEndpoint Endpoint { get; }

            public CaptureServer()
            {
                int port = FreePort();
                string prefix = $"http://127.0.0.1:{port}/";
                _listener.Prefixes.Add(prefix);
                _listener.Start();
                Endpoint = TelemetryEndpoint.Create(prefix, "atl_test")!;
                _ = Task.Run(LoopAsync);
            }

            private async Task LoopAsync()
            {
                while (!_cts.IsCancellationRequested)
                {
                    HttpListenerContext ctx;
                    try
                    {
                        ctx = await _listener.GetContextAsync();
                    }
                    catch
                    {
                        return;
                    }
                    using (var reader = new StreamReader(ctx.Request.InputStream, Encoding.UTF8))
                    {
                        string body = await reader.ReadToEndAsync();
                        lock (Bodies)
                        {
                            Bodies.Add(body);
                            AuthHeaders.Add(ctx.Request.Headers["Authorization"] ?? "");
                        }
                    }
                    ctx.Response.StatusCode = ctx.Request.Url!.AbsolutePath == "/v1/logs" ? 200 : 404;
                    ctx.Response.Close();
                }
            }

            private static int FreePort()
            {
                var l = new TcpListener(IPAddress.Loopback, 0);
                l.Start();
                int port = ((IPEndPoint)l.LocalEndpoint).Port;
                l.Stop();
                return port;
            }

            public void Dispose()
            {
                _cts.Cancel();
                _listener.Close();
            }
        }
    }
}
