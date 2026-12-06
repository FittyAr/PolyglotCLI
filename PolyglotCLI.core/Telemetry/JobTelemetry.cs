using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PolyglotCLI.Telemetry
{
    /// <summary>
    /// Resumen anónimo de un trabajo de traducción (evento
    /// <c>job.finished</c>). Solo contadores, duración, banderas y valores de
    /// listas cerradas: tipo de archivo (extensión conocida), formato de
    /// salida y tipo de proveedor de IA. No incluye nombres ni rutas de
    /// archivo, idioma de destino (es texto libre), modelos, URLs, prompts
    /// ni contenido.
    /// </summary>
    public static class JobTelemetry
    {
        public const string EventName = "job.finished";
        public const string OtherValue = "other";
        public const string NoneValue = "none";

        private static readonly HashSet<string> KnownFileTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "pdf", "docx", "doc", "odt", "odf", "txt", "md", "json", "csv", "xml", "html", "htm",
            "jpg", "jpeg", "png", "bmp", "tif", "tiff", "webp", "gif"
        };

        private static readonly HashSet<string> KnownOutputFormats = new(StringComparer.OrdinalIgnoreCase)
        {
            "md", "html", "docx", "odf", "odt", "pdf"
        };

        /// <summary>Resultado del trabajo, tal como se reporta.</summary>
        public static class Outcome
        {
            public const string Completed = "completed";
            public const string CompletedWithErrors = "completed_with_errors";
            public const string Cancelled = "cancelled";
            public const string Error = "error";
        }

        /// <summary>
        /// Registra <c>job.finished</c> si la telemetría está activa. Nunca
        /// lanza: un fallo armando el resumen no debe afectar al trabajo.
        /// </summary>
        public static void Track(CommandLineOptions options, AppConfig config, JobManifest manifest, string outcome, TimeSpan elapsed)
        {
            if (!AppTelemetry.IsEnabled) return;
            try
            {
                AppTelemetry.TrackEvent(EventName, Build(options, config, manifest, outcome, elapsed));
            }
            catch
            {
                // Resumen incompleto: se omite el evento.
            }
        }

        public static Dictionary<string, object> Build(CommandLineOptions options, AppConfig config, JobManifest manifest, string outcome, TimeSpan elapsed)
        {
            var pages = manifest.Files.SelectMany(f => f.Pages).ToList();
            int failedPages = pages.Count(p => p.OcrError != null || p.TranslationError != null || p.ReviewError != null);
            var filePaths = manifest.Files.Count > 0
                ? manifest.Files.Select(f => f.SourceFilePath)
                : options.DocumentTargets.Select(t => t.FilePath);

            return new Dictionary<string, object>
            {
                ["job.outcome"] = outcome,
                ["job.duration_s"] = Math.Round(elapsed.TotalSeconds, 1),
                ["job.files"] = (long)Math.Max(manifest.Files.Count, options.DocumentTargets.Count),
                ["job.files_completed"] = (long)manifest.Files.Count(f => f.Completed),
                ["job.pages"] = (long)pages.Count,
                ["job.pages_failed"] = (long)failedPages,
                ["job.file_types"] = FileTypes(filePaths),
                ["job.image_mode"] = options.DocumentTargets.Any(t => string.Equals(t.Mode, "image", StringComparison.OrdinalIgnoreCase)),
                ["job.resumed"] = !string.IsNullOrEmpty(options.ResumeJobId),
                ["job.transcribe"] = options.Transcribe,
                ["job.translate"] = options.Translate,
                ["job.review"] = options.Verify,
                ["job.output_formats"] = options.GenerateDoc ? OutputFormats(options.SelectedFormat) : NoneValue,
                ["llm.ocr_provider"] = options.Transcribe ? ProviderName(StageProvider(options.OcrProvider, config.OcrProvider, config.Provider)) : NoneValue,
                ["llm.translation_provider"] = options.Translate ? ProviderName(StageProvider(options.TranslationProvider, config.TranslationProvider, config.Provider)) : NoneValue,
                ["llm.review_provider"] = options.Verify ? ProviderName(StageProvider(options.ReviewProvider, config.ReviewProvider, config.Provider)) : NoneValue
            };
        }

        /// <summary>
        /// Proveedor efectivo de una etapa, con la misma precedencia que
        /// LlmClientFactory: opción del trabajo, luego config de la etapa,
        /// luego proveedor general.
        /// </summary>
        private static string? StageProvider(string? fromOptions, string? fromConfig, string? fallback) =>
            !string.IsNullOrWhiteSpace(fromOptions) ? fromOptions
            : !string.IsNullOrWhiteSpace(fromConfig) ? fromConfig
            : fallback;

        /// <summary>
        /// Tipo de proveedor (nombre del enum <see cref="LlmProvider"/>). Un
        /// valor desconocido sale como "Custom", nunca como texto libre.
        /// </summary>
        public static string ProviderName(string? provider) =>
            LlmProviderHelper.ParseProvider(provider).ToString();

        /// <summary>Extensiones conocidas, ordenadas y sin repetir ("docx,pdf").</summary>
        public static string FileTypes(IEnumerable<string> filePaths)
        {
            var types = filePaths
                .Select(p => Path.GetExtension(p ?? string.Empty).TrimStart('.').ToLowerInvariant())
                .Select(ext => KnownFileTypes.Contains(ext) ? ext : OtherValue)
                .Distinct()
                .OrderBy(t => t, StringComparer.Ordinal)
                .ToList();
            return types.Count == 0 ? NoneValue : string.Join(",", types);
        }

        /// <summary>Formatos de salida de la lista conocida ("docx,pdf").</summary>
        public static string OutputFormats(string? selected)
        {
            if (string.IsNullOrWhiteSpace(selected)) return NoneValue;
            var formats = selected
                .Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(f => f.TrimStart('.').ToLowerInvariant())
                .Select(f => KnownOutputFormats.Contains(f) ? f : OtherValue)
                .Distinct()
                .OrderBy(f => f, StringComparer.Ordinal)
                .ToList();
            return formats.Count == 0 ? NoneValue : string.Join(",", formats);
        }
    }
}
