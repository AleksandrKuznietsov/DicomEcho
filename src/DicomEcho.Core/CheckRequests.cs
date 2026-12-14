namespace DicomEcho.Core;

/// <summary>Параметры проверки TCP-соединения.</summary>
public sealed record PingRequest(string Host, int Port, TimeSpan Timeout);

/// <summary>Параметры проверки DICOM C-ECHO.</summary>
public sealed record EchoRequest(string CallingAe, string CalledAe, string Host, int Port, TimeSpan Timeout);
