# DicomEcho

A small cross-platform desktop utility to check whether a DICOM server is reachable.

- **Ping**: checks that the TCP port of the server is open.
- **Echo**: sends a DICOM C-ECHO (Verification) request using the given Calling/Called AE Titles.

Built with [.NET 10](https://dotnet.microsoft.com/), [Avalonia](https://avaloniaui.net/) and [fo-dicom](https://github.com/fo-dicom/fo-dicom).
It ships as a single native executable for Windows (x64) and Linux (x64).

> 🚧 Work in progress: version 2.0 is a full rewrite of the original WinForms tool.

## Building from source

Requirements: .NET SDK 10.0.

```bash
dotnet build
dotnet test
dotnet run --project src/DicomEcho
```

## License

[MIT](LICENSE)
