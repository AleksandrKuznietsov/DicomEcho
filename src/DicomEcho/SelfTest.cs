using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Sockets;
using DicomEcho.Core;
using DicomEcho.Core.Settings;
using DicomEcho.Native;
using FellowOakDicom.Network;
using Microsoft.Extensions.DependencyInjection;

namespace DicomEcho;

/// <summary>
/// Диагностический режим без UI: <c>DicomEcho --self-test [host port calledAe]</c>.
/// Проверяет, что в опубликованном (AOT) бинарнике работают нативные библиотеки и fo-dicom.
/// Код возврата 0 — успех. Используется для smoke-проверки в CI.
/// </summary>
internal static class SelfTest
{
    // In-process SCP создаётся fo-dicom через ActivatorUtilities: для Native AOT сохраняем конструкторы.
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicConstructors, typeof(DicomServer<DicomCEchoProvider>))]
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicConstructors, typeof(DicomCEchoProvider))]
    public static int Run(string[] args, TextWriter output)
    {
        try
        {
            return RunAsync(args, output).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            output.WriteLine($"FAILED: {ex}");
            return 1;
        }
    }

    private static async Task<int> RunAsync(string[] args, TextWriter output)
    {
        output.WriteLine($"DicomEcho {typeof(SelfTest).Assembly.GetName().Version?.ToString(3)} self-test, {RuntimeInformation()}");
        output.Flush();

        EmbeddedNativeLibraries.Initialize();
        output.WriteLine($"Native libraries: {EmbeddedNativeLibraries.ExtractionDirectory ?? "(not embedded, loaded from app directory)"}");

        using (var surface = SkiaSharp.SKSurface.Create(new SkiaSharp.SKImageInfo(8, 8)))
        {
            surface.Canvas.Clear(SkiaSharp.SKColors.Green);
        }
        output.WriteLine("SkiaSharp: OK");

        using (var buffer = new HarfBuzzSharp.Buffer())
        {
            buffer.AddUtf16("DICOM");
        }
        output.WriteLine("HarfBuzzSharp: OK");

        CheckSettingsRoundTrip();
        output.WriteLine("Settings JSON: OK");

        using var services = new ServiceCollection().AddDicomEchoCore().BuildDicomEchoServiceProvider();
        var ping = services.GetRequiredService<IPingService>();
        var echo = services.GetRequiredService<IEchoService>();
        var timeout = TimeSpan.FromSeconds(15);

        if (args.Length >= 3)
        {
            var port = int.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture);
            return await CheckAsync(ping, echo, new EchoRequest("DICOMECHO", args[2], args[0], port, timeout), output);
        }

        var localPort = GetFreeTcpPort();
        using var server = services.GetRequiredService<IDicomServerFactory>().Create<DicomCEchoProvider>("127.0.0.1", localPort);
        output.WriteLine($"In-process SCP listening on 127.0.0.1:{localPort}");
        return await CheckAsync(ping, echo, new EchoRequest("DICOMECHO", "SELFTEST", "127.0.0.1", localPort, timeout), output);
    }

    private static async Task<int> CheckAsync(IPingService ping, IEchoService echo, EchoRequest request, TextWriter output)
    {
        var pingResult = await ping.PingAsync(new PingRequest(request.Host, request.Port, request.Timeout));
        Print("Ping", pingResult, output);

        var echoResult = await echo.EchoAsync(request);
        Print("Echo", echoResult, output);

        var ok = pingResult.IsSuccess && echoResult.IsSuccess;
        output.WriteLine(ok ? "RESULT: OK" : "RESULT: FAILED");
        return ok ? 0 : 1;
    }

    private static void Print(string name, CheckResult result, TextWriter output)
    {
        output.WriteLine($"{name}: {result.Outcome}: {result.Summary} ({result.Elapsed.TotalMilliseconds:0} ms)");
        foreach (var detail in result.Details)
            output.WriteLine($"    {detail}");
    }

    /// <summary>Сериализация настроек (source-generated JSON) во временный каталог и обратно.</summary>
    private static void CheckSettingsRoundTrip()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"DicomEcho-selftest-{Guid.NewGuid():N}");
        try
        {
            var store = new SettingsStore(Path.Combine(directory, "settings.json"));
            var expected = new AppSettings { CallingAe = "A", CalledAe = "B", Host = "h", Port = "104", TimeoutSeconds = "5" };
            if (!store.Save(expected) || store.Load() != expected)
                throw new InvalidOperationException("Settings round-trip failed");
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    private static int GetFreeTcpPort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private static string RuntimeInformation() =>
        $"{System.Runtime.InteropServices.RuntimeInformation.OSDescription}, " +
        $"{System.Runtime.InteropServices.RuntimeInformation.RuntimeIdentifier}, " +
        $"process: {Environment.ProcessPath}";
}
