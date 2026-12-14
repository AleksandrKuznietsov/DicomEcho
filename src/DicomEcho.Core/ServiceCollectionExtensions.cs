using FellowOakDicom;
using Microsoft.Extensions.DependencyInjection;

namespace DicomEcho.Core;

public static class ServiceCollectionExtensions
{
    /// <summary>Регистрирует fo-dicom и сервисы проверки DICOM-узлов.</summary>
    public static IServiceCollection AddDicomEchoCore(this IServiceCollection services)
    {
        services.AddFellowOakDicom();
        return services;
    }
}
