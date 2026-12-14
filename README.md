# DicomEcho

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

### Visual Studio Code

`.vscode/` contains debug profiles and tasks (extensions: C# Dev Kit / C#).

Debug profiles (Run and Debug):

| Profile | Purpose |
|---|---|
| DicomEcho | Debug the app with the user's settings |
| DicomEcho (sandbox settings) | Settings are kept in `.debug/settings.json` |
| DicomEcho (first run, empty form) | Same, but the settings file is deleted before start |
| Self-test: built-in SCP / public server / custom server… | Debug `--self-test` |
| Attach to DicomEcho | Attach to a running process |

Tasks (Terminal → Run Task…): `build` (default), `build: Release`, `clean`, `clean: artifacts`,
`test` (default), `test: UI screenshots`, `run`, `watch`, `publish: AOT (this OS)`,
`publish: AOT (this OS), version…`, `publish: single-file linux-x64`, `publish: single-file win-x64`,
`publish: all for this OS`, `run: published AOT`, `self-test: published AOT`.

The environment variable `DICOMECHO_SETTINGS` overrides the path of the settings file.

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
| `linux-x64`, `win-x64` | `artifacts/<rid>/` | Native AOT, one file; build on the target OS |
| `linux-x64-singlefile`, `win-x64-singlefile` | `artifacts/<rid>-singlefile/` | Fallback without AOT (~50 MB); can be built on any OS (built on Linux, the Windows exe has no icon) |

The scripts publish to `artifacts/<rid>/`, check that it contains exactly one file, run the
self-test and create `artifacts/DicomEcho-<version>-<rid>[.exe]` with a `.sha256` file.

The Linux executable requires the glibc version of the build machine or newer
(built on Ubuntu 24.04: glibc 2.38+).

### Self-test

`DicomEcho --self-test` checks the native libraries and the settings serializer and performs a C-ECHO against a built-in
DICOM server, without showing a window. `DicomEcho --self-test <host> <port> <calledAE>` sends
the C-ECHO to an external server instead. The exit code is 0 on success.

## License

[MIT](LICENSE)
