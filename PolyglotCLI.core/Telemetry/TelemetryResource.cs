using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using PolyglotCLI.Update;

namespace PolyglotCLI.Telemetry
{
    /// <summary>Datos del host que arranca la telemetría.</summary>
    /// <param name="AppMode">"desktop" (MAUI) o "web" (servidor local).</param>
    /// <param name="Version">Versión de la app, p. ej. "1.2.3".</param>
    /// <param name="UiLanguage">Código del idioma de la interfaz (uno de los soportados, p. ej. "es").</param>
    public sealed record TelemetryAppInfo(string AppMode, string Version, string UiLanguage);

    /// <summary>
    /// Atributos de recurso (comunes a todos los registros). Es una lista
    /// cerrada: versión de la app y del sistema, idioma de la interfaz y
    /// tipo de instalación. No incluye nombre de equipo ni de usuario, ni
    /// ningún identificador persistente: <c>service.instance.id</c> es un
    /// GUID aleatorio nuevo en cada ejecución.
    /// </summary>
    public static class TelemetryResource
    {
        public const string ServiceName = "polyglotcli";

        public static IReadOnlyDictionary<string, object> Build(TelemetryAppInfo info)
        {
            return new Dictionary<string, object>
            {
                ["service.name"] = ServiceName,
                ["service.version"] = info.Version,
                ["service.instance.id"] = Guid.NewGuid().ToString("N"),
                ["deployment.environment.name"] = DeploymentEnvironment,
                ["telemetry.sdk.name"] = "polyglotcli",
                ["telemetry.sdk.language"] = "dotnet",
                ["telemetry.sdk.version"] = info.Version,
                ["os.type"] = OsType(),
                ["os.version"] = Environment.OSVersion.Version.ToString(),
                ["host.arch"] = RuntimeInformation.OSArchitecture.ToString().ToLowerInvariant(),
                ["process.runtime.version"] = Environment.Version.ToString(),
                ["app.mode"] = info.AppMode,
                ["app.install_channel"] = InstallChannel(),
                ["app.ui_language"] = info.UiLanguage
            };
        }

        private static string DeploymentEnvironment =>
#if DEBUG
            "development";
#else
            "production";
#endif

        private static string OsType()
        {
            if (OperatingSystem.IsWindows()) return "windows";
            if (OperatingSystem.IsMacOS()) return "darwin";
            if (OperatingSystem.IsLinux()) return "linux";
            return "other";
        }

        private static string InstallChannel()
        {
            if (InstallEnvironment.IsMsixInstalled) return "store";
            if (InstallEnvironment.IsInnoInstalled) return "installer";
            return "portable";
        }
    }
}
