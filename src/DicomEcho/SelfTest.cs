using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Sockets;
using DicomEcho.Core;
using DicomEcho.Native;
using FellowOakDicom.Network;
using FellowOakDicom.Network.Client;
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
        output.WriteLine($"DicomEcho self-test, {RuntimeInformation()}");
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

        using var services = new ServiceCollection().AddDicomEchoCore().BuildDicomEchoServiceProvider();
        var clientFactory = services.GetRequiredService<IDicomClientFactory>();

        bool ok;
        if (args.Length >= 3)
        {
            ok = await EchoAsync(clientFactory, args[0], int.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture), args[2], output);
        }
        else
        {
            var port = GetFreeTcpPort();
            using var server = services.GetRequiredService<IDicomServerFactory>().Create<DicomCEchoProvider>("127.0.0.1", port);
            output.WriteLine($"In-process SCP listening on 127.0.0.1:{port}");
            ok = await EchoAsync(clientFactory, "127.0.0.1", port, "SELFTEST", output);
        }

        output.WriteLine(ok ? "RESULT: OK" : "RESULT: FAILED");
        return ok ? 0 : 1;
    }

    private static async Task<bool> EchoAsync(IDicomClientFactory factory, string host, int port, string calledAe, TextWriter output)
    {
        var sw = Stopwatch.StartNew();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));

        var client = factory.Create(host, port, false, "DICOMECHO", calledAe);
        DicomStatus? status = null;
        await client.AddRequestAsync(new DicomCEchoRequest { OnResponseReceived = (_, r) => status = r.Status });
        await client.SendAsync(cts.Token, DicomClientCancellationMode.ImmediatelyAbortAssociation);

        output.WriteLine($"C-ECHO {host}:{port} ({calledAe}): status {status?.ToString() ?? "<no response>"}, {sw.ElapsedMilliseconds} ms");
        return status == DicomStatus.Success;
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
