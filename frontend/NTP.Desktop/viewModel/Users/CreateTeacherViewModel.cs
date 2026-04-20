using NTP.Desktop.core;
using NTP.Desktop.model;
using NTP.Desktop.model.Users;
using NTP.Desktop.service.Api;
using NTP.Desktop.service.Users;
using NTP.Desktop.view;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace NTP.Desktop.viewModel.Users
{
    public class CreateTeacherViewModel : ObservableObject
    {
        private readonly IUserService _userService;

        private string _name;
        private string _surname;
        private string _email;
        private string _phoneNumber;
        private DateTime _birthday;
        private string _password;
        private string _confirmPassword;

        private string _nameError;
        private string _surnameError;
        private string _emailError;
        private string _phoneNumberError;
        private string _birthdayError;
        private string _passwordError;
        private string _confirmPasswordError;
        private string _skillError;
        private string _error;

        public Action CloseAction { get; set; }
        public string Gender { get; set; } = "Male";

        private string _newSkillName;
        public string NewSkillName
        {
            get => _newSkillName;
            set { _newSkillName = value; OnPropertyChanged(); }
        }

        private SkillLevel _newSkillLevel = SkillLevel.Basic;
        public SkillLevel NewSkillLevel
        {
            get => _newSkillLevel;
            set { _newSkillLevel = value; OnPropertyChanged(); }
        }

        public ObservableCollection<Skill> Skills { get; } = new();

        public Array SkillLevels => Enum.GetValues(typeof(SkillLevel));

        public string Name
        {
            get => _name;
            set { _name = value; OnPropertyChanged(); }
        }
        public string Surname
        {
            get => _surname;
            set { _surname = value; OnPropertyChanged(); }
        }
        public string Email
        {
            get => _email;
            set { _email = value; OnPropertyChanged(); }
        }
        public string PhoneNumber
        {
            get => _phoneNumber;
            set { _phoneNumber = value; OnPropertyChanged(); }
        }
        public DateTime Birthday
        {
            get => _birthday;
            set { _birthday = value; OnPropertyChanged(); }
        }
        public string Password
        {
            get => _password;
            set { _password = value; OnPropertyChanged(); }
        }
        public string ConfirmPassword
        {
            get => _confirmPassword;
            set { _confirmPassword = value; OnPropertyChanged(); }
        }

        public string NameError
        {
            get => _nameError;
            set { _nameError = value; OnPropertyChanged(); }
        }
        public string SurnameError
        {
            get => _surnameError;
            set { _surnameError = value; OnPropertyChanged(); }
        }
        public string EmailError
        {
            get => _emailError;
            set { _emailError = value; OnPropertyChanged(); }
        }
        public string PhoneNumberError
        {
            get => _phoneNumberError;
            set { _phoneNumberError = value; OnPropertyChanged(); }
        }
        public string BirthdayError
        {
            get => _birthdayError;
            set { _birthdayError = value; OnPropertyChanged(); }
        }
        public string PasswordError
        {
            get => _passwordError;
            set { _passwordError = value; OnPropertyChanged(); }
        }
        public string ConfirmPasswordError
        {
            get => _confirmPasswordError;
            set { _confirmPasswordError = value; OnPropertyChanged(); }
        }
        public string SkillError
        {
            get => _skillError;
            set { _skillError = value; OnPropertyChanged(); }
        }
        public string Error
        {
            get => _error;
            set { _error = value; OnPropertyChanged(); }
        }

        public RelayCommand<string> GenderCommand { get; set; }
        public RelayCommand<object> SubmitCommand { get; set; }
        public RelayCommand<object> AddSkillCommand { get; set; }
        public RelayCommand<Skill> RemoveSkillCommand { get; set; }

        public CreateTeacherViewModel()
        {
            _userService = App.ServiceProvider.GetService<IUserService>();
            _birthday = DateTime.Now.AddYears(-25);

            GenderCommand = new RelayCommand<string>(SetGender, _ => true);
            SubmitCommand = new RelayCommand<object>(Submit, _ => true);
            AddSkillCommand = new RelayCommand<object>(AddSkill, _ => true);
            RemoveSkillCommand = new RelayCommand<Skill>(RemoveSkill, _ => true);
        }

        private void SetGender(string gender) { Gender = gender; }

        private void AddSkill(object? parameter)
        {
            SkillError = null;
            var name = (NewSkillName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                SkillError = "Skill name is required";
                return;
            }
            if (Skills.Any(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                SkillError = "This skill is already added";
                return;
            }

            Skills.Add(new Skill { Name = name, Level = NewSkillLevel });
            NewSkillName = string.Empty;
            NewSkillLevel = SkillLevel.Basic;
        }

        private void RemoveSkill(Skill? skill)
        {
            if (skill != null)
            {
                Skills.Remove(skill);
            }
        }

        private async void Submit(object? parameter)
        {
            ClearErrors();

            if (!ValidateInput()) return;

            try
            {
                Enum.TryParse<model.Gender>(Gender, out var genderEnum);

                var dto = new CreateUserDto
                {
                    Email = Email,
                    Password = Password,
                    FirstName = Name,
                    LastName = Surname,
                    Role = UserRole.Professor,
                    Gender = genderEnum,
                    Birthday = Birthday.ToString("yyyy-MM-dd"),
                    Phone = PhoneNumber,
                    Skills = Skills.ToList()
                };

                await _userService.CreateUserAsync(dto);
                PopupMessageView successMessage = new PopupMessageView("SUCCESS", "Professor created successfully!");
                successMessage.Show();
                CloseAction?.Invoke();
            }
            catch (ApiException ex)
            {
                Error = ex.Message;
            }
            catch (Exception)
            {
                Error = "Connection error. Please try again.";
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
            if (string.IsNullOrWhiteSpace(Email))
            {
                EmailError = "Email is required";
                isValid = false;
            }
            if (string.IsNullOrWhiteSpace(Password))
            {
                PasswordError = "Password is required";
                isValid = false;
            }
            if (Password != ConfirmPassword)
            {
                ConfirmPasswordError = "Passwords do not match!";
                isValid = false;
            }
            if (Skills.Count == 0)
            {
                SkillError = "Add at least one skill";
                isValid = false;
            }

            return isValid;
        }

        private void ClearErrors()
        {
            NameError = null;
            SurnameError = null;
            EmailError = null;
            PhoneNumberError = null;
            BirthdayError = null;
            PasswordError = null;
            ConfirmPasswordError = null;
            SkillError = null;
            Error = null;
        }
    }
}
