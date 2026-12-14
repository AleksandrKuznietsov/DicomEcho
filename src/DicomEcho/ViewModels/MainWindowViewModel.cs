namespace DicomEcho.ViewModels;

public sealed partial class MainWindowViewModel : ViewModelBase
{
    public string Title { get; } = $"DicomEcho {typeof(MainWindowViewModel).Assembly.GetName().Version?.ToString(3)}";
}
