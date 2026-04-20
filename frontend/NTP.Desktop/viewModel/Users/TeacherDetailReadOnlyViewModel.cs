using Microsoft.Extensions.DependencyInjection;
using NTP.Desktop.core;
using NTP.Desktop.model;
using NTP.Desktop.model.Courses;
using NTP.Desktop.model.Exams;
using NTP.Desktop.model.Users;
using NTP.Desktop.service.Api;
using NTP.Desktop.service.Courses;
using NTP.Desktop.service.Exams;
using NTP.Desktop.service.Users;
using System;
using System.Linq;
using System.Windows;

namespace NTP.Desktop.viewModel.Users
{
    public class TeacherDetailReadOnlyViewModel : ObservableObject
    {
        private readonly IUserService _userService;
        private readonly ICourseService _courseService;
        private readonly IExamService _examService;
        private readonly Guid _teacherId;

        private User _teacher;
        private int _activeCoursesCount;
        private int _activeExamsCount;
        private string _error;
        private bool _isLoading;

        public User Teacher
        {
            get => _teacher;
            set
            {
                _teacher = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(GradeDisplay));
                OnPropertyChanged(nameof(BirthdayDisplay));
                OnPropertyChanged(nameof(HasSkills));
            }
        }

        public int ActiveCoursesCount { get => _activeCoursesCount; set { _activeCoursesCount = value; OnPropertyChanged(); } }
        public int ActiveExamsCount { get => _activeExamsCount; set { _activeExamsCount = value; OnPropertyChanged(); } }

        public string Error { get => _error; set { _error = value; OnPropertyChanged(); } }
        public bool IsLoading { get => _isLoading; set { _isLoading = value; OnPropertyChanged(); } }

        public string GradeDisplay => _teacher?.Grade?.ToString() ?? "—";
        public string BirthdayDisplay => _teacher?.Birthday.ToString("dd.MM.yyyy") ?? "—";
        public bool HasSkills => _teacher?.Skills != null && _teacher.Skills.Count > 0;

        public Action BackAction { get; set; }
        public RelayCommand<object> BackCommand { get; }

        public TeacherDetailReadOnlyViewModel(Guid teacherId)
        {
            _userService = App.ServiceProvider.GetService<IUserService>();
            _courseService = App.ServiceProvider.GetService<ICourseService>();
            _examService = App.ServiceProvider.GetService<IExamService>();
            _teacherId = teacherId;

            BackCommand = new RelayCommand<object>(_ => BackAction?.Invoke(), _ => true);
            LoadAsync();
        }

        private async void LoadAsync()
        {
            IsLoading = true;
            Error = null;
            try
            {
                Teacher = await _userService.GetUserByIdAsync(_teacherId);

                try
                {
                    var courses = await _courseService.GetCoursesAsync(new CourseFilter { ProfessorId = _teacherId });
                    ActiveCoursesCount = courses?.Count(c => c.Status != CourseStatus.Completed) ?? 0;
                }
                catch { }

                try
                {
                    var exams = await _examService.GetExamsAsync(new ExamFilter());
                    ActiveExamsCount = exams?.Count(e => e.ProfessorId == _teacherId && e.Status != ExamStatus.Completed) ?? 0;
                }
                catch { }
            }
            catch (ApiException ex) { Error = ex.Message; }
            catch { Error = "Could not load teacher."; }
            finally { IsLoading = false; }
        }
    }
}
