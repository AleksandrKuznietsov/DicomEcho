using System.Diagnostics.CodeAnalysis;
using DicomEcho.Core.Settings;
using FellowOakDicom;
using Microsoft.Extensions.DependencyInjection;

namespace DicomEcho.Core;

public static class ServiceCollectionExtensions
{
    private const string FoDicom = "fo-dicom.core";
    private const DynamicallyAccessedMemberTypes Ctors = DynamicallyAccessedMemberTypes.PublicConstructors;

    /// <summary>Регистрирует fo-dicom и сервисы проверки DICOM-узлов.</summary>
    /// <remarks>
    /// fo-dicom регистрирует реализации через обобщённые методы без аннотаций для тримминга
    /// (предупреждения IL2091), и Native AOT удаляет их конструкторы. Атрибуты ниже сохраняют
    /// публичные конструкторы всех типов, которые создаёт DI-контейнер fo-dicom 5.2.
    /// Список получен из ServiceCollection после AddFellowOakDicom(); при обновлении fo-dicom
    /// его нужно сверить (проверяется AOT-бинарником в режиме self-test).
    /// </remarks>
    [DynamicDependency(Ctors, "FellowOakDicom.IO.FileReferenceFactory", FoDicom)]
    [DynamicDependency(Ctors, "FellowOakDicom.Memory.ArrayPoolMemoryProvider", FoDicom)]
    [DynamicDependency(Ctors, "FellowOakDicom.Imaging.Codec.DefaultTranscoderManager", FoDicom)]
    [DynamicDependency(Ctors, "FellowOakDicom.Imaging.RawImageManager", FoDicom)]
    [DynamicDependency(Ctors, "FellowOakDicom.Network.DesktopNetworkManager", FoDicom)]
    [DynamicDependency(Ctors, "FellowOakDicom.Network.DicomServiceDependencies", FoDicom)]
    [DynamicDependency(Ctors, "FellowOakDicom.Network.Client.DefaultDicomClientFactory", FoDicom)]
    [DynamicDependency(Ctors, "FellowOakDicom.Network.Client.Advanced.Connection.DefaultAdvancedDicomClientConnectionFactory", FoDicom)]
    [DynamicDependency(Ctors, "FellowOakDicom.Network.DicomServerDependencies", FoDicom)]
    [DynamicDependency(Ctors, "FellowOakDicom.Network.DefaultDicomServerRegistry", FoDicom)]
    [DynamicDependency(Ctors, "FellowOakDicom.Network.DefaultDicomServerFactory", FoDicom)]
    public static IServiceCollection AddDicomEchoCore(this IServiceCollection services)
    {
        services.AddFellowOakDicom();
        services.AddSingleton<IPingService, PingService>();
        services.AddSingleton<IEchoService, EchoService>();
        services.AddSingleton<ISettingsStore>(_ => new SettingsStore(SettingsStore.DefaultFilePath));
        return services;
    }

    /// <summary>
    /// Строит контейнер и делает его контейнером fo-dicom по умолчанию: внутренние статические
    /// фабрики fo-dicom (словарь, менеджеры сети и т.п.) будут использовать те же сервисы.
    /// </summary>
    public static ServiceProvider BuildDicomEchoServiceProvider(this IServiceCollection services)
    {
        var provider = services.BuildServiceProvider();
        DicomSetupBuilder.UseServiceProvider(provider);
        return provider;
    }
}
