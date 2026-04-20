using NTP.Desktop.core;
using NTP.Desktop.model;
using NTP.Desktop.model.Courses;
using NTP.Desktop.model.Users;
using NTP.Desktop.service.Api;
using NTP.Desktop.service.Courses;
using NTP.Desktop.service.Users;
using NTP.Desktop.view;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace NTP.Desktop.viewModel.Courses
{
    public class CreateCourseViewModel : ObservableObject
    {
        private readonly ICourseService _courseService;
        private readonly IUserService _userService;
        private User _currentUser;

        // Form fields
        private string _courseName;
        private CourseLevel _selectedLevel = CourseLevel.Basic;
        private DateTime _beginningDate;
        private string _maxParticipants;
        private string _duration;
        private CourseType _selectedCourseType;
        private string _description;

        // Director: professor selection
        private List<User> _availableProfessors = new();
        private User _selectedProfessor;

        // Error fields
        private string _courseNameError;
        private string _skillLevelError;
        private string _beginningDateError;
        private string _maxParticipantsError;
        private string _durationError;
        private string _courseTypeParamError;
        private string _professorError;
        private string _error;

        public Action<string> SwitchToTeacherCoursesView { get; set; }

        private List<CourseType> _courseTypes = new();
        public List<CourseType> CourseTypes
        {
            get => _courseTypes;
            set { _courseTypes = value; OnPropertyChanged(); }
        }

        public Array Levels => Enum.GetValues(typeof(CourseLevel));

        public bool IsDirectorMode => _currentUser?.Role == UserRole.Director;
        public Visibility ProfessorSelectorVisible => IsDirectorMode ? Visibility.Visible : Visibility.Collapsed;

        public CourseLevel SelectedLevel
        {
            get => _selectedLevel;
            set { _selectedLevel = value; OnPropertyChanged(); }
        }
        public string CourseName
        {
            get => _courseName;
            set { _courseName = value; OnPropertyChanged(); }
        }
        public DateTime BeginningDate
        {
            get => _beginningDate;
            set { _beginningDate = value; OnPropertyChanged(); }
        }
        public string MaxParticipants
        {
            get => _maxParticipants;
            set { _maxParticipants = value; OnPropertyChanged(); }
        }
        public string Duration
        {
            get => _duration;
            set { _duration = value; OnPropertyChanged(); }
        }
        public CourseType SelectedCourseType
        {
            get => _selectedCourseType;
            set { _selectedCourseType = value; OnPropertyChanged(); }
        }
        public string Description
        {
            get => _description;
            set { _description = value; OnPropertyChanged(); }
        }

        public List<User> AvailableProfessors
        {
            get => _availableProfessors;
            set { _availableProfessors = value; OnPropertyChanged(); }
        }
        public User SelectedProfessor
        {
            get => _selectedProfessor;
            set { _selectedProfessor = value; OnPropertyChanged(); }
        }

        // Error properties
        public string CourseNameError
        {
            get => _courseNameError;
            set { _courseNameError = value; OnPropertyChanged(); }
        }
        public string SkillLevelError
        {
            get => _skillLevelError;
            set { _skillLevelError = value; OnPropertyChanged(); }
        }
        public string BeginningDateError
        {
            get => _beginningDateError;
            set { _beginningDateError = value; OnPropertyChanged(); }
        }
        public string MaxParticipantsError
        {
            get => _maxParticipantsError;
            set { _maxParticipantsError = value; OnPropertyChanged(); }
        }
        public string DurationError
        {
            get => _durationError;
            set { _durationError = value; OnPropertyChanged(); }
        }
        public string CourseTypeParamError
        {
            get => _courseTypeParamError;
            set { _courseTypeParamError = value; OnPropertyChanged(); }
        }
        public string ProfessorError
        {
            get => _professorError;
            set { _professorError = value; OnPropertyChanged(); }
        }
        public string Error
        {
            get => _error;
            set { _error = value; OnPropertyChanged(); }
        }

        public RelayCommand<object> SubmitCommand { get; set; }

        // Constructor for Professor (create new course)
        public CreateCourseViewModel(User user)
        {
            _currentUser = user;
            _courseService = App.ServiceProvider.GetService<ICourseService>();
            _userService = App.ServiceProvider.GetService<IUserService>();
            _beginningDate = DateTime.Now.AddDays(14);
            SubmitCommand = new RelayCommand<object>(Submit, _ => true);
            LoadCourseTypes();
        }

        // Constructor for Director (create course + assign professor)
        public CreateCourseViewModel()
        {
            _courseService = App.ServiceProvider.GetService<ICourseService>();
            _userService = App.ServiceProvider.GetService<IUserService>();
            _beginningDate = DateTime.Now.AddDays(14);
            SubmitCommand = new RelayCommand<object>(Submit, _ => true);
            LoadCourseTypes();
        }

        public void SetDirectorUser(User director)
        {
            _currentUser = director;
            OnPropertyChanged(nameof(IsDirectorMode));
            OnPropertyChanged(nameof(ProfessorSelectorVisible));
            LoadProfessors();
        }

        private async void LoadCourseTypes()
        {
            try
            {
                CourseTypes = await _courseService.GetCourseTypesAsync();
            }
            catch
            {
                CourseTypes = new List<CourseType>();
            }
        }

        private async void LoadProfessors()
        {
            try
            {
                AvailableProfessors = await _userService.GetAllUsersAsync(UserRole.Professor);
            }
            catch
            {
                AvailableProfessors = new List<User>();
            }
        }

        private async void Submit(object? parameter)
        {
            ClearErrors();

            if (!ValidateInput()) return;

            try
            {
                int.TryParse(MaxParticipants, out var maxStudents);
                int.TryParse(Duration, out var durationWeeks);

                var dto = new CreateCourseDto
                {
                    Name = CourseName.Trim(),
                    Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim(),
                    CourseTypeId = SelectedCourseType.Id,
                    Level = SelectedLevel,
                    MaxStudents = maxStudents,
                    DurationWeeks = durationWeeks,
                    StartDate = BeginningDate.ToString("yyyy-MM-dd"),
                    ProfessorId = IsDirectorMode ? SelectedProfessor?.Id : null
                };

                await _courseService.CreateCourseAsync(dto);

                PopupMessageView successMsg = new PopupMessageView("SUCCESS", "Course created successfully!");
                successMsg.Show();

                SwitchToTeacherCoursesView?.Invoke("active");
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

            if (string.IsNullOrWhiteSpace(CourseName))
            {
                CourseNameError = "Course name is required";
                isValid = false;
            }

            if (BeginningDate <= DateTime.Now)
            {
                BeginningDateError = "Start date must be in the future";
                isValid = false;
            }

            if (!int.TryParse(MaxParticipants, out var maxStudents) || maxStudents <= 0)
            {
                MaxParticipantsError = "Enter a valid number > 0";
                isValid = false;
            }

            if (!int.TryParse(Duration, out var durationWeeks) || durationWeeks <= 0)
            {
                DurationError = "Enter a valid number > 0";
                isValid = false;
            }

            if (SelectedCourseType == null)
            {
                CourseTypeParamError = "Select a course type";
                isValid = false;
            }

            if (IsDirectorMode)
            {
                if (SelectedProfessor == null)
                {
                    ProfessorError = "Select a professor";
                    isValid = false;
                }
            }
            else if (_currentUser?.Role == UserRole.Professor && _currentUser.Skills != null)
            {
                bool hasMatchingSkill = _currentUser.Skills.Any(s =>
                    SkillLevelCovers(s.Level, SelectedLevel));

                if (!hasMatchingSkill)
                {
                    SkillLevelError = $"You need a skill at {SelectedLevel} level or higher";
                    isValid = false;
                }
            }

            return isValid;
        }

        private bool SkillLevelCovers(SkillLevel professorSkill, CourseLevel courseLevel)
        {
            int skillRank = professorSkill switch
            {
                SkillLevel.Basic => 0,
                SkillLevel.Intermediate => 1,
                SkillLevel.Advanced => 2,
                _ => -1
            };
            int courseRank = courseLevel switch
            {
                CourseLevel.Basic => 0,
                CourseLevel.Intermediate => 1,
                CourseLevel.Advanced => 2,
                _ => -1
            };
            return skillRank >= courseRank;
        }

        private void ClearErrors()
        {
            CourseNameError = null;
            SkillLevelError = null;
            BeginningDateError = null;
            MaxParticipantsError = null;
            DurationError = null;
            CourseTypeParamError = null;
            ProfessorError = null;
            Error = null;
        }
    }
}
