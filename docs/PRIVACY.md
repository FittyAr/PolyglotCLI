# Política de privacidad / Privacy Policy — PolyglotCLI

**Última actualización / Last updated:** 2026-12-06
**Aplicación / Application:** PolyglotCLI (aplicación de escritorio para Windows y servidor web local / Windows desktop app and local web server)
**Responsable / Publisher:** FittyAr — <https://github.com/FittyAr/PolyglotCLI>

- [Español](#español)
- [English](#english)

---

## Español

### 1. Resumen

PolyglotCLI es una herramienta de traducción de documentos que se ejecuta **en su propio equipo**. FittyAr **no opera servidores** que reciban sus documentos ni sus datos: no hay cuentas de usuario, ni publicidad, ni rastreadores. La única excepción es el **diagnóstico anónimo opcional** (ver 4.1): está **apagado por defecto**, solo se activa si usted lo acepta y nunca incluye sus documentos ni datos que lo identifiquen.

### 2. Qué datos procesa la aplicación

| Dato | Para qué se usa | Dónde queda |
|---|---|---|
| Documentos y texto que usted elige traducir (PDF, DOCX, DOC, ODT, imágenes, texto) | Extraer el texto, hacer OCR y traducirlo | En su equipo; se envían **solo** al proveedor de IA que usted configure (ver 3) |
| Configuración (proveedor, modelo, URL de la API, rutas, prompts) | Funcionamiento de la app | `%AppData%\FittyAr\PolyglotCLI\config.json` |
| Claves de API de proveedores de IA | Autenticarse ante el proveedor que usted eligió | En `config.json`, **cifradas con Windows DPAPI** (ámbito del usuario actual: solo su cuenta de Windows puede descifrarlas) |
| Trabajos de traducción (páginas extraídas, imágenes renderizadas, resultados intermedios) | Reanudar, revisar y exportar trabajos | `%AppData%\FittyAr\PolyglotCLI\jobs\` |
| Resultados exportados (Markdown, DOCX, PDF) | Entregarle la traducción | Por defecto `Documentos\PolyglotCLI\`, o la carpeta que usted elija |
| Registros de diagnóstico (logs) | Diagnosticar errores | `%AppData%\FittyAr\PolyglotCLI\logs\` (se conservan como máximo 31 días) |
| Caché del motor web (WebView2) de la app de escritorio | Mostrar la interfaz | `%LocalAppData%\FittyAr\PolyglotCLI\WebView2\` |

Cuando la app se instala desde **Microsoft Store**, Windows guarda estas carpetas dentro del almacenamiento privado del paquete (`%LocalAppData%\Packages\<paquete>\LocalCache\...`) y las elimina al desinstalar la aplicación.

Ninguno de estos datos se envía a FittyAr (el diagnóstico anónimo opcional de 4.1 envía solo los datos técnicos que allí se enumeran). Puede borrarlos en cualquier momento eliminando las carpetas indicadas.

### 3. Envío de datos a proveedores de IA

Para traducir u obtener OCR, PolyglotCLI envía el texto o las imágenes de las páginas **únicamente** al proveedor de modelos de lenguaje (LLM) que **usted** configura:

- **Modelos locales** (LM Studio, Ollama, llama.cpp u otro servidor local): los datos no salen de su equipo o de su red.
- **Proveedores en la nube** (si usted los configura con su propia clave de API): OpenAI, Google Gemini, Alibaba Qwen (DashScope), Moonshot Kimi, MiniMax, o cualquier **servicio compatible con la API de OpenAI** cuya URL indique.

El tratamiento que haga ese proveedor se rige por **sus propias políticas de privacidad y condiciones**. FittyAr no tiene acceso a esas comunicaciones. Si sus documentos son confidenciales, le recomendamos usar un modelo local.

### 4. Otras conexiones de red

- **Comprobación de actualizaciones:** solo la versión distribuida con el instalador `.exe` (fuera de Microsoft Store) consulta la API pública de GitHub (`api.github.com`) para saber si hay una versión nueva. No se envía ningún dato personal; GitHub puede registrar la dirección IP como cualquier servidor web ([política de privacidad de GitHub](https://docs.github.com/site-policy/privacy-policies/github-general-privacy-statement)). La versión de **Microsoft Store no realiza esta comprobación**: las actualizaciones las gestiona la Store.
- **Enlaces externos:** si usted pulsa un enlace (p. ej. al repositorio de GitHub o a la documentación), se abre en su navegador.
- La app de escritorio no descarga fuentes ni scripts de terceros al iniciarse.

#### 4.1 Diagnóstico anónimo (opcional, apagado por defecto)

La primera vez que usa la app se le pregunta si quiere enviar informes de errores y estadísticas de uso anónimos. **Si no acepta, no se envía nada.** Puede cambiar su respuesta cuando quiera en *Configuración → Avanzado → Diagnóstico anónimo*; al desactivarlo, lo pendiente se descarta sin enviarse.

Si lo activa, la app envía por HTTPS a `atalaya.fitty.ar` (servidor de FittyAr) **únicamente**:

- **Entorno:** versión de la app, de Windows y de .NET, arquitectura, idioma de la interfaz, tipo de instalación (Microsoft Store, instalador o portable) y modo (escritorio o web), más un identificador aleatorio que se genera nuevo en **cada** ejecución (no permite reconocerlo entre sesiones).
- **Errores:** el tipo de error y los nombres de los métodos del programa donde ocurrió (sin rutas de archivo) y, como mucho, el código HTTP y el código numérico del error. **El texto de los mensajes de error no se envía**, porque puede contener rutas o contenido.
- **Trabajos de traducción:** resultado, duración, cantidad de archivos y de páginas, tipos de archivo (p. ej. «pdf»), formatos de salida, módulos usados (OCR, traducción, revisión) y el tipo de proveedor de IA (p. ej. «Ollama» u «OpenAI»).

**Nunca** se envían: sus documentos ni su texto, nombres de archivo ni carpetas, prompts, traducciones, idioma de destino, nombres de modelos, claves de API, URLs de proveedores, su nombre de usuario ni el del equipo, ni los registros (logs) de la app.

Una copia de cada envío queda en `logs\telemetry.log`, para que pueda comprobar exactamente qué se envió. Los datos se conservan 30 días y se usan solo para corregir errores y mejorar PolyglotCLI; no se venden ni se comparten. El servidor no guarda su dirección IP junto con estos datos, aunque, como cualquier servicio web, la infraestructura de red (Cloudflare) puede registrarla temporalmente.

### 5. Datos de menores

La aplicación no está dirigida a menores ni recopila intencionadamente datos de ellos.

### 6. Seguridad

Las claves de API se cifran con Windows DPAPI. Los documentos y resultados quedan en carpetas de su perfil de usuario de Windows, protegidas por los permisos del sistema. Las conexiones a proveedores en la nube usan HTTPS cuando la URL configurada lo es.

### 7. Sus derechos y control

Todos los datos están en su equipo y bajo su control (salvo el diagnóstico anónimo opcional, que puede desactivar en cualquier momento; al no contener identificadores, no es posible asociarlo a usted): puede consultarlos, modificarlos o eliminarlos borrando las carpetas indicadas o desinstalando la aplicación. Para ejercer derechos frente a un proveedor de IA en la nube, contacte a ese proveedor.

### 8. Cambios en esta política

Publicaremos cualquier cambio en este mismo archivo del repositorio, actualizando la fecha de arriba.

### 9. Contacto

Abra un *issue* en <https://github.com/FittyAr/PolyglotCLI/issues>.

---

## English

### 1. Summary

PolyglotCLI is a document translation tool that runs **on your own computer**. FittyAr **does not operate any servers** that receive your documents or data: there are no user accounts, no ads and no trackers. The only exception is the **optional anonymous diagnostics** (see 4.1): it is **off by default**, only turns on if you accept it, and never includes your documents or anything that identifies you.

### 2. Data the application processes

| Data | Purpose | Where it is stored |
|---|---|---|
| Documents and text you choose to translate (PDF, DOCX, DOC, ODT, images, text) | Text extraction, OCR and translation | On your computer; sent **only** to the AI provider you configure (see 3) |
| Settings (provider, model, API URL, paths, prompts) | App operation | `%AppData%\FittyAr\PolyglotCLI\config.json` |
| AI provider API keys | Authenticating with the provider you chose | In `config.json`, **encrypted with Windows DPAPI** (current-user scope: only your Windows account can decrypt them) |
| Translation jobs (extracted pages, rendered images, intermediate results) | Resuming, reviewing and exporting jobs | `%AppData%\FittyAr\PolyglotCLI\jobs\` |
| Exported results (Markdown, DOCX, PDF) | Delivering the translation | By default `Documents\PolyglotCLI\`, or any folder you choose |
| Diagnostic logs | Troubleshooting | `%AppData%\FittyAr\PolyglotCLI\logs\` (kept for at most 31 days) |
| Desktop app web engine (WebView2) cache | Rendering the UI | `%LocalAppData%\FittyAr\PolyglotCLI\WebView2\` |

When installed from the **Microsoft Store**, Windows keeps these folders inside the package's private storage (`%LocalAppData%\Packages\<package>\LocalCache\...`) and removes them when the app is uninstalled.

None of this data is sent to FittyAr (the optional anonymous diagnostics in 4.1 sends only the technical data listed there). You can delete it at any time by removing the folders above.

### 3. Data sent to AI providers

To translate or perform OCR, PolyglotCLI sends page text or page images **only** to the large language model (LLM) provider that **you** configure:

- **Local models** (LM Studio, Ollama, llama.cpp or any other local server): data never leaves your computer or network.
- **Cloud providers** (only if you configure them with your own API key): OpenAI, Google Gemini, Alibaba Qwen (DashScope), Moonshot Kimi, MiniMax, or any **OpenAI-compatible service** whose URL you enter.

How that provider handles the data is governed by **its own privacy policy and terms**. FittyAr has no access to those communications. For confidential documents we recommend using a local model.

### 4. Other network connections

- **Update checks:** only the build distributed with the `.exe` installer (outside the Microsoft Store) queries the public GitHub API (`api.github.com`) to find out whether a new version exists. No personal data is sent; GitHub may log the IP address like any web server ([GitHub privacy statement](https://docs.github.com/site-policy/privacy-policies/github-general-privacy-statement)). The **Microsoft Store build does not perform this check**; updates are handled by the Store.
- **External links:** links you click (e.g. to the GitHub repository or documentation) open in your browser.
- The desktop app does not download third-party fonts or scripts at startup.

#### 4.1 Anonymous diagnostics (optional, off by default)

The first time you use the app you are asked whether you want to send anonymous error reports and usage statistics. **If you do not accept, nothing is sent.** You can change your answer at any time in *Settings → Advanced → Anonymous diagnostics*; when you turn it off, anything pending is discarded without being sent.

If you turn it on, the app sends over HTTPS to `atalaya.fitty.ar` (a FittyAr server) **only**:

- **Environment:** app, Windows and .NET versions, architecture, interface language, installation type (Microsoft Store, installer or portable) and mode (desktop or web), plus a random identifier generated anew on **every** run (it cannot recognize you across sessions).
- **Errors:** the error type and the names of the program methods where it happened (without file paths) and, at most, the HTTP status code and the numeric error code. **Error message text is not sent**, because it may contain paths or content.
- **Translation jobs:** result, duration, number of files and pages, file types (e.g. "pdf"), output formats, modules used (OCR, translation, review) and the type of AI provider (e.g. "Ollama" or "OpenAI").

**Never** sent: your documents or their text, file names or folders, prompts, translations, target language, model names, API keys, provider URLs, your user name or computer name, or the app's logs.

A copy of every report is written to `logs\telemetry.log`, so you can check exactly what was sent. The data is kept for 30 days and used only to fix bugs and improve PolyglotCLI; it is not sold or shared. The server does not store your IP address with this data, although, like any web service, the network infrastructure (Cloudflare) may log it temporarily.

### 5. Children

The application is not directed at children and does not knowingly collect data from them.

### 6. Security

API keys are encrypted with Windows DPAPI. Documents and results stay in folders under your Windows user profile, protected by operating-system permissions. Connections to cloud providers use HTTPS whenever the configured URL does.

### 7. Your rights and control

All data lives on your computer and under your control (except the optional anonymous diagnostics, which you can turn off at any time; since it contains no identifiers, it cannot be linked to you): you can view, change or delete it by removing the folders above or uninstalling the app. To exercise rights regarding a cloud AI provider, contact that provider.

### 8. Changes to this policy

Any changes will be published in this same file in the repository, with the date above updated.

### 9. Contact

Open an issue at <https://github.com/FittyAr/PolyglotCLI/issues>.
