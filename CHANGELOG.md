# Changelog

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/); versions follow [Semantic Versioning](https://semver.org/).

## [2.0.1] - 2026-12-14

### Changed

- The window title shows the author: "(C) Alieksandr Kuznietsov, 2026".
- The author name in the license and the executable properties is spelled "Alieksandr Kuznietsov".

## [2.0.0] - 2026-12-14

A full rewrite of the original Windows-only WinForms tool.

### Added

- Linux x64 support. Both Windows and Linux builds are single Native AOT executables that need no .NET installation.
- **Ping** button: checks that the TCP port of the server is open.
- The reason of a failure: host name not resolved, port closed, timeout, association rejected (with the reason,
  for example an unknown Called AE Title), association aborted, or a non-success C-ECHO status.
- **Details** with the resolved address, association parameters and the response status, and a **Copy** button.
- Configurable timeout, and cancellation of a running check (**Cancel** button or **Esc**).
- Input validation with messages next to the fields; placeholders and tooltips instead of default values.
- The form values are saved between runs.
- `--self-test` command line mode for scripts and CI.

### Changed

- New user interface built with Avalonia; fo-dicom 5.2.6; .NET 10.

### Fixed

- The result of a C-ECHO could be taken from the previous request when no response arrived.
- The application no longer hangs until the system TCP timeout on an unreachable host, and the button cannot be pressed twice during a check.
- An empty or invalid port no longer crashes the application.

[2.0.1]: https://github.com/AleksandrKuznietsov/DicomEcho/releases/tag/v2.0.1
[2.0.0]: https://github.com/AleksandrKuznietsov/DicomEcho/releases/tag/v2.0.0
