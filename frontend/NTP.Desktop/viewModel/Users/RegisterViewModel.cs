using NTP.Desktop.core;
using NTP.Desktop.model;
using NTP.Desktop.model.Auth;
using NTP.Desktop.model.Users;
using NTP.Desktop.service.Api;
using NTP.Desktop.service.Users;
using NTP.Desktop.view;
using NTP.Desktop.view.Users;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Windows;

namespace NTP.Desktop.viewModel.Users
{
    public class RegisterViewModel : ObservableObject
    {
        private readonly AuthService _authService;
        private readonly IUserService _userService;
        private User? _existingUser;
        private User? _directorUser; // set when a director is editing a professor
        private bool _isEditMode;

        private string _name;
        private string _surname;
        private string _phoneNumber;
        private string _email;
        private DateTime _birthday;
        private string _password;
        private string _confirmPassword;

        private string _nameError;
        private string _surnameError;
        private string _phoneNumberError;
        private string _emailError;
        private string _birthdayError;
        private string _passwordError;
        private string _confirmPasswordError;
        private string _genderError;

        private Visibility _deleteBtnVisibility = Visibility.Hidden;
        private bool _isDeleteBtnEnabled = false;

        public Visibility DeleteBtnVisibility
        {
            get { return _deleteBtnVisibility; }
            set { _deleteBtnVisibility = value; OnPropertyChanged(); }
        }
        public bool IsDeleteBtnEnabled
        {
            get { return _isDeleteBtnEnabled; }
            set { _isDeleteBtnEnabled = value; OnPropertyChanged(); }
        }

        public string Name
        {
            get { return _name; }
            set { _name = value; OnPropertyChanged(); }
        }
        public string Surname
        {
            get { return _surname; }
            set { _surname = value; OnPropertyChanged(); }
        }
        public string PhoneNumber
        {
            get { return _phoneNumber; }
            set { _phoneNumber = value; OnPropertyChanged(); }
        }
        public string Email
        {
            get { return _email; }
            set { _email = value; OnPropertyChanged(); }
        }
        public DateTime Birthday
        {
            get { return _birthday; }
            set { _birthday = value; OnPropertyChanged(); }
        }
        public string Password
        {
            get { return _password; }
            set { _password = value; OnPropertyChanged(); }
        }
        public string ConfirmPassword
        {
            get { return _confirmPassword; }
            set { _confirmPassword = value; OnPropertyChanged(); }
        }

        public string NameError
        {
            get { return _nameError; }
            set { _nameError = value; OnPropertyChanged(); }
        }
        public string SurnameError
        {
            get { return _surnameError; }
            set { _surnameError = value; OnPropertyChanged(); }
        }
        public string PhoneNumberError
        {
            get { return _phoneNumberError; }
            set { _phoneNumberError = value; OnPropertyChanged(); }
        }
        public string EmailError
        {
            get { return _emailError; }
            set { _emailError = value; OnPropertyChanged(); }
        }
        public string BirthdayError
        {
            get { return _birthdayError; }
            set { _birthdayError = value; OnPropertyChanged(); }
        }
        public string PasswordError
        {
            get { return _passwordError; }
            set { _passwordError = value; OnPropertyChanged(); }
        }
        public string ConfirmPasswordError
        {
            get { return _confirmPasswordError; }
            set { _confirmPasswordError = value; OnPropertyChanged(); }
        }
        public string GenderError
        {
            get { return _genderError; }
            set { _genderError = value; OnPropertyChanged(); }
        }

        public string Gender { get; set; }

        public RelayCommand<string> GenderCommand { get; set; }
        public RelayCommand<object> RegisterCommand { get; set; }
        public RelayCommand<object> LoginCommand { get; set; }
        public RelayCommand<object> DeleteTeacherCommand { get; set; }
        public Action CloseAction { get; set; }

        // New student registration
        public RegisterViewModel()
        {
            _authService = App.ServiceProvider.GetService<AuthService>();
            _userService = App.ServiceProvider.GetService<IUserService>();
            _birthday = DateTime.Now;
            Gender = "Male";
            _isEditMode = false;
            _existingUser = null;
            _directorUser = null;

            RegisterCommand = new RelayCommand<object>(Register, CanRegister);
            LoginCommand = new RelayCommand<object>(OpenLoginWindow, CanOpenLoginWindow);
            GenderCommand = new RelayCommand<string>(SetGender, CanSetGender);
        }

        // Edit own profile (student, professor, or director editing themselves)
        public RegisterViewModel(User user)
        {
            _authService = App.ServiceProvider.GetService<AuthService>();
            _userService = App.ServiceProvider.GetService<IUserService>();
            _existingUser = user;
            _directorUser = null;
            _isEditMode = true;
            PopulateFieldsFromUser(user);

            RegisterCommand = new RelayCommand<object>(Register, CanRegister);
            LoginCommand = new RelayCommand<object>(OpenLoginWindow, CanOpenLoginWindow);
            GenderCommand = new RelayCommand<string>(SetGender, CanSetGender);
        }

        // Director editing a professor
        public RegisterViewModel(User professor, User director)
        {
            _authService = App.ServiceProvider.GetService<AuthService>();
            _userService = App.ServiceProvider.GetService<IUserService>();
            _existingUser = professor;
            _directorUser = director;
            _isEditMode = true;
            PopulateFieldsFromUser(professor);

            DeleteBtnVisibility = Visibility.Visible;
            IsDeleteBtnEnabled = true;

            RegisterCommand = new RelayCommand<object>(Register, CanRegister);
            LoginCommand = new RelayCommand<object>(OpenLoginWindow, CanOpenLoginWindow);
            GenderCommand = new RelayCommand<string>(SetGender, CanSetGender);
            DeleteTeacherCommand = new RelayCommand<object>(DeleteTeacher, CanDeleteTeacher);
        }

        private void PopulateFieldsFromUser(User user)
        {
            _birthday = user.Birthday;
            Gender = user.Gender.ToString();
            Name = user.FirstName;
            Surname = user.LastName;
            Email = user.Email;
            PhoneNumber = user.Phone;
        }

        private bool CanSetGender(string gender) { return true; }
        private void SetGender(string gender) { Gender = gender; }

        private bool CanDeleteTeacher(object? parameter) { return _existingUser != null; }
        private async void DeleteTeacher(object? parameter)
        {
            try
            {
                if (_existingUser == null) return;
                await _userService.DeleteUserAsync(_existingUser.Id);
                PopupMessageView successMessage = new PopupMessageView("SUCCESS", "Teacher deleted successfully!");
                successMessage.Show();
                // Return to director's main window
                MainWindow mainWindow = new MainWindow(_directorUser ?? _authService.CurrentUser);
                mainWindow.Show();
                CloseAction();
            }
            catch (ApiException ex)
            {
                PopupMessageView errorMessage = new PopupMessageView("ERROR", ex.Message);
                errorMessage.Show();
            }
        }

        private bool CanRegister(object? parameter) { return true; }
        private async void Register(object? parameter)
        {
            ClearErrors();

            if (!ValidateInput()) return;

            try
            {
                Enum.TryParse<model.Gender>(Gender, out var genderEnum);

                if (_isEditMode && _existingUser != null)
                {
                    var dto = new UpdateUserDto
                    {
                        FirstName = Name,
                        LastName = Surname,
                        Gender = genderEnum,
                        Birthday = Birthday.ToString("yyyy-MM-dd"),
                        Phone = PhoneNumber
                    };

                    if (_directorUser != null)
                    {
                        // Director editing a professor — use admin endpoint
                        await _userService.UpdateUserAsync(_existingUser.Id, dto);
                        PopupMessageView successMessage = new PopupMessageView("SUCCESS", "Professor updated successfully!");
                        successMessage.Show();
                        MainWindow mainWindow = new MainWindow(_directorUser);
                        mainWindow.Show();
                    }
                    else
                    {
                        // User editing own profile — use /me endpoint
                        var updatedUser = await _userService.UpdateMeAsync(dto);
                        PopupMessageView successMessage = new PopupMessageView("SUCCESS", "Profile updated successfully!");
                        successMessage.Show();
                        MainWindow mainWindow = new MainWindow(updatedUser);
                        mainWindow.Show();
                    }
                }
                else
                {
                    // New registration
                    var dto = new RegisterDto
                    {
                        Email = Email,
                        Password = Password,
                        FirstName = Name,
                        LastName = Surname,
                        Gender = genderEnum,
                        Birthday = Birthday.ToString("yyyy-MM-dd"),
                        Phone = PhoneNumber
                    };
                    await _authService.RegisterAsync(dto);
                    // Clear session — user should login after registration
                    _authService.ClearSession();
                    PopupMessageView successMessage = new PopupMessageView("SUCCESS", "Account created successfully!");
                    successMessage.Show();
                    Login loginWindow = new Login();
                    loginWindow.Show();
                }
                CloseAction();
            }
            catch (ApiException ex)
            {
                EmailError = ex.Message;
            }
            catch (Exception)
            {
                EmailError = "Connection error. Please try again.";
            }
        }

        private bool ValidateInput()
        {
            bool isValid = true;

            if (string.IsNullOrWhiteSpace(Name))
            {
                NameError = "Name is required";
                isValid = false;
            }
            if (string.IsNullOrWhiteSpace(Surname))
            {
                SurnameError = "Surname is required";
                isValid = false;
            }
            if (!_isEditMode && string.IsNullOrWhiteSpace(Email))
            {
                EmailError = "Email is required";
                isValid = false;
            }
            if (!_isEditMode && string.IsNullOrWhiteSpace(Password))
            {
                PasswordError = "Password is required";
                isValid = false;
            }
            if (!_isEditMode && Password != ConfirmPassword)
            {
                ConfirmPasswordError = "Passwords do not match!";
                isValid = false;
            }

            return isValid;
        }

        private void ClearErrors()
        {
            NameError = null;
            SurnameError = null;
            PhoneNumberError = null;
            EmailError = null;
            BirthdayError = null;
            PasswordError = null;
            ConfirmPasswordError = null;
            GenderError = null;
        }

        private bool CanOpenLoginWindow(object? parameter) { return true; }
        private void OpenLoginWindow(object? parameter)
        {
            Login loginWindow = new Login();
            loginWindow.Show();
            CloseAction();
        }
    }
}
