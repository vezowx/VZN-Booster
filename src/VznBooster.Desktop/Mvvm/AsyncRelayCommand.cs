using System;
using System.Threading.Tasks;
using System.Windows.Input;

namespace VznBooster.Desktop.Mvvm;

public sealed class AsyncRelayCommand : ICommand
{
	private readonly Func<Task> _execute;

	private readonly Func<bool>? _canExecute;

	private readonly Action<Exception> _onError;

	private bool _running;

	public event EventHandler? CanExecuteChanged
	{
		add
		{
			CommandManager.RequerySuggested += value;
		}
		remove
		{
			CommandManager.RequerySuggested -= value;
		}
	}

	public AsyncRelayCommand(Func<Task> execute, Action<Exception> onError, Func<bool>? canExecute = null)
	{
		_execute = execute ?? throw new ArgumentNullException("execute");
		_onError = onError ?? throw new ArgumentNullException("onError");
		_canExecute = canExecute;
	}

	public bool CanExecute(object? parameter)
	{
		if (!_running)
		{
			return _canExecute?.Invoke() ?? true;
		}
		return false;
	}

	public async void Execute(object? parameter)
	{
		if (!CanExecute(parameter))
		{
			return;
		}
		_running = true;
		CommandManager.InvalidateRequerySuggested();
		try
		{
			await _execute();
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception obj)
		{
			_onError(obj);
		}
		finally
		{
			_running = false;
			CommandManager.InvalidateRequerySuggested();
		}
	}
}
