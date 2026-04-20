using Microsoft.Extensions.DependencyInjection;
using NTP.Desktop.core;
using NTP.Desktop.model;
using NTP.Desktop.model.Exams;
using NTP.Desktop.model.Users;
using NTP.Desktop.service.Api;
using NTP.Desktop.service.Exams;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Threading;

namespace NTP.Desktop.viewModel.Exams
{
    /// <summary>
    /// Wraps ExamWithDetails + student's enrollment info for binding.
    /// </summary>
    public class StudentExamItem
    {
        public ExamWithDetails Exam { get; }
        public ExamEnrollment? Enrollment { get; }

        // Derived state
        public bool CanStart => Enrollment?.Status == ExamEnrollmentStatus.Registered
                                && IsWithinStartWindow;
        public bool IsInProgress => Enrollment?.Status == ExamEnrollmentStatus.Started;
        public bool IsSubmitted => Enrollment?.Status == ExamEnrollmentStatus.Submitted;
        public bool IsExpired => Enrollment?.Status == ExamEnrollmentStatus.Expired;

        private const int GraceMinutes = 10;

        /// <summary>
        /// Window: [ScheduledAt, ScheduledAt + GraceMinutes + DurationMinutes]
        /// Matches backend logic exactly.
        /// </summary>
        private bool IsWithinStartWindow
        {
            get
            {
                var now = DateTime.Now;
                var start = Exam.ScheduledAt.ToUniversalTime();
                var windowEnd = start.AddMinutes(GraceMinutes + Exam.DurationMinutes);
                return now >= start && now <= windowEnd;
            }
        }

        public string StatusDisplay => Enrollment?.Status switch
        {
            ExamEnrollmentStatus.Registered => IsWithinStartWindow ? "Ready to Start" : "Registered",
            ExamEnrollmentStatus.Started => "In Progress",
            ExamEnrollmentStatus.Submitted => "Submitted",
            ExamEnrollmentStatus.Expired => "Expired",
            ExamEnrollmentStatus.Cancelled => "Cancelled",
            _ => "Registered"
        };

        public StudentExamItem(ExamWithDetails exam, ExamEnrollment? enrollment)
        {
            Exam = exam;
            Enrollment = enrollment;
        }
    }

    public class StudentExamsViewModel : ObservableObject
    {
        private readonly IExamService _examService;
        private readonly User _currentUser;

        private List<StudentExamItem> _allItems = new();
        private ObservableCollection<StudentExamItem> _exams = new();
        private int _pageNumber = 1;
        private const int PageSize = 6;
        private string _error;
        private DispatcherTimer _refreshTimer;

        public ObservableCollection<StudentExamItem> Exams
        {
            get => _exams;
            set { _exams = value; OnPropertyChanged(); }
        }

        public int PageNumber
        {
            get => _pageNumber;
            set { _pageNumber = value; OnPropertyChanged(); }
        }

        public string Error
        {
            get => _error;
            set { _error = value; OnPropertyChanged(); }
        }

        // Set by MainViewModel to navigate to exam-taking screen
        public Action<Guid> SwitchToStartExamView { get; set; }

        public RelayCommand<StudentExamItem> StartExamCommand { get; }
        public RelayCommand<object> PreviousPageCommand { get; }
        public RelayCommand<object> NextPageCommand { get; }

        public StudentExamsViewModel(User user)
        {
            _currentUser = user;
            _examService = App.ServiceProvider.GetService<IExamService>();

            StartExamCommand = new RelayCommand<StudentExamItem>(
                item => SwitchToStartExamView?.Invoke(item.Exam.Id),
                item => item?.CanStart == true);

            PreviousPageCommand = new RelayCommand<object>(
                _ => { PageNumber--; UpdatePage(); },
                _ => PageNumber > 1);

            NextPageCommand = new RelayCommand<object>(
                _ => { PageNumber++; UpdatePage(); },
                _ => PageNumber * PageSize < _allItems.Count);

            LoadExams();

            // Refresh CanStart every 30 seconds so the button appears automatically
            _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
            _refreshTimer.Tick += (_, __) => UpdatePage();
            _refreshTimer.Start();
        }

        private async void LoadExams()
        {
            Error = null;
            try
            {
                // Load all exams + my enrollments in parallel
                var examsTask = _examService.GetExamsAsync();
                var enrollmentsTask = _examService.GetMyExamEnrollmentsAsync();
                await System.Threading.Tasks.Task.WhenAll(examsTask, enrollmentsTask);

                var exams = examsTask.Result ?? new List<ExamWithDetails>();
                var enrollments = enrollmentsTask.Result ?? new List<ExamEnrollment>();

                // Build items: enrolled exams only (Registered, Started, Submitted, Expired)
                var enrollmentMap = enrollments
                    .Where(e => e.Status != ExamEnrollmentStatus.Cancelled)
                    .ToDictionary(e => e.ExamId);

                _allItems = exams
                    .Where(e => enrollmentMap.ContainsKey(e.Id))
                    .Select(e => new StudentExamItem(e, enrollmentMap[e.Id]))
                    .OrderByDescending(i => i.Exam.ScheduledAt)
                    .ToList();

                PageNumber = 1;
                UpdatePage();
            }
            catch (ApiException ex)
            {
                Error = ex.Message;
            }
            catch
            {
                Error = "Could not load exams.";
            }
        }

        private void UpdatePage()
        {
            var paged = _allItems
                .Skip((PageNumber - 1) * PageSize)
                .Take(PageSize)
                .ToList();
            Exams = new ObservableCollection<StudentExamItem>(paged);
        }
    }
}
