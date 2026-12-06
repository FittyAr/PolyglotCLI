using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace PolyglotCLI.Telemetry
{
    /// <summary>Cómo tratar una excepción antes de reportarla.</summary>
    public enum ExceptionDisposition
    {
        /// <summary>No se reporta (p. ej. cancelación del usuario).</summary>
        Ignore,
        /// <summary>
        /// Problema del entorno (red, proveedor de IA, clave inválida,
        /// archivos): se registra como WARN, sin abrir incidencia.
        /// </summary>
        Environmental,
        /// <summary>Probable error del programa: abre incidencia.</summary>
        Defect
    }

    /// <summary>
    /// Convierte una excepción en atributos que no revelan nada del
    /// usuario. Se envía SOLO: el tipo de la excepción (y de las internas),
    /// los marcos de la pila (métodos del programa, sin rutas de archivo ni
    /// números de línea) y, como "mensaje", datos técnicos acotados: el
    /// código HTTP y el HRESULT. <b>Nunca</b> se envía
    /// <see cref="Exception.Message"/>: suele contener rutas, nombres de
    /// archivo, URLs o texto devuelto por el proveedor de IA.
    /// </summary>
    public static class ExceptionSanitizer
    {
        private const int MaxFramesPerException = 40;
        private const int MaxInnerExceptions = 4;
        private const int MaxStackLength = 8000;
        private const int FingerprintFrames = 5;

        private static readonly Regex FrameLine = new(@"^\s*at\s+(?<frame>.+?)(?:\s+in\s+.+?:line\s+\d+)?\s*$", RegexOptions.Compiled);
        private static readonly Regex WindowsPath = new(@"[A-Za-z]:\\[^\s()]*", RegexOptions.Compiled);
        private static readonly Regex UnixPath = new(@"(?<![\w.])/(?:[^\s/()]+/)+[^\s/()]*", RegexOptions.Compiled);

        /// <summary>Decide si la excepción se reporta y con qué severidad.</summary>
        public static ExceptionDisposition Classify(Exception ex)
        {
            var chain = Chain(Unwrap(ex)).ToList();
            if (chain.Any(e => e is OperationCanceledException)) return ExceptionDisposition.Ignore;
            if (chain.Any(IsEnvironmental)) return ExceptionDisposition.Environmental;
            return ExceptionDisposition.Defect;
        }

        /// <summary>
        /// Atributos OTel (<c>exception.*</c>) saneados de <paramref name="ex"/>.
        /// </summary>
        public static Dictionary<string, object> ToAttributes(Exception ex)
        {
            var root = Unwrap(ex);
            var chain = Chain(root).Take(MaxInnerExceptions + 1).ToList();

            var attributes = new Dictionary<string, object>
            {
                ["exception.type"] = TypeName(root),
                ["exception.stacktrace"] = BuildStackTrace(chain)
            };

            string descriptor = Descriptor(chain);
            if (descriptor.Length > 0)
            {
                attributes["exception.message"] = descriptor;
            }
            if (chain.Count > 1)
            {
                attributes["exception.inner_types"] = string.Join(" > ", chain.Skip(1).Select(TypeName));
            }
            return attributes;
        }

        /// <summary>
        /// Huella para no reportar mil veces el mismo error en una sesión:
        /// tipo + primeros marcos saneados.
        /// </summary>
        public static string Fingerprint(Exception ex)
        {
            var root = Unwrap(ex);
            return TypeName(root) + "|" + string.Join(";", SanitizedFrames(root.StackTrace).Take(FingerprintFrames));
        }

        /// <summary>
        /// Marcos de pila sin rutas ni números de línea, uno por elemento.
        /// </summary>
        public static IEnumerable<string> SanitizedFrames(string? stackTrace)
        {
            if (string.IsNullOrWhiteSpace(stackTrace)) yield break;
            foreach (var raw in stackTrace.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.TrimStart().StartsWith("---", StringComparison.Ordinal))
                {
                    yield return "--- End of stack trace from previous location ---";
                    continue;
                }
                var match = FrameLine.Match(line);
                if (!match.Success) continue;
                yield return ScrubPaths(match.Groups["frame"].Value);
            }
        }

        private static string BuildStackTrace(List<Exception> chain)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < chain.Count; i++)
            {
                var current = chain[i];
                sb.Append(i == 0 ? TypeName(current) : "--- Caused by: " + TypeName(current) + " ---").Append('\n');
                foreach (var frame in SanitizedFrames(current.StackTrace).Take(MaxFramesPerException))
                {
                    sb.Append("   at ").Append(frame).Append('\n');
                }
                if (sb.Length >= MaxStackLength) break;
            }
            string text = sb.ToString().TrimEnd('\n');
            return text.Length > MaxStackLength ? text[..MaxStackLength] : text;
        }

        /// <summary>
        /// Datos técnicos que ayudan a diagnosticar sin exponer contenido:
        /// código HTTP de respuesta y HRESULT de cada excepción de la cadena.
        /// </summary>
        private static string Descriptor(List<Exception> chain)
        {
            var parts = new List<string>();
            foreach (var e in chain)
            {
                int? status = e switch
                {
                    HttpRequestException hre when hre.StatusCode.HasValue => (int)hre.StatusCode.Value,
                    Microsoft.SemanticKernel.HttpOperationException hoe when hoe.StatusCode.HasValue => (int)hoe.StatusCode.Value,
                    _ => null
                };
                if (status.HasValue) parts.Add($"HTTP {status.Value}");
                if (e is SocketException se) parts.Add($"socket {se.SocketErrorCode}");
            }
            parts.Add($"HResult 0x{chain[0].HResult:X8}");
            return string.Join(", ", parts.Distinct());
        }

        private static bool IsEnvironmental(Exception e) =>
            e is HttpRequestException
            || e is Microsoft.SemanticKernel.HttpOperationException
            || e is SocketException
            || e is TimeoutException
            || e is IOException
            || e is UnauthorizedAccessException
            || LlmClientFactory.IsFatalAuthenticationError(e);

        /// <summary>
        /// Quita envoltorios sin información propia: AggregateException de
        /// una sola interna y TargetInvocationException.
        /// </summary>
        private static Exception Unwrap(Exception ex)
        {
            var current = ex;
            for (int i = 0; i < 8; i++)
            {
                if (current is AggregateException agg && agg.InnerExceptions.Count == 1)
                    current = agg.InnerExceptions[0];
                else if (current is TargetInvocationException tie && tie.InnerException != null)
                    current = tie.InnerException;
                else
                    break;
            }
            return current;
        }

        private static IEnumerable<Exception> Chain(Exception ex)
        {
            for (Exception? e = ex; e != null; e = e.InnerException)
            {
                yield return e;
            }
        }

        private static string TypeName(Exception e) => e.GetType().FullName ?? e.GetType().Name;

        private static string ScrubPaths(string text) =>
            UnixPath.Replace(WindowsPath.Replace(text, "<path>"), "<path>");
    }
}
