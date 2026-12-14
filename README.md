# DicomEcho

[![CI](https://github.com/AleksandrKuznietsov/DicomEcho/actions/workflows/ci.yml/badge.svg)](https://github.com/AleksandrKuznietsov/DicomEcho/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/AleksandrKuznietsov/DicomEcho)](https://github.com/AleksandrKuznietsov/DicomEcho/releases/latest)

A small desktop utility to check whether a DICOM server (PACS, modality, workstation) is reachable.
It runs on Windows and Linux as a single executable with no installation.

- **Ping** checks that the TCP port of the server is open.
- **Echo** sends a DICOM C-ECHO (Verification) request with the given Calling and Called AE Titles.

When a check fails, DicomEcho tells you why: the host name cannot be resolved, the port is closed, the connection timed out,
the server rejected the association (for example, an unknown Called AE Title), the server aborted it, or it returned a non-success status.

<p>
  <img src="docs/images/echo-success.png" alt="Successful C-ECHO with association details" width="400">
  <img src="docs/images/echo-rejected.png" alt="Association rejected: called AE title not recognized" width="400">
</p>

## Download

Get the executable for your system from the [latest release](https://github.com/AleksandrKuznietsov/DicomEcho/releases/latest):

| System | File |
|---|---|
| Windows 10/11, x64 | `DicomEcho-<version>-win-x64.exe` |
| Linux, x64 | `DicomEcho-<version>-linux-x64` |

Each file has a `.sha256` checksum next to it. No .NET installation is needed.

- **Windows:** run the `.exe`. The executable is not code-signed, so Windows SmartScreen may show a warning on the first start:
  choose *More info → Run anyway*.
- **Linux:** make the file executable and run it:

  ```bash
  chmod +x DicomEcho-*-linux-x64
  ./DicomEcho-*-linux-x64
  ```

### Linux requirements

- glibc 2.38 or newer: Ubuntu 24.04+, Debian 13+, Fedora 39+ or another distribution of the same age.
  The exact version is given in the release notes.
- A desktop session with X11 or Wayland (through XWayland), with `libfontconfig1` and the X11 client libraries.
  Desktop installations have them already.

On the first start the executable unpacks its graphics libraries to `~/.cache/DicomEcho/native`
(`%LOCALAPPDATA%\DicomEcho\native` on Windows). Libraries of older versions are removed automatically.

## Usage

| Field | Meaning |
|---|---|
| Calling AE | AE Title of DicomEcho, as the server knows it (1–16 characters) |
| Called AE | AE Title of the server |
| Host | Host name or IP address (IPv4 or IPv6) of the server |
| Port | DICOM port of the server (often 104 or 11112) |
| Timeout, s | How long to wait for the connection and the response (1–120 seconds) |

- **Ping** needs only Host and Port. **Echo** needs all fields.
- **Enter** starts Echo. While a check is running, its button turns into **Cancel**; **Esc** cancels as well.
- **Details** shows the resolved address, the association parameters (maximum PDU length, remote implementation, transfer syntax)
  and the C-ECHO response status. **Copy** puts the result on the clipboard, for example to send it to the PACS administrator.
- The values of the form are saved after each check and when the window is closed.

### Settings file

- Windows: `%APPDATA%\DicomEcho\settings.json`
- Linux: `$XDG_CONFIG_HOME/DicomEcho/settings.json` (usually `~/.config/DicomEcho/settings.json`)

Delete the file to start with an empty form. The `DICOMECHO_SETTINGS` environment variable sets another path.

### Command line self-test

`DicomEcho --self-test` checks the graphics libraries and the settings serializer and sends a C-ECHO to a built-in DICOM server,
without opening a window. `DicomEcho --self-test <host> <port> <calledAE>` sends the C-ECHO to an external server instead
(the Calling AE is `DICOMECHO`). The exit code is 0 on success, so the self-test can be used in scripts.

## Building from source

Requirements: .NET SDK 10.0 (the exact version is in `global.json`).

```bash
dotnet build
dotnet test
dotnet run --project src/DicomEcho
```

Projects:

| Project | Contents |
|---|---|
| `src/DicomEcho.Core` | Ping and C-ECHO services (fo-dicom), input validation, settings; no UI |
| `src/DicomEcho` | Avalonia application (MVVM), native library loader, self-test |
| `tests/DicomEcho.Core.Tests` | Service tests against an in-process DICOM server |
| `tests/DicomEcho.Tests` | View model tests and headless UI tests |

### Native AOT executable

The release build is a single Native AOT executable. The native libraries used by Avalonia
(SkiaSharp, HarfBuzz and, on Windows, ANGLE) are embedded into it compressed and unpacked on first start.
Native AOT cannot cross-compile, so build each executable on its own OS:

- Linux: `clang` and `zlib1g-dev` (`sudo apt install clang zlib1g-dev`)
- Windows: Visual Studio 2022+ or Build Tools with the "Desktop development with C++" workload

```bash
build/publish.sh [--version X.Y.Z]          # Linux
```

```powershell
build\publish.ps1 [-Version X.Y.Z]          # Windows
```

The scripts publish to `<artifacts>/<rid>/`, check that it contains exactly one file, run the self-test and create
`<artifacts>/DicomEcho-<version>-<rid>[.exe]` with a `.sha256` file.
`<artifacts>` is `$DICOMECHO_ARTIFACTS` or `artifacts/` in the repository.

The Linux executable requires the glibc version of the build machine or newer.

Publish profiles (`src/DicomEcho/Properties/PublishProfiles`):

| Profile | Output | Notes |
|---|---|---|
| `linux-x64`, `win-x64` | `<artifacts>/<rid>/` | Native AOT, one file; build on the target OS |
| `linux-x64-singlefile`, `win-x64-singlefile` | `<artifacts>/<rid>-singlefile/` | Fallback without AOT (~50 MB); can be built on any OS (built on Linux, the Windows exe has no icon) |

### Environment variables

| Variable | Purpose |
|---|---|
| `DICOMECHO_SETTINGS` | Path of the settings file (instead of the user profile) |
| `DICOMECHO_ARTIFACTS` | Output folder of the publish profiles and scripts (default: `artifacts/` in the repository) |
| `DICOMECHO_SCREENSHOT_DIR` | Folder where the headless UI test saves rendered frames (used for the screenshots above) |

### Continuous integration and releases

- `ci.yml` runs on every push to `main` and on pull requests. It builds and tests the solution on Ubuntu 24.04 and Windows,
  then publishes and self-tests the AOT executables for both platforms. The executables are kept as workflow artifacts for 7 days.
- `release.yml` runs when a tag `vX.Y.Z` is pushed. It builds the AOT executables with that version, self-tests them,
  and creates a GitHub Release with both files, their SHA256 checksums and the matching section of [CHANGELOG.md](CHANGELOG.md).
  A tag with a suffix (`v2.1.0-rc.1`) produces a pre-release.

To release a version, add its section to `CHANGELOG.md`, then:

```bash
git tag v2.0.0
git push origin v2.0.0
```

## License

[MIT](LICENSE). DicomEcho uses [fo-dicom](https://github.com/fo-dicom/fo-dicom) (MS-PL), [Avalonia](https://avaloniaui.net/) (MIT)
and [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) (MIT).
