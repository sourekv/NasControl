using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace NasControl.ViewModels;

public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;
        field = value;
        OnPropertyChanged(name);
        return true;
    }
}

public sealed class RelayCommand : ICommand
{
    private readonly Action _execute;
    private readonly Func<bool>? _canExecute;

    public RelayCommand(Action execute, Func<bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    /// <summary>An exception of the task reaches the dispatcher (App reports it), it is not lost.</summary>
    public RelayCommand(Func<Task> execute, Func<bool>? canExecute = null)
        : this(new Action(async () => await execute()), canExecute) { }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;
    public void Execute(object? parameter) => _execute();
}

/// <summary>One choice of the Language or Theme submenu; Code null = follow Windows.</summary>
public sealed class MenuOption : ObservableObject
{
    private readonly Func<string> _display;
    private bool _isSelected;

    public MenuOption(string? code, Func<string> display, Action<string?> select)
    {
        Code = code;
        _display = display;
        SelectCommand = new RelayCommand(() =>
        {
            select(code);
            OnPropertyChanged(nameof(IsSelected)); // a click on the active choice must not clear its mark
        });
    }

    private MenuOption() : this(null, () => "", _ => { }) => IsSeparator = true;

    public static MenuOption Separator() => new();

    public string? Code { get; }
    public bool IsSeparator { get; }
    public string Display => _display();
    public ICommand SelectCommand { get; }
    public bool IsSelected { get => _isSelected; set => Set(ref _isSelected, value); }

    public void UpdateText() => OnPropertyChanged(nameof(Display));
}
