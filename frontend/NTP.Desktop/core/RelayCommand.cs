using System;
using System.Windows.Input;

namespace NTP.Desktop.core
{
    public class RelayCommand<T> : ICommand
    {
        private Action<T> _execute;
        private Func<T, bool> _canExecute;

        public event EventHandler CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove {  CommandManager.RequerySuggested -= value; }
        }

        public RelayCommand(Action<T> execute, Func<T, bool> canExecute)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        public bool CanExecute(object parameter)
        {
            if (_canExecute == null) return true;
            if (parameter == null) return _canExecute(default);
            return _canExecute(ConvertParameter(parameter));
        }

        public void Execute(object parameter)
        {
            _execute(ConvertParameter(parameter));
        }

        private static T ConvertParameter(object parameter)
        {
            if (parameter is T typed)
                return typed;

            // Handle cases like Guid → string, int → string, etc.
            if (typeof(T) == typeof(string))
                return (T)(object)parameter.ToString();

            return (T)Convert.ChangeType(parameter, typeof(T));
        }
    }
}
