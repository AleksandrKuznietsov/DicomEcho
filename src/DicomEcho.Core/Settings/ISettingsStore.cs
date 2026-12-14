namespace DicomEcho.Core.Settings;

public interface ISettingsStore
{
    /// <summary>Загружает настройки; null, если файла нет или он повреждён.</summary>
    AppSettings? Load();

    /// <summary>Сохраняет настройки; false, если записать не удалось (ошибка не критична).</summary>
    bool Save(AppSettings settings);
}
