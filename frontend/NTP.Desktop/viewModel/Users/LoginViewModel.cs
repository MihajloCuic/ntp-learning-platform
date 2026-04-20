using System;
using System.Threading.Tasks;
using NTP.Desktop.core;
using NTP.Desktop.service.Api;
using Microsoft.Extensions.DependencyInjection;

namespace NTP.Desktop.viewModel.Users
{
    public class LoginViewModel : ObservableObject
    {
        private readonly AuthService _authService;

        private string _username;
        private string _password;
        private bool _isUsernameValid = true;
        private bool _isPasswordValid = true;
        private string _errorMessage;
        private bool _isLoading;

        public string Username
        {
            get { return _username; }
            set
            {
                _username = value;
                OnPropertyChanged();
            }
        }
        public string Password
        {
            get { return _password; }
            set
            {
                _password = value;
                OnPropertyChanged();
            }
        }

        public bool IsUsernameValid
        {
            get { return _isUsernameValid; }
            set
            {
                _isUsernameValid = value;
                OnPropertyChanged();
            }
        }

        public bool IsPasswordValid
        {
            get { return _isPasswordValid; }
            set
            {
                _isPasswordValid = value;
                OnPropertyChanged();
            }
        }

        public string ErrorMessage
        {
            get { return _errorMessage; }
            set
            {
                _errorMessage = value;
                OnPropertyChanged();
            }
        }

        public bool IsLoading
        {
            get { return _isLoading; }
            set
            {
                _isLoading = value;
                OnPropertyChanged();
            }
        }

        public RelayCommand<object> LoginCommand { get; set; }
        public RelayCommand<object> RegisterCommand { get; set; }
        public Action CloseAction { get; set; }

        public LoginViewModel()
        {
            _authService = App.ServiceProvider.GetService<AuthService>();
            LoginCommand = new RelayCommand<object>(Login, CanLogin);
            RegisterCommand = new RelayCommand<object>(OpenRegisterWindow, CanOpenRegisterWindow);
        }

        public bool CanLogin(object? parameter)
        {
            return !_isLoading;
        }

        private async void Login(object? parameter)
        {
            try
            {
                IsLoading = true;
                IsUsernameValid = true;
                IsPasswordValid = true;
                ErrorMessage = null;

                var user = await _authService.LoginAsync(Username, Password);
                MainWindow window = new MainWindow(user);
                window.Show();
                CloseAction();
            }
            catch (ApiException ex)
            {
                IsUsernameValid = false;
                IsPasswordValid = false;
                ErrorMessage = ex.Message;
            }
            catch (Exception ex)
            {
                ErrorMessage = "Connection error. Please try again.";
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void OpenRegisterWindow(object? parameter)
        {
            var registerWindow = new view.Users.Register();
            registerWindow.Show();
            CloseAction();
        }

        private bool CanOpenRegisterWindow(object? parameter)
        {
            return true;
        }
    }
}
