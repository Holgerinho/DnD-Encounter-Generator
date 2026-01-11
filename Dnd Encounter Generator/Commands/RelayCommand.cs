// File: Commands/RelayCommand.cs
// Fix: namespace should match folder + intended usage.
// Before: Dnd_Encounter_Generator.ViewModels (wrong place)
// After:  Dnd_Encounter_Generator.Commands (clean)

using System;
using System.Windows.Input;

namespace Dnd_Encounter_Generator.Commands;

public class RelayCommand : ICommand
{
    private readonly Func<bool>? _canExecute;
    private readonly Action _execute;

    public RelayCommand(Action execute, Func<bool>? canExecute = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;

    public void Execute(object? parameter) => _execute();

    public event EventHandler? CanExecuteChanged;

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
