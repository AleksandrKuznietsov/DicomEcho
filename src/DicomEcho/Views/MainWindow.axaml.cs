using Avalonia.Controls;
using DicomEcho.ViewModels;

namespace DicomEcho.Views;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Opened += (_, _) => FocusFirstEmptyField();
        Closing += (_, _) => (DataContext as MainWindowViewModel)?.SaveSettings();
    }

    /// <summary>Фокус на первое незаполненное поле, а если всё заполнено — на кнопку Echo.</summary>
    private void FocusFirstEmptyField()
    {
        TextBox[] fields = [CallingAeBox, CalledAeBox, HostBox, PortBox];
        var target = fields.FirstOrDefault(f => string.IsNullOrWhiteSpace(f.Text));
        if (target is not null)
            target.Focus();
        else
            EchoButton.Focus();
    }
}
