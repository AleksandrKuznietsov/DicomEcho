# DicomEcho

[![CI](https://github.com/AleksandrKuznietsov/DicomEcho/actions/workflows/ci.yml/badge.svg)](https://github.com/AleksandrKuznietsov/DicomEcho/actions/workflows/ci.yml)

A small cross-platform desktop utility to check whether a DICOM server is reachable.

- **Ping**: checks that the TCP port of the server is open.
- **Echo**: sends a DICOM C-ECHO (Verification) request using the given Calling/Called AE Titles.

Built with [.NET 10](https://dotnet.microsoft.com/), [Avalonia](https://avaloniaui.net/) and [fo-dicom](https://github.com/fo-dicom/fo-dicom).
It ships as a single native executable for Windows (x64) and Linux (x64).

> 🚧 Work in progress: version 2.0 is a full rewrite of the original WinForms tool.

## Settings

The values of the form are saved between runs in `settings.json`:

- Windows: `%APPDATA%\DicomEcho\settings.json`
- Linux: `$XDG_CONFIG_HOME/DicomEcho/settings.json` (usually `~/.config/DicomEcho/settings.json`)

Delete the file to start with an empty form.

## Building from source

Requirements: .NET SDK 10.0 (see `global.json`).

```bash
dotnet build
dotnet test
dotnet run --project src/DicomEcho
```

### Environment variables

| Variable | Purpose |
|---|---|
| `DICOMECHO_SETTINGS` | Path of the settings file (instead of the user profile) |
| `DICOMECHO_ARTIFACTS` | Output folder of the publish profiles and scripts (default: `artifacts/` in the repository) |

### Native AOT executable

The release build is a single Native AOT executable. The native libraries used by Avalonia
(SkiaSharp, HarfBuzz, ANGLE) are embedded into it and unpacked to the user cache on first start.
Native AOT cannot cross-compile, so build each executable on its own OS:

- Linux: `clang` and `zlib1g-dev` (`sudo apt install clang zlib1g-dev`)
- Windows: Visual Studio 2022+ or Build Tools with the "Desktop development with C++" workload

```bash
build/publish.sh [--version X.Y.Z]          # Linux
```

```powershell
build\publish.ps1 [-Version X.Y.Z]          # Windows
```

Publish profiles (`src/DicomEcho/Properties/PublishProfiles`):

| Profile | Output | Notes |
|---|---|---|
| `linux-x64`, `win-x64` | `<artifacts>/<rid>/` | Native AOT, one file; build on the target OS |
| `linux-x64-singlefile`, `win-x64-singlefile` | `<artifacts>/<rid>-singlefile/` | Fallback without AOT (~50 MB); can be built on any OS (built on Linux, the Windows exe has no icon) |

`<artifacts>` is `$DICOMECHO_ARTIFACTS` or `artifacts/` in the repository. The scripts publish to
`<artifacts>/<rid>/`, check that it contains exactly one file, run the self-test and create
`<artifacts>/DicomEcho-<version>-<rid>[.exe]` with a `.sha256` file.

The Linux executable requires the glibc version of the build machine or newer
(built on Ubuntu 24.04: glibc 2.38+).

### Self-test

`DicomEcho --self-test` checks the native libraries and the settings serializer and performs a C-ECHO against a built-in
DICOM server, without showing a window. `DicomEcho --self-test <host> <port> <calledAE>` sends
the C-ECHO to an external server instead. The exit code is 0 on success.

## Continuous integration

- `ci.yml` runs on every push to `main` and on pull requests. It builds and tests the solution on Ubuntu 24.04 and Windows, then publishes and self-tests the AOT executables for both platforms. The executables are kept as workflow artifacts for 7 days.
- `release.yml` runs when a tag `vX.Y.Z` is pushed. It builds the AOT executables with that version, self-tests them, and creates a GitHub Release with both files and their SHA256 checksums. A tag with a suffix (`v2.1.0-rc.1`) produces a pre-release.

```bash
git tag v2.0.0
git push origin v2.0.0
```

## License

[MIT](LICENSE)
