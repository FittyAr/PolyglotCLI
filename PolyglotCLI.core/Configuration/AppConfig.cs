using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using PolyglotCLI.Validation;

namespace PolyglotCLI
{
    public class ProviderConfig
    {
        public string ApiUrl { get; set; } = string.Empty;
        public string? ApiKey { get; set; }
        public bool IsTested { get; set; } = false;
        public List<string> AvailableModels { get; set; } = new List<string>();
    }

    public class AppConfig
    {
        public string Provider { get; set; } = "LmStudio";
        public string OcrProvider { get; set; } = "LmStudio";
        public string TranslationProvider { get; set; } = "LmStudio";
        public string ReviewProvider { get; set; } = "LmStudio";

        public string ApiUrl { get; set; } = LlmProviderHelper.GetDefaultApiUrl(LlmProvider.LmStudio);
        public string? ApiKey { get; set; }
        public Dictionary<string, string> ProviderApiKeys { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, ProviderConfig> ProviderConfigs { get; set; } = new Dictionary<string, ProviderConfig>();

        public ProviderConfig GetProviderConfig(string? providerStr = null)
        {
            string provider = providerStr ?? Provider;
            if (!string.IsNullOrWhiteSpace(provider) && ProviderConfigs.TryGetValue(provider, out var existingConfig))
            {
                if (provider.Equals(Provider, StringComparison.OrdinalIgnoreCase))
                {
                    existingConfig.ApiUrl = ApiUrl;
                    existingConfig.ApiKey = ApiKey;
                }
                return existingConfig;
            }

            var pEnum = LlmProviderHelper.ParseProvider(provider);
            var cfg = new ProviderConfig
            {
                ApiUrl = provider.Equals(Provider, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(ApiUrl)
                    ? ApiUrl
                    : LlmProviderHelper.GetDefaultApiUrl(pEnum),
                ApiKey = GetApiKeyForProvider(provider),
                IsTested = false
            };
            return cfg;
        }

        public void SaveTestedProvider(string providerStr, string apiUrl, string? apiKey, List<string> models)
        {
            if (string.IsNullOrWhiteSpace(providerStr)) return;

            string normalizedProvider = providerStr.Trim();
            SetApiKeyForProvider(normalizedProvider, apiKey);

            if (!ProviderConfigs.TryGetValue(normalizedProvider, out var pCfg))
            {
                pCfg = new ProviderConfig();
                ProviderConfigs[normalizedProvider] = pCfg;
            }

            pCfg.ApiUrl = apiUrl;
            pCfg.ApiKey = apiKey;
            pCfg.IsTested = true;
            pCfg.AvailableModels = models ?? new List<string>();

            if (normalizedProvider.Equals(Provider, StringComparison.OrdinalIgnoreCase))
            {
                ApiUrl = apiUrl;
            }

            Save();
        }

        public List<string> GetModelsForProvider(string? providerStr)
        {
            string provider = providerStr ?? Provider;
            if (!string.IsNullOrWhiteSpace(provider) && ProviderConfigs.TryGetValue(provider, out var pCfg) && pCfg.AvailableModels.Count > 0)
            {
                return pCfg.AvailableModels;
            }

            return new List<string>();
        }

        public List<string> GetTestedProviders()
        {
            var tested = new List<string>();
            foreach (var kvp in ProviderConfigs)
            {
                if (kvp.Value.IsTested && !string.IsNullOrWhiteSpace(kvp.Key))
                {
                    tested.Add(kvp.Key);
                }
            }

            if (tested.Count == 0 && !string.IsNullOrWhiteSpace(Provider))
            {
                tested.Add(Provider);
            }

            return tested.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        public string? GetApiKeyForProvider(string? providerStr = null)
        {
            string provider = providerStr ?? Provider;
            if (!string.IsNullOrWhiteSpace(provider) && ProviderApiKeys.TryGetValue(provider, out string? key) && !string.IsNullOrWhiteSpace(key))
            {
                return key;
            }
            return ApiKey;
        }

        public void SetApiKeyForProvider(string providerStr, string? apiKey)
        {
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                ProviderApiKeys.Remove(providerStr);
            }
            else
            {
                ProviderApiKeys[providerStr] = apiKey.Trim();
            }

            if (providerStr.Equals(Provider, StringComparison.OrdinalIgnoreCase))
            {
                ApiKey = string.IsNullOrWhiteSpace(apiKey) ? null : apiKey.Trim();
            }
        }

        public string? DefaultModel { get; set; }
        public string? DefaultVisionModel { get; set; }
        public string TargetLanguage { get; set; } = "Spanish";
        public string OutputDirectory { get; set; } = "output";
        public string LastScanDirectory { get; set; } = ".";
        public bool Debug { get; set; } = false;
        /// <summary>
        /// Idioma de la interfaz ("en", "es", "pt"…). Vacío o nulo = idioma
        /// de Windows. No afecta al idioma de destino de las traducciones
        /// (<see cref="TargetLanguage"/>).
        /// </summary>
        public string? UiLanguage { get; set; }
        public string? AdditionalPrompt { get; set; }
        public int TranslationTimeoutSeconds { get; set; } = 300;
        public int PromptImproveTimeoutSeconds { get; set; } = 300;
        public int ModelCheckTimeoutSeconds { get; set; } = 5;
        public double Temperature { get; set; } = 0.3;
        public int MaxCharactersPerChunk { get; set; } = 6000;
        public int ChunkOverlapCharacters { get; set; } = 300;
        public bool PreserveFormat { get; set; } = true;
        public bool EnableReview { get; set; } = false;
        public string? ReviewModel { get; set; }
        public int ReviewTimeoutSeconds { get; set; } = 3000;
        public double ReviewTemperature { get; set; } = 0.3;
        public double OcrTemperature { get; set; } = 0.2;
        public int OcrTimeoutSeconds { get; set; } = 300;
        public string OutputFormats { get; set; } = "md";
        public bool SaveMarkdown { get; set; } = true;
        public bool ModuleExtractionEnabled { get; set; } = true;
        public bool ModuleTranslationEnabled { get; set; } = true;
        public bool ModuleReviewEnabled { get; set; } = true;
        public bool ModuleConversionEnabled { get; set; } = true;
        public string? DefaultOutputFormat { get; set; }
        public List<string> SupportedOutputFormats { get; set; } = new List<string> { "html", "docx", "odf", "pdf" };
        public List<string> SupportedInputExtensions { get; set; } = new List<string>
        {
            ".pdf", ".docx", ".doc", ".odt", ".odf", ".txt", ".md",
            ".json", ".csv", ".xml", ".html", ".jpg", ".jpeg", ".png", ".bmp", ".tiff"
        };
        public string LogDirectory { get; set; } = "logs";
        public string LogLevelConsole { get; set; } = "Information";
        public string LogLevelFile { get; set; } = "Debug";

        // --- Actualizaciones automáticas (solo aplica a instalaciones Inno
        //     Setup / .exe; en MSIX lo gestiona Microsoft Store) ---

        /// <summary>
        /// Si está activo, PolyglotCLI consulta periódicamente la última
        /// release de GitHub y notifica al usuario cuando hay una versión
        /// nueva. Por defecto <c>true</c>.
        /// </summary>
        public bool UpdateCheckEnabled { get; set; } = true;

        /// <summary>
        /// Intervalo en horas entre comprobaciones automáticas. Por
        /// defecto 6h (prudente: respeta el rate limit de GitHub sin
        /// molestar al usuario). Valor mínimo 1.
        /// </summary>
        public int UpdateCheckIntervalHours { get; set; } = 6;

        /// <summary>
        /// Marca de tiempo (UTC) de la última comprobación de updates.
        /// Se persiste en <c>config.json</c> para que la próxima ejecución
        /// sepa cuánto tiempo ha pasado desde el último check sin
        /// pegarle a la API innecesariamente.
        /// </summary>
        public DateTime? LastUpdateCheckUtc { get; set; }

        /// <summary>
        /// Versión a la que el usuario eligió <i>recordar</i> la
        /// actualización (p.ej. "1.2.0") para que no le vuelva a salir
        /// el aviso en próximos arranques. <c>null</c> = no ignorar
        /// ninguna.
        /// </summary>
        public string? DismissedUpdateVersion { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        public string? LoadedFromPath { get; set; }

        /// <summary>
        /// UTC en que la migración del árbol legacy
        /// (<c>%AppData%\PolyglotCLI\</c> →
        /// <c>%AppData%\FittyAr\PolyglotCLI\</c>) corrió por
        /// última vez. Null si nunca migró. La UI lo usa para
        /// mostrar un aviso en la pestaña About: las API keys del
        /// config viejo se descartaron y hay que re-ingresarlas.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public DateTime? LastMigrationUtc { get; private set; }

        /// <summary>
        /// Si el usuario cerró (X) el aviso de migración en la
        /// pantalla de Configuración. Persistido para que el
        /// banner no vuelva a aparecer en próximos arranques:
        /// la migración ya pasó una vez, no tiene sentido
        /// recordarla eternamente.
        /// </summary>
        public bool DismissedMigrationNotice { get; set; } = false;

        /// <summary>
        /// Si el usuario cerró (X) el aviso informativo sobre
        /// el cifrado DPAPI de las API keys. Persistido para
        /// que el banner no le aparezca en cada ingreso a la
        /// pantalla de Configuración.
        /// </summary>
        public bool DismissedDpapiNotice { get; set; } = false;

        /// <summary>
        /// PR 4 del input-validation-plan: si está activo, las
        /// operaciones con input inválido NO proceden: el
        /// usuario ve un error claro y debe corregir el
        /// config antes de reintentar. Default <c>false</c>
        /// para mantener retrocompat: por default, los inputs
        /// inválidos solo se loguean como warning (PR 2) y la
        /// UI muestra notifications informativas (PR 3).
        ///
        /// <para>Para activarlo: editar config.json y poner
        /// <c>"StrictValidation": true</c>, o marcarlo en la
        /// UI cuando esté disponible.</para>
        /// </summary>
        public bool StrictValidation { get; set; } = false;

        /// <summary>
        /// Telemetría anónima (informes de errores y estadísticas de uso
        /// hacia Atalaya). <b>Apagada por defecto</b>: solo se envía algo si
        /// el usuario la activa. Ver PolyglotCLI.Telemetry.AppTelemetry y
        /// docs/PRIVACY.md para la lista exacta de datos.
        /// </summary>
        public bool TelemetryEnabled { get; set; } = false;

        /// <summary>
        /// Si ya se le preguntó al usuario por la telemetría (aviso de primer
        /// uso). Persistido para no volver a preguntar; la opción queda
        /// siempre disponible en Configuración → Avanzado.
        /// </summary>
        public bool TelemetryConsentAsked { get; set; } = false;

        /// <summary>
        /// True si el caller quiere usar el config del project tree
        /// (currentDir/baseDir) en lugar del canónico en %AppData%.
        /// Útil para desarrollo. Se activa con la env var
        /// <c>POLYGLOTCLI_USE_PROJECT_CONFIG</c> con valor "1" o
        /// "true" (case-insensitive). Activar este flag es un
        /// <strong>downgrade de seguridad</strong>: un
        /// <c>config.json</c> plantado en el directorio de trabajo
        /// va a ganar por sobre el config del usuario. La UI muestra
        /// un banner cuando está activo.
        /// </summary>
        public static bool UseProjectConfig
        {
            get
            {
                string? v = Environment.GetEnvironmentVariable("POLYGLOTCLI_USE_PROJECT_CONFIG");
                if (string.IsNullOrEmpty(v)) return false;
                v = v.Trim();
                return string.Equals(v, "1", StringComparison.Ordinal)
                    || string.Equals(v, "true", StringComparison.OrdinalIgnoreCase);
            }
        }

        [System.Text.Json.Serialization.JsonIgnore]
        public string AbsoluteOutputDirectory => GetSafeOutputDirectory(OutputDirectory);

        public static bool IsPathInsideProgramFiles(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            try
            {
                string fullPath = Path.GetFullPath(path);
                var pathsToCheck = new List<string>();

                if (OperatingSystem.IsWindows())
                {
                    string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                    if (!string.IsNullOrEmpty(pf)) pathsToCheck.Add(pf);

                    string pfx86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
                    if (!string.IsNullOrEmpty(pfx86)) pathsToCheck.Add(pfx86);
                }

                // Check if the application base directory is in Program Files
                string baseDir = AppContext.BaseDirectory;
                if (!string.IsNullOrEmpty(baseDir) && baseDir.Contains("Program Files", StringComparison.OrdinalIgnoreCase))
                {
                    pathsToCheck.Add(baseDir);
                }

                foreach (var p in pathsToCheck)
                {
                    if (IsSameOrInside(fullPath, p))
                    {
                        return true;
                    }
                }
            }
            catch
            {
                // Fallback
            }
            return false;
        }

        /// <summary>
        /// True si <paramref name="path"/> cae en una ubicación de sólo
        /// lectura para el usuario: Program Files (ver
        /// <see cref="IsPathInsideProgramFiles"/>) o la carpeta del
        /// ejecutable (<see cref="Environment.ProcessPath"/>), que en
        /// MSIX/Program Files no es escribible y en instalaciones
        /// portables se pierde al actualizar.
        /// </summary>
        public static bool IsPathInsideReadOnlyLocation(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            if (IsPathInsideProgramFiles(path)) return true;
            try
            {
                string fullPath = Path.GetFullPath(path);
                string? exeDir = string.IsNullOrEmpty(Environment.ProcessPath)
                    ? null
                    : Path.GetDirectoryName(Environment.ProcessPath);
                if (!string.IsNullOrEmpty(exeDir) && IsSameOrInside(fullPath, exeDir))
                {
                    return true;
                }
            }
            catch
            {
                // Path malformado: lo tratamos como no read-only y deja
                // que el caller falle al usarlo.
            }
            return false;
        }

        /// <summary>
        /// Comparación de prefijo consciente de separadores: evita que
        /// "C:\Program FilesX" se considere dentro de "C:\Program Files".
        /// </summary>
        private static bool IsSameOrInside(string fullPath, string root)
        {
            string normalizedRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return string.Equals(fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), normalizedRoot, StringComparison.OrdinalIgnoreCase)
                || fullPath.StartsWith(normalizedRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }

        public static string GetSafeOutputDirectory(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return GetDefaultOutputDirectory();
            }

            // Las rutas relativas se resuelven contra la carpeta de salida
            // por defecto (Documentos\PolyglotCLI), nunca contra
            // AppContext.BaseDirectory (de sólo lectura en MSIX).
            string fullPath = Path.IsPathRooted(path)
                ? path
                : Path.GetFullPath(Path.Combine(GetDefaultOutputDirectory(), path));

            if (IsPathInsideReadOnlyLocation(fullPath))
            {
                return GetDefaultOutputDirectory();
            }

            return fullPath;
        }

        /// <summary>
        /// Carpeta por defecto para salidas (markdown, docx, exports):
        /// Documentos\PolyglotCLI. Se usa Documentos (y no AppData)
        /// porque MSIX no la virtualiza y el usuario la encuentra sin
        /// buscar carpetas ocultas. Si el sistema no expone Documentos
        /// (cuentas de servicio), se cae a {AppData}\FittyAr\PolyglotCLI\output.
        /// </summary>
        public static string GetDefaultOutputDirectory()
        {
            string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (!string.IsNullOrEmpty(documents))
            {
                return Path.Combine(documents, "PolyglotCLI");
            }
            if (OperatingSystem.IsWindows())
            {
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                return Path.Combine(appData, "FittyAr", "PolyglotCLI", "output");
            }
            return Path.Combine(AppContext.BaseDirectory, "output");
        }

        public static string GetDefaultConfigPath()
        {
            if (OperatingSystem.IsWindows())
            {
                // Estructura {desarrollador}\{programa}: el árbol
                // del usuario queda aislado bajo "FittyAr\PolyglotCLI"
                // en lugar de plantar la app directo en AppData\Roaming.
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                string dir = Path.Combine(appData, "FittyAr", "PolyglotCLI");
                // Migración one-shot desde el árbol viejo
                // (AppData\Roaming\PolyglotCLI) — preserva logs/jobs
                // existentes y resetea config.json a un estado blanco.
                // Solo aplica en AppData: si el caller está usando
                // project config (POLYGLOTCLI_USE_PROJECT_CONFIG=1),
                // no tocamos el árbol del usuario.
                if (!UseProjectConfig)
                {
                    MigrateLegacyAppDataIfNeeded();
                }
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                return Path.Combine(dir, "config.json");
            }
            return Path.Combine(AppContext.BaseDirectory, "config.json");
        }

        /// <summary>
        /// Migra los datos del usuario desde el árbol legacy
        /// <c>%AppData%\PolyglotCLI\</c> al nuevo
        /// <c>%AppData%\FittyAr\PolyglotCLI\</c>. Mueve todo el
        /// contenido EXCEPTO <c>config.json</c> (que se descarta
        /// intencionalmente para que el nuevo arranque con un
        /// config "blanco" sin keys ni paths personalizados).
        /// Idempotente: usa un archivo marker <c>.migrated</c> en
        /// la nueva ubicación.
        /// </summary>
        /// <param name="appDataOverride">
        /// Solo para tests: si se pasa, se usa como raíz en lugar
        /// de <see cref="Environment.SpecialFolder.ApplicationData"/>.
        /// En producción, dejar null.
        /// </param>
        public static void MigrateLegacyAppDataIfNeeded(string? appDataOverride = null)
        {
            if (!OperatingSystem.IsWindows()) return;

            string appData = appDataOverride
                ?? Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string oldDir = Path.Combine(appData, "PolyglotCLI");
            string newDir = Path.Combine(appData, "FittyAr", "PolyglotCLI");
            string marker = Path.Combine(newDir, ".migrated");
            // Lock file: evita que dos procesos corran la migración
            // en paralelo. Mientras exista, otro Load() ve que la
            // migración está en curso y sale. Lo abrimos con
            // FileShare.None para que sea exclusivo en Windows.
            string lockPath = Path.Combine(newDir, ".migrating");

            // Idempotencia: si ya corrió, no hace nada.
            if (File.Exists(marker)) return;

            // Lock atómico: intentar crear .migrating. Si ya existe
            // (otro proceso está migrando), salimos silenciosamente —
            // cuando el otro termine escribirá .migrated y el próximo
            // Load verá el marker.
            try
            {
                Directory.CreateDirectory(newDir);
                using (new FileStream(lockPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    // Sólo seguimos si pudimos tomar el lock.
                    PerformMigration(oldDir, newDir, marker);
                }
            }
            catch (IOException)
            {
                // .migrating ya existe: otro proceso está migrando.
                // No es error, sólo salimos.
                return;
            }
            catch (Exception ex)
            {
                AppLogger.Error($"Migración de AppData falló: {ex.Message}", ex);
            }
            finally
            {
                // Limpiar el lock file siempre (exista o no el
                // marker). Si PerformMigration escribió el marker,
                // la próxima entrada sale por el check de marker; si
                // no lo escribió (fallo parcial), el próximo Load va
                // a re-intentar.
                try { if (File.Exists(lockPath)) File.Delete(lockPath); }
                catch { /* best effort */ }
            }
        }

        /// <summary>
        /// Lógica interna de la migración, separada para que el caller
        /// (MigrateLegacyAppDataIfNeeded) maneje el lock file. Trackea
        /// cuántos archivos fallaron al moverse: si alguno falló, no
        /// escribe el marker, así el próximo Load re-intenta.
        /// </summary>
        private static void PerformMigration(string oldDir, string newDir, string marker)
        {
            int moveFailures = 0;
            int secureDeleteFailures = 0;

            try
            {
                Directory.CreateDirectory(newDir);

                if (Directory.Exists(oldDir))
                {
                    AppLogger.Info($"Migrando datos de {oldDir} → {newDir} (config.json se descarta a propósito).");

                    // Mover todo lo del viejo al nuevo, EXCEPTO
                    // config.json (que contiene info personal del
                    // usuario: keys, paths, etc. — debe quedar
                    // blanco en el destino).
                    foreach (var srcPath in Directory.EnumerateFiles(oldDir, "*", SearchOption.AllDirectories))
                    {
                        string rel = Path.GetRelativePath(oldDir, srcPath);

                        if (string.Equals(rel, "config.json", StringComparison.OrdinalIgnoreCase))
                        {
                            // Borrado seguro: sobreescribimos con
                            // bytes aleatorios (3 pases) antes del
                            // Delete. File.Delete sólo quita la
                            // entrada del filesystem — los datos
                            // quedarían en el disco, recuperables
                            // con herramientas forenses. En SSD es
                            // best-effort por wear-leveling, pero
                            // sube la barra sobre el default.
                            try
                            {
                                SecureDeleteFile(srcPath);
                            }
                            catch (Exception ex)
                            {
                                secureDeleteFailures++;
                                AppLogger.Warn($"Migración: no se pudo borrar config.json viejo de forma segura: {ex.Message}");
                            }
                            continue;
                        }

                        string destPath = Path.Combine(newDir, rel);
                        string? destDir = Path.GetDirectoryName(destPath);
                        if (!string.IsNullOrEmpty(destDir)) Directory.CreateDirectory(destDir);
                        try
                        {
                            // Si el destino ya existe (caso raro de
                            // migración parcial previa), no pisamos.
                            if (File.Exists(destPath)) continue;
                            File.Move(srcPath, destPath);
                        }
                        catch (Exception ex)
                        {
                            moveFailures++;
                            AppLogger.Warn($"Migración: no se pudo mover {rel}: {ex.Message}");
                        }
                    }

                    // Limpiar subdirectorios vacíos del viejo.
                    try
                    {
                        foreach (var dir in Directory.EnumerateDirectories(oldDir, "*", SearchOption.AllDirectories)
                                                     .OrderByDescending(d => d.Length))
                        {
                            if (!Directory.EnumerateFileSystemEntries(dir).Any())
                            {
                                try { Directory.Delete(dir); } catch { /* best effort */ }
                            }
                        }
                        if (Directory.Exists(oldDir) && !Directory.EnumerateFileSystemEntries(oldDir).Any())
                        {
                            try { Directory.Delete(oldDir); } catch { /* best effort */ }
                        }
                    }
                    catch (Exception ex)
                    {
                        AppLogger.Warn($"Migración: limpieza del árbol viejo falló: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.Error($"Migración de AppData falló: {ex.Message}", ex);
                // Re-tiramos para que el caller no escriba el marker.
                throw;
            }

            // Sólo escribimos el marker si NO hubo fallos. Si algo
            // falló, el próximo Load re-intenta (lock file + marker
            // se borran en el finally del caller).
            if (moveFailures > 0)
            {
                AppLogger.Warn($"Migración: {moveFailures} archivo(s) no se pudieron mover. Se re-intentará en el próximo arranque.");
                return;
            }
            if (secureDeleteFailures > 0)
            {
                AppLogger.Warn($"Migración: {secureDeleteFailures} archivo(s) no se pudieron borrar de forma segura. Se re-intentará en el próximo arranque.");
                return;
            }

            // Marker: garantiza que no volvemos a migrar.
            File.WriteAllText(marker, DateTime.UtcNow.ToString("O"));
        }

        /// <summary>
        /// Sobreescribe el archivo con bytes aleatorios (3 pases) y
        /// luego lo borra. Best-effort en SSD por wear-leveling: los
        /// datos pueden seguir siendo recuperables a nivel físico,
        /// pero el File.Delete normal deja los datos literalmente
        /// intactos en el bloque. Esto al menos fuerza al filesystem
        /// a re-escribir las páginas.
        /// </summary>
        private static void SecureDeleteFile(string path)
        {
            const int passes = 3;
            const int bufferSize = 4096;

            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Write, FileShare.None))
            {
                long len = fs.Length;
                if (len == 0)
                {
                    // Archivo vacío: nada que sobreescribir, sólo
                    // borrar.
                    fs.Close();
                    File.Delete(path);
                    return;
                }

                var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
                var buf = new byte[bufferSize];
                for (int p = 0; p < passes; p++)
                {
                    fs.Position = 0;
                    long remaining = len;
                    while (remaining > 0)
                    {
                        int chunk = (int)Math.Min(remaining, buf.Length);
                        rng.GetBytes(buf, 0, chunk);
                        fs.Write(buf, 0, chunk);
                        remaining -= chunk;
                    }
                    fs.Flush(flushToDisk: true);
                }
            }
            File.Delete(path);
        }

        public static AppConfig Load(string? configPath = null)
        {
            string resolvedPath;

            if (configPath != null)
            {
                resolvedPath = configPath;
            }
            else
            {
                // Por defecto SOLO se usa el config canónico en AppData.
                // Un config.json en el directorio de trabajo o junto al
                // binario únicamente se consulta si el desarrollador lo
                // pidió explícitamente con POLYGLOTCLI_USE_PROJECT_CONFIG=1:
                // de lo contrario, un config.json plantado en el CWD
                // ganaría en el primer arranque (sin config en AppData).
                string appDataConfig = GetDefaultConfigPath();
                resolvedPath = appDataConfig;

                if (UseProjectConfig)
                {
                    string currentDirConfig = Path.Combine(Directory.GetCurrentDirectory(), "config.json");
                    string baseDirConfig = Path.Combine(AppContext.BaseDirectory, "config.json");

                    if (File.Exists(currentDirConfig) && !IsPathInsideProgramFiles(currentDirConfig))
                    {
                        resolvedPath = currentDirConfig;
                    }
                    else if (File.Exists(baseDirConfig))
                    {
                        resolvedPath = baseDirConfig;
                    }
                }
            }

            string savePath = resolvedPath;
            if (IsPathInsideProgramFiles(resolvedPath))
            {
                savePath = GetDefaultConfigPath();
            }

            AppConfig config;
            if (!File.Exists(resolvedPath))
            {
                config = new AppConfig();
                config.LoadedFromPath = savePath;
                config.LastMigrationUtc = ReadMigrationTimestamp();
                return config;
            }

            try
            {
                string jsonString = File.ReadAllText(resolvedPath);
                config = JsonSerializer.Deserialize<AppConfig>(jsonString) ?? new AppConfig();
                // Descifra los campos sensibles (ApiKey, ProviderApiKeys[*],
                // ProviderConfigs[*].ApiKey) que quedaron cifrados en el
                // último Save. Si todavía no había ninguno cifrado
                // (migración desde config antiguo), Unprotect es no-op.
                //
                // CA1416: SecureField está marcado [SupportedOSPlatform
                // ("windows")] (usa DPAPI), pero UnprotectInPlace degrada
                // a no-op en otras plataformas vía los catch internos de
                // Unprotect — el comportamiento es seguro en todos los
                // OS, así que suprimimos el warning.
#pragma warning disable CA1416
                SecureField.UnprotectInPlace(config);
#pragma warning restore CA1416
            }
            catch (Exception ex)
            {
                // El config está corrupto: antes de caer a defaults (que el
                // próximo Save escribiría encima) guardamos una copia para
                // que el usuario pueda recuperar sus ajustes a mano.
                string? backupPath = BackupCorruptConfig(resolvedPath);
                AppLogger.Warn(
                    $"AppConfig: no se pudo leer '{resolvedPath}', se usan valores por defecto. " +
                    $"Copia del archivo original: '{backupPath ?? "(no se pudo crear)"}'. Error: {ex.Message}");
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"Warning: Failed to load config.json, using defaults. Error: {ex.Message}");
                Console.ResetColor();
                config = new AppConfig();
            }

            config.LoadedFromPath = savePath;
            config.LastMigrationUtc = ReadMigrationTimestamp();
            return config;
        }

        /// <summary>
        /// Lee el timestamp de la última migración del árbol legacy,
        /// si existe. Null si nunca migró.
        /// </summary>
        /// <param name="appDataOverride">
        /// Solo para tests: si se pasa, se usa como raíz en lugar
        /// de <see cref="Environment.SpecialFolder.ApplicationData"/>.
        /// En producción, dejar null.
        /// </param>
        public static DateTime? ReadMigrationTimestamp(string? appDataOverride = null)
        {
            if (!OperatingSystem.IsWindows()) return null;
            try
            {
                string appData = appDataOverride
                    ?? Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                string marker = Path.Combine(appData, "FittyAr", "PolyglotCLI", ".migrated");
                if (!File.Exists(marker)) return null;
                string text = File.ReadAllText(marker);
                if (DateTime.TryParse(text, null,
                    System.Globalization.DateTimeStyles.RoundtripKind, out var dt))
                {
                    return dt;
                }
            }
            catch
            {
                // No hacer nada: el marker es best-effort, no debe
                // romper el Load.
            }
            return null;
        }

        // Lock de escritura: el bloque try/finally de Save() deja
        // AppConfig.ApiKey y los ProviderApiKeys / ProviderConfigs[*]
        // .ApiKey CIFRADOS en memoria entre ProtectInPlace y
        // UnprotectInPlace. Sin este lock, una llamada concurrente
        // (típico en Blazor Server con un AppConfig singleton) desde
        // otro thread podría leer esos valores cifrados y mandarlos
        // al LLM como "API key" → 401. Static para que un lock
        // tomado en una instancia también proteja a las demás (son
        // singletons en DI, pero igual).
        private static readonly object _saveLock = new();

        public void Save(string? configPath = null)
        {
            // ── Validación defensiva (PR 2 + 4) ─────────────────
            // Validamos los campos user-controlled antes de
            // persistir. Si StrictValidation está activo
            // (PR 4), tira excepción cuando hay issues. Si no
            // (PR 2, default), solo loguea: mantener
            // retrocompat con configs "raros pero válidos".
            ValidateAndLog("AppConfig.Save", this);

            configPath ??= LoadedFromPath ?? GetDefaultConfigPath();

            // Se cifra y serializa una COPIA profunda: la instancia viva
            // (singleton en Blazor) nunca pasa por un estado cifrado, así
            // que lectores concurrentes jamás ven ciphertext como "API key".
            // El lock sólo serializa escrituras concurrentes al archivo.
            lock (_saveLock)
            {
                string? tmpPath = null;
                try
                {
                    var snapshot = Clone();
                    // CA1416: ver nota en Load(). SecureField está marcado
                    // [SupportedOSPlatform("windows")] pero los métodos
                    // internos degradan en no-Windows (Protect devuelve
                    // plaintext) — el comportamiento es seguro en todos los OS.
#pragma warning disable CA1416
                    SecureField.ProtectInPlace(snapshot);
#pragma warning restore CA1416

                    string jsonString = JsonSerializer.Serialize(snapshot, IndentedJsonOptions);
                    // Escritura atómica: .tmp en la misma carpeta + File.Replace
                    // (atómico en NTFS). O se ve la versión vieja o la nueva,
                    // nunca un archivo trunco.
                    string dir = Path.GetDirectoryName(configPath) ?? ".";
                    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                    tmpPath = Path.Combine(dir, $".{Path.GetFileName(configPath)}.{Guid.NewGuid():N}.tmp");
                    File.WriteAllText(tmpPath, jsonString);
                    if (File.Exists(configPath))
                    {
                        File.Replace(tmpPath, configPath, destinationBackupFileName: null);
                    }
                    else
                    {
                        File.Move(tmpPath, configPath);
                    }
                    tmpPath = null;

                    // La telemetría sigue el valor GUARDADO de
                    // TelemetryEnabled, no el interruptor sin guardar.
                    Telemetry.AppTelemetry.OnConfigSaved(this);
                }
                catch (Exception ex)
                {
                    AppLogger.Error($"AppConfig: no se pudo guardar '{configPath}': {ex.Message}", ex);
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine($"Warning: Failed to save config.json. Error: {ex.Message}");
                    Console.ResetColor();
                }
                finally
                {
                    // Si la escritura falló a mitad, no dejamos el .tmp huérfano.
                    if (tmpPath != null)
                    {
                        try { if (File.Exists(tmpPath)) File.Delete(tmpPath); }
                        catch { /* best effort */ }
                    }
                }
            }
        }

        private static readonly JsonSerializerOptions IndentedJsonOptions = new() { WriteIndented = true };

        /// <summary>
        /// Copia profunda de la configuración (vía round-trip JSON). Los
        /// secretos quedan en claro en la copia, igual que en memoria.
        /// Úsese para obtener una configuración por-ejecución que se pueda
        /// mutar sin afectar al singleton compartido.
        /// </summary>
        public AppConfig Clone()
        {
            string json;
            lock (_saveLock)
            {
                json = JsonSerializer.Serialize(this);
            }
            var copy = JsonSerializer.Deserialize<AppConfig>(json) ?? new AppConfig();
            copy.LoadedFromPath = LoadedFromPath;
            copy.LastMigrationUtc = LastMigrationUtc;
            return copy;
        }

        /// <summary>
        /// Copia profunda SIN secretos (ApiKey, ProviderApiKeys,
        /// ProviderConfigs[*].ApiKey vacíos). Es la que se persiste en la
        /// carpeta de cada trabajo y viaja en los paquetes .zpg.
        /// </summary>
        public AppConfig CloneWithoutSecrets()
        {
            var copy = Clone();
            copy.ApiKey = null;
            copy.ProviderApiKeys = new Dictionary<string, string>();
            foreach (var pc in copy.ProviderConfigs.Values)
            {
                if (pc != null) pc.ApiKey = null;
            }
            copy.LoadedFromPath = null;
            return copy;
        }

        /// <summary>
        /// Guarda una copia del config ilegible como
        /// <c>config.json.corrupt-{timestamp}</c> junto al original.
        /// Devuelve la ruta de la copia o null si no se pudo crear.
        /// </summary>
        private static string? BackupCorruptConfig(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                string backup = $"{path}.corrupt-{DateTime.Now:yyyyMMdd_HHmmss}";
                File.Copy(path, backup, overwrite: true);
                return backup;
            }
            catch (Exception ex)
            {
                AppLogger.Warn($"AppConfig: no se pudo respaldar el config corrupto '{path}': {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Recarga desde disco TODOS los ajustes persistibles (propiedades
        /// públicas con getter y setter público que no están marcadas
        /// <see cref="System.Text.Json.Serialization.JsonIgnoreAttribute"/>).
        /// Así un ajuste nuevo no queda fuera por olvidarse de listarlo acá.
        /// </summary>
        public void Reload()
        {
            var fresh = Load(LoadedFromPath);
            foreach (var prop in typeof(AppConfig).GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
            {
                if (!prop.CanRead || prop.SetMethod == null || !prop.SetMethod.IsPublic) continue;
                if (prop.GetIndexParameters().Length > 0) continue;
                if (Attribute.IsDefined(prop, typeof(System.Text.Json.Serialization.JsonIgnoreAttribute))) continue;
                prop.SetValue(this, prop.GetValue(fresh));
            }

            // Normalizaciones históricas: los providers por etapa heredan
            // el global si vienen vacíos; los diccionarios nunca son null.
            OcrProvider = string.IsNullOrWhiteSpace(OcrProvider) ? Provider : OcrProvider;
            TranslationProvider = string.IsNullOrWhiteSpace(TranslationProvider) ? Provider : TranslationProvider;
            ReviewProvider = string.IsNullOrWhiteSpace(ReviewProvider) ? Provider : ReviewProvider;
            ProviderApiKeys ??= new Dictionary<string, string>();
            ProviderConfigs ??= new Dictionary<string, ProviderConfig>();
        }

        public void SavePresets(
            string lastScanDirectory,
            string? additionalPrompt,
            bool enableReview,
            bool generateDoc,
            string? selectedFormat)
        {
            LastScanDirectory = lastScanDirectory;
            AdditionalPrompt = additionalPrompt;
            EnableReview = enableReview;

            string? selectedFmt = selectedFormat?.Trim().ToLowerInvariant();
            DefaultOutputFormat = generateDoc && !string.IsNullOrEmpty(selectedFmt) ? selectedFmt : null;

            var outputFormats = new List<string>();
            if (SaveMarkdown) outputFormats.Add("md");
            if (generateDoc && !string.IsNullOrEmpty(selectedFmt)) outputFormats.Add(selectedFmt);
            if (outputFormats.Count == 0) outputFormats.Add("md");
            OutputFormats = string.Join(",", outputFormats);

            Save();
        }

        public void UpdateAndSaveSettings(
            string provider,
            string apiUrl,
            string? apiKey,
            int modelCheckTimeoutSeconds,
            string outputDirectory,
            bool debug,
            string? defaultVisionModel,
            double ocrTemperature,
            int ocrTimeoutSeconds,
            string? defaultModel,
            string targetLanguage,
            double temperature,
            int maxCharactersPerChunk,
            int chunkOverlapCharacters,
            bool preserveFormat,
            int translationTimeoutSeconds,
            bool enableReview,
            string? reviewModel,
            double reviewTemperature,
            int reviewTimeoutSeconds,
            bool saveMarkdown,
            string? defaultOutputFormat)
        {
            Provider = string.IsNullOrWhiteSpace(provider) ? "LmStudio" : provider.Trim();
            ApiUrl = apiUrl;
            SetApiKeyForProvider(Provider, apiKey);
            ModelCheckTimeoutSeconds = modelCheckTimeoutSeconds;
            OutputDirectory = outputDirectory;
            Debug = debug;

            DefaultVisionModel = string.IsNullOrWhiteSpace(defaultVisionModel) ? null : defaultVisionModel.Trim();
            OcrTemperature = ocrTemperature;
            OcrTimeoutSeconds = ocrTimeoutSeconds;

            DefaultModel = string.IsNullOrWhiteSpace(defaultModel) ? null : defaultModel.Trim();
            TargetLanguage = targetLanguage;
            Temperature = temperature;
            MaxCharactersPerChunk = maxCharactersPerChunk;
            ChunkOverlapCharacters = chunkOverlapCharacters;
            PreserveFormat = preserveFormat;
            TranslationTimeoutSeconds = translationTimeoutSeconds;

            EnableReview = enableReview;
            ReviewModel = string.IsNullOrWhiteSpace(reviewModel) ? null : reviewModel.Trim();
            ReviewTemperature = reviewTemperature;
            ReviewTimeoutSeconds = reviewTimeoutSeconds;

            SaveMarkdown = saveMarkdown;
            string? selectedFmt = defaultOutputFormat?.Trim().ToLowerInvariant() ?? "none";
            DefaultOutputFormat = selectedFmt == "none" ? null : selectedFmt;

            var selectedFormats = new List<string>();
            if (SaveMarkdown) selectedFormats.Add("md");
            if (!string.IsNullOrEmpty(DefaultOutputFormat)) selectedFormats.Add(DefaultOutputFormat);
            if (selectedFormats.Count == 0) selectedFormats.Add("md");
            OutputFormats = string.Join(",", selectedFormats);

            Save();
        }

        /// <summary>
        /// Helper estático de validación defensiva (PR 2 del plan
        /// docs/input-validation-plan.md). Recorre los campos
        /// user-controlled de <see cref="AppConfig"/> y loguea
        /// warnings por cada uno que falle validación. NO
        /// rechaza el save: mantener retrocompat. El caller
        /// decide qué hacer (en general: seguir, y arreglar el
        /// config en el próximo Save manual del usuario).
        ///
        /// <para>PR 4: si <see cref="StrictValidation"/> está
        /// activo, tira <see cref="InvalidOperationException"/>
        /// con la lista de issues cuando hay alguno. Eso le
        /// permite al power user activar "modo paranoico" sin
        /// que se rompa el upgrade de nadie (default off).</para>
        /// </summary>
        public static void ValidateAndLog(string context, AppConfig cfg)
        {
            if (cfg == null) return;

            var issues = new List<string>();

            // ── URLs ──
            var urlResult = NetworkUrlValidator.SanitizeApiUrl(cfg.ApiUrl);
            if (!urlResult.IsValid)
            {
                var msg = $"ApiUrl inválida: {urlResult.FirstError} (valor: '{cfg.ApiUrl}')";
                issues.Add(msg);
                AppLogger.Warn($"{context}: {msg}");
            }

            // ── Paths ──
            var pathResult = FileSystemPathValidator.SanitizeDirectoryPath(cfg.OutputDirectory);
            if (!pathResult.IsValid)
            {
                var msg = $"OutputDirectory inválida: {pathResult.FirstError} (valor: '{cfg.OutputDirectory}')";
                issues.Add(msg);
                AppLogger.Warn($"{context}: {msg}");
            }

            pathResult = FileSystemPathValidator.SanitizeDirectoryPath(cfg.LastScanDirectory);
            if (!pathResult.IsValid)
            {
                var msg = $"LastScanDirectory inválida: {pathResult.FirstError} (valor: '{cfg.LastScanDirectory}')";
                issues.Add(msg);
                AppLogger.Warn($"{context}: {msg}");
            }

            pathResult = FileSystemPathValidator.SanitizeDirectoryPath(cfg.LogDirectory);
            if (!pathResult.IsValid)
            {
                var msg = $"LogDirectory inválida: {pathResult.FirstError} (valor: '{cfg.LogDirectory}')";
                issues.Add(msg);
                AppLogger.Warn($"{context}: {msg}");
            }

            // ── Model names ──
            if (!string.IsNullOrEmpty(cfg.DefaultModel))
            {
                var modelResult = ModelNameValidator.SanitizeModelName(cfg.DefaultModel);
                if (!modelResult.IsValid)
                {
                    var msg = $"DefaultModel inválido: {modelResult.FirstError}";
                    issues.Add(msg);
                    AppLogger.Warn($"{context}: {msg}");
                }
            }
            if (!string.IsNullOrEmpty(cfg.DefaultVisionModel))
            {
                var modelResult = ModelNameValidator.SanitizeModelName(cfg.DefaultVisionModel);
                if (!modelResult.IsValid)
                {
                    var msg = $"DefaultVisionModel inválido: {modelResult.FirstError}";
                    issues.Add(msg);
                    AppLogger.Warn($"{context}: {msg}");
                }
            }
            if (!string.IsNullOrEmpty(cfg.ReviewModel))
            {
                var modelResult = ModelNameValidator.SanitizeModelName(cfg.ReviewModel);
                if (!modelResult.IsValid)
                {
                    var msg = $"ReviewModel inválido: {modelResult.FirstError}";
                    issues.Add(msg);
                    AppLogger.Warn($"{context}: {msg}");
                }
            }

            // ── Provider names ──
            var provResult = ModelNameValidator.SanitizeProviderName(cfg.Provider);
            if (!provResult.IsValid)
            {
                var msg = $"Provider inválido: {provResult.FirstError}";
                issues.Add(msg);
                AppLogger.Warn($"{context}: {msg}");
            }

            provResult = ModelNameValidator.SanitizeProviderName(cfg.OcrProvider);
            if (!provResult.IsValid)
            {
                var msg = $"OcrProvider inválido: {provResult.FirstError}";
                issues.Add(msg);
                AppLogger.Warn($"{context}: {msg}");
            }

            provResult = ModelNameValidator.SanitizeProviderName(cfg.TranslationProvider);
            if (!provResult.IsValid)
            {
                var msg = $"TranslationProvider inválido: {provResult.FirstError}";
                issues.Add(msg);
                AppLogger.Warn($"{context}: {msg}");
            }

            provResult = ModelNameValidator.SanitizeProviderName(cfg.ReviewProvider);
            if (!provResult.IsValid)
            {
                var msg = $"ReviewProvider inválido: {provResult.FirstError}";
                issues.Add(msg);
                AppLogger.Warn($"{context}: {msg}");
            }

            // ── Prompts (length + control chars) ──
            if (!string.IsNullOrEmpty(cfg.AdditionalPrompt))
            {
                var promptResult = PromptValidator.SanitizePrompt(cfg.AdditionalPrompt);
                if (!promptResult.IsValid)
                {
                    var msg = $"AdditionalPrompt inválido: {promptResult.FirstError}. Longitud actual: {cfg.AdditionalPrompt.Length}";
                    issues.Add(msg);
                    AppLogger.Warn($"{context}: {msg}");
                }
            }

            // ── Numeric ranges (clamp warnings) ──
            if (cfg.TranslationTimeoutSeconds < NumericRangeValidator.MinTimeoutSeconds ||
                cfg.TranslationTimeoutSeconds > NumericRangeValidator.MaxTimeoutSeconds)
            {
                var msg = $"TranslationTimeoutSeconds fuera de rango ({cfg.TranslationTimeoutSeconds}, esperado [{NumericRangeValidator.MinTimeoutSeconds}, {NumericRangeValidator.MaxTimeoutSeconds}])";
                issues.Add(msg);
                AppLogger.Warn($"{context}: {msg}");
            }
            if (cfg.MaxCharactersPerChunk < NumericRangeValidator.MinChunkSize ||
                cfg.MaxCharactersPerChunk > NumericRangeValidator.MaxChunkSize)
            {
                var msg = $"MaxCharactersPerChunk fuera de rango ({cfg.MaxCharactersPerChunk}, esperado [{NumericRangeValidator.MinChunkSize}, {NumericRangeValidator.MaxChunkSize}])";
                issues.Add(msg);
                AppLogger.Warn($"{context}: {msg}");
            }

            // ── PR 4: strict mode ──────────────────────────────
            // Si StrictValidation está activo, tirar excepción con
            // la lista completa de issues. Por default (false)
            // solo logueamos: el usuario decide si ignorar.
            if (issues.Count > 0 && cfg.StrictValidation)
            {
                throw new InvalidOperationException(
                    $"{context}: validación estricta (StrictValidation=true) " +
                    $"rechazó la operación por {issues.Count} issue(s) en el config:\n  - " +
                    string.Join("\n  - ", issues));
            }
        }
    }
}
