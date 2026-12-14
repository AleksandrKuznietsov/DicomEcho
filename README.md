# DicomEcho

A small cross-platform desktop utility to check whether a DICOM server is reachable.

- **Ping**: checks that the TCP port of the server is open.
- **Echo**: sends a DICOM C-ECHO (Verification) request using the given Calling/Called AE Titles.

Built with [.NET 10](https://dotnet.microsoft.com/), [Avalonia](https://avaloniaui.net/) and [fo-dicom](https://github.com/fo-dicom/fo-dicom).
It ships as a single native executable for Windows (x64) and Linux (x64).

> 🚧 Work in progress: version 2.0 is a full rewrite of the original WinForms tool.

## Building from source

Requirements: .NET SDK 10.0 (see `global.json`).

```bash
dotnet build
dotnet test
dotnet run --project src/DicomEcho
```

### Native AOT executable

The release build is a single Native AOT executable. The native libraries used by Avalonia
(SkiaSharp, HarfBuzz, ANGLE) are embedded into it and unpacked to the user cache on first start.
Native AOT cannot cross-compile, so build each executable on its own OS:

- Linux: `clang` and `zlib1g-dev` (`sudo apt install clang zlib1g-dev`)
- Windows: Visual Studio 2022+ or Build Tools with the "Desktop development with C++" workload

```bash
dotnet publish src/DicomEcho -c Release -r linux-x64 -o artifacts/linux-x64   # on Linux
dotnet publish src/DicomEcho -c Release -r win-x64   -o artifacts/win-x64     # on Windows
```

### Self-test

`DicomEcho --self-test` checks the native libraries and performs a C-ECHO against a built-in
DICOM server, without showing a window. `DicomEcho --self-test <host> <port> <calledAE>` sends
the C-ECHO to an external server instead. The exit code is 0 on success.

## License

[MIT](LICENSE)
