using Microsoft.Extensions.DependencyInjection;
using NTP.Desktop.core;
using NTP.Desktop.model;
using NTP.Desktop.model.Courses;
using NTP.Desktop.model.Exams;
using NTP.Desktop.service.Api;
using NTP.Desktop.service.Courses;
using NTP.Desktop.service.Exams;
using NTP.Desktop.view;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;

namespace NTP.Desktop.viewModel.Exams
{
    public class SmartExamMakingViewModel : ObservableObject
    {
        private readonly IExamService _examService;
        private readonly ICourseService _courseService;

        // ── Form fields ──

        private string _examName = string.Empty;
        private CourseType _selectedCourseType;
        private CourseLevel? _selectedLevel;
        private DateTime? _scheduledDate;
        private string _scheduledTime = "09:00";
        private string _durationMinutes = "60";
        private string _maxStudents = "30";

        private string _error;
        private string _success;
        private bool _isLoading;

        public ObservableCollection<CourseType> CourseTypes { get; private set; } = new();
        public Array Levels => Enum.GetValues(typeof(CourseLevel));

        public List<string> TimeSlots { get; } = new List<string>
        {
            "08:00", "09:00", "10:00", "11:00", "12:00",
            "13:00", "14:00", "15:00", "16:00", "17:00", "18:00"
        };

        public string ExamName
        {
            get => _examName;
            set { _examName = value; OnPropertyChanged(); }
        }

        public CourseType SelectedCourseType
        {
            get => _selectedCourseType;
            set { _selectedCourseType = value; OnPropertyChanged(); }
        }

        public CourseLevel? SelectedLevel
        {
            get => _selectedLevel;
            set { _selectedLevel = value; OnPropertyChanged(); }
        }

        public DateTime? ScheduledDate
        {
            get => _scheduledDate;
            set { _scheduledDate = value; OnPropertyChanged(); }
        }

        public string ScheduledTime
        {
            get => _scheduledTime;
            set { _scheduledTime = value; OnPropertyChanged(); }
        }

        public string DurationMinutes
        {
            get => _durationMinutes;
            set { _durationMinutes = value; OnPropertyChanged(); }
        }

        public string MaxStudents
        {
            get => _maxStudents;
            set { _maxStudents = value; OnPropertyChanged(); }
        }

        public string Error
        {
            get => _error;
            set { _error = value; OnPropertyChanged(); }
        }

        public string Success
        {
            get => _success;
            set { _success = value; OnPropertyChanged(); }
        }

        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); }
        }

        // Action set by MainViewModel
        public Action SwitchToDirectorExams { get; set; }

        // Commands
        public RelayCommand<object> CreateSmartExamCommand { get; private set; }
        public RelayCommand<object> BackCommand { get; private set; }

        public SmartExamMakingViewModel()
        {
            _examService = App.ServiceProvider.GetService<IExamService>();
            _courseService = App.ServiceProvider.GetService<ICourseService>();

            CreateSmartExamCommand = new RelayCommand<object>(_ => CreateSmartExam(), _ => !IsLoading);
            BackCommand = new RelayCommand<object>(_ => SwitchToDirectorExams?.Invoke(), _ => true);

            LoadCourseTypes();
        }

        private async void LoadCourseTypes()
        {
            try
            {
                var types = await _courseService.GetCourseTypesAsync();
                CourseTypes.Clear();
                if (types != null)
                    foreach (var t in types)
                        CourseTypes.Add(t);
            }
            catch { }
        }

        private async void CreateSmartExam()
        {
            Error = null;
            Success = null;

            // Validate
            if (string.IsNullOrWhiteSpace(ExamName))
            { Error = "Exam name is required."; return; }

            if (SelectedCourseType == null)
            { Error = "Please select a course type."; return; }

            if (!SelectedLevel.HasValue)
            { Error = "Please select a level."; return; }

            if (!ScheduledDate.HasValue)
            { Error = "Please select a scheduled date."; return; }

            if (!TimeSpan.TryParse(ScheduledTime, out var time))
            { Error = "Invalid time format. Use HH:mm."; return; }

            if (!int.TryParse(DurationMinutes, out var duration) || duration <= 0)
            { Error = "Duration must be a positive number."; return; }

            if (!int.TryParse(MaxStudents, out var maxStudents) || maxStudents <= 0)
            { Error = "Max students must be a positive number."; return; }

            var scheduledAt = ScheduledDate.Value.Date + time;
            if (scheduledAt <= DateTime.Now)
            { Error = "Scheduled time must be in the future."; return; }

            var dto = new CreateExamDto
            {
                Name = ExamName.Trim(),
                CourseTypeId = SelectedCourseType.Id,
                Level = SelectedLevel.Value,
                ScheduledAt = scheduledAt.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ"),
                DurationMinutes = duration,
                MaxStudents = maxStudents
            };

            IsLoading = true;
            try
            {
                var exam = await _examService.CreateExamDirectorAsync(dto);
                Success = $"Exam \"{exam.Name}\" created successfully! A professor has been automatically assigned.";
                PopupMessageView errorPopup = new PopupMessageView("SUCCESS", Success);
                errorPopup.ShowDialog();

                // Reset form
                ExamName = string.Empty;
                SelectedCourseType = null;
                SelectedLevel = null;
                ScheduledDate = null;
                ScheduledTime = "09:00";
                DurationMinutes = "60";
                MaxStudents = "30";
            }
            catch (ApiException ex)
            {
                PopupMessageView errorPopup = new PopupMessageView("ERROR", ex.Message);
                errorPopup.ShowDialog();
            }
            catch
            {
                PopupMessageView errorPopup = new PopupMessageView("ERROR", "Could not create exam. Please try again.");
                errorPopup.ShowDialog();
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}
