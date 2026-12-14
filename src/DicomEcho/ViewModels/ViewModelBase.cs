using System.Collections;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DicomEcho.ViewModels;

/// <summary>
/// Базовая ViewModel с ошибками проверки через <see cref="INotifyDataErrorInfo"/>.
/// Без DataAnnotations и рефлексии: совместимо с Native AOT.
/// </summary>
public abstract class ViewModelBase : ObservableObject, INotifyDataErrorInfo
{
    private readonly Dictionary<string, string> _errors = new(StringComparer.Ordinal);

    public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

    public bool HasErrors => _errors.Count > 0;

    public IEnumerable GetErrors(string? propertyName) =>
        propertyName is not null && _errors.TryGetValue(propertyName, out var error) ? new[] { error } : Array.Empty<string>();

    /// <summary>Устанавливает (или снимает при null) ошибку свойства.</summary>
    protected void SetError(string propertyName, string? error)
    {
        bool changed;
        if (error is null)
        {
            changed = _errors.Remove(propertyName);
        }
        else
        {
            changed = !_errors.TryGetValue(propertyName, out var current) || current != error;
            _errors[propertyName] = error;
        }

        if (changed)
        {
            ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(propertyName));
            OnPropertyChanged(nameof(HasErrors));
        }
    }
}
