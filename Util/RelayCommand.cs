using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;

namespace StarKitchenDemo.Util {
  public abstract class ObservableObject : INotifyPropertyChanged {
    public event PropertyChangedEventHandler? PropertyChanged;
    protected bool SetProperty<T>(ref T storage, T value, [CallerMemberName] string? name = null) {
      if (Equals(storage, value)) return false;
      storage = value;
      PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
      return true;
    }
    protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
      PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
  }

  public interface IAsyncCommand : ICommand {
    Task ExecuteAsync(object? parameter = null);
    bool CanExecute();
  }

  public class AsyncRelayCommand : IAsyncCommand {
    private readonly Func<Task> _execute;
    private readonly Func<bool>? _canExec;
    private bool _isRunning;

    public AsyncRelayCommand(Func<Task> execute, Func<bool>? canExecute = null) {
      _execute = execute; _canExec = canExecute;
    }

    public bool CanExecute() => !_isRunning && (_canExec?.Invoke() ?? true);
    bool ICommand.CanExecute(object? parameter) => CanExecute();

    public async Task ExecuteAsync(object? parameter = null) {
      if (!CanExecute()) return;
      _isRunning = true; CanExecuteChanged?.Invoke(this, EventArgs.Empty);
      try { await _execute(); }
      finally { _isRunning = false; CanExecuteChanged?.Invoke(this, EventArgs.Empty); }
    }

    async void ICommand.Execute(object? parameter) => await ExecuteAsync(parameter);
    public event EventHandler? CanExecuteChanged;
  }
}
