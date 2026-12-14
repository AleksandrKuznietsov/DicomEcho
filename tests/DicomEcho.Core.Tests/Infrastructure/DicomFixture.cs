using FellowOakDicom.Network;
using Microsoft.Extensions.DependencyInjection;

[assembly: AssemblyFixture(typeof(DicomEcho.Core.Tests.Infrastructure.DicomFixture))]

namespace DicomEcho.Core.Tests.Infrastructure;

/// <summary>Общий DI-контейнер (он же контейнер fo-dicom по умолчанию) и запуск тестовых SCP.</summary>
public sealed class DicomFixture : IDisposable
{
    private readonly ServiceProvider _services = new ServiceCollection().AddDicomEchoCore().BuildDicomEchoServiceProvider();

    public IEchoService EchoService => _services.GetRequiredService<IEchoService>();

    public IPingService PingService => _services.GetRequiredService<IPingService>();

    /// <summary>Запускает SCP на свободном порту 127.0.0.1 и ждёт, пока он начнёт слушать.</summary>
    public RunningScp StartScp(TestScpBehavior? behavior = null)
    {
        var port = FreePort.Get();
        var server = _services.GetRequiredService<IDicomServerFactory>()
            .Create<TestScp>("127.0.0.1", port, null, null, null, behavior ?? new TestScpBehavior(), null);

        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (!server.IsListening && server.Exception is null && DateTime.UtcNow < deadline)
            Thread.Sleep(10);

        if (!server.IsListening)
        {
            server.Dispose();
            throw new InvalidOperationException($"Test SCP did not start on port {port}", server.Exception);
        }

        return new RunningScp(server, port);
    }

    public void Dispose() => _services.Dispose();
}

public sealed record RunningScp(IDicomServer Server, int Port) : IDisposable
{
    public void Dispose() => Server.Dispose();
}
