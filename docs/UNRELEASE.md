# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- Optional, anonymous diagnostics: the first time you use the app it asks whether to send error reports and usage statistics (app and Windows version, error type and code location, and per-job counts such as pages, duration and file types). It is off unless you accept, never includes documents, file names, paths, prompts, translations, model names or API keys, and can be turned off at any time in Settings → Advanced. Every report sent is also written to `logs\telemetry.log`.

### Improved

### Changed

- Releases can now be published to the Microsoft Store automatically: the release workflow uploads the MSIX and submits it for certification once the `PARTNER_CENTER_*` secrets are configured (see `docs/STORE_SUBMISSION.md`).

### Deprecated

### Removed

### Fixed

