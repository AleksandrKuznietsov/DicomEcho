using DicomEcho.Core;
using FellowOakDicom.Network.Client;
using Microsoft.Extensions.DependencyInjection;

namespace DicomEcho.Core.Tests;

public sealed class ServiceRegistrationTests
{
    [Fact]
    public void AddDicomEchoCore_RegistersDicomClientFactory()
    {
        using var provider = new ServiceCollection().AddDicomEchoCore().BuildServiceProvider();

        Assert.NotNull(provider.GetService<IDicomClientFactory>());
    }
}
