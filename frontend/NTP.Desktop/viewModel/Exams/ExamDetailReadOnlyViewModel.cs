using Microsoft.Extensions.DependencyInjection;
using NTP.Desktop.core;
using NTP.Desktop.model;
using NTP.Desktop.model.Exams;
using NTP.Desktop.model.Users;
using NTP.Desktop.service.Api;
using NTP.Desktop.service.Exams;
using System;
using System.Linq;
using System.Windows;

namespace NTP.Desktop.viewModel.Exams
{
    public class ExamDetailReadOnlyViewModel : ObservableObject
    {
        private readonly IExamService _examService;
        private readonly Guid _examId;
        private readonly User _currentUser;

        private ExamWithDetails _exam;
        private ExamEnrollment _myEnrollment;
        private int _questionCount;
        private double? _averageScore;
        private string _error;
        private bool _isLoading;

        public ExamWithDetails Exam
        {
            get => _exam;
            set
            {
                _exam = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ScheduledAtDisplay));
            }
        }

        public ExamEnrollment MyEnrollment
        {
            get => _myEnrollment;
            set
            {
                _myEnrollment = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(MyEnrollmentVisible));
                OnPropertyChanged(nameof(NotEnrolledVisible));
                OnPropertyChanged(nameof(MyStatusDisplay));
                OnPropertyChanged(nameof(MyScoreDisplay));
                OnPropertyChanged(nameof(MyScoreVisible));
                OnPropertyChanged(nameof(MyPassedDisplay));
                OnPropertyChanged(nameof(MyPassedVisible));
            }
        }

        public int QuestionCount
        {
            get => _questionCount;
            set { _questionCount = value; OnPropertyChanged(); }
        }

        public double? AverageScore
        {
            get => _averageScore;
            set
            {
                _averageScore = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(AverageScoreDisplay));
                OnPropertyChanged(nameof(AverageScoreVisible));
            }
        }

        public string Error { get => _error; set { _error = value; OnPropertyChanged(); } }
        public bool IsLoading { get => _isLoading; set { _isLoading = value; OnPropertyChanged(); } }

        public Visibility StudentSectionVisible =>
            _currentUser?.Role == UserRole.Student ? Visibility.Visible : Visibility.Collapsed;
        public Visibility StaffSectionVisible =>
            (_currentUser?.Role == UserRole.Professor || _currentUser?.Role == UserRole.Director)
                ? Visibility.Visible : Visibility.Collapsed;

        public string ScheduledAtDisplay => _exam?.ScheduledAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm") ?? "—";

        public Visibility MyEnrollmentVisible =>
            _myEnrollment != null ? Visibility.Visible : Visibility.Collapsed;
        public Visibility NotEnrolledVisible =>
            _myEnrollment == null ? Visibility.Visible : Visibility.Collapsed;
        public string MyStatusDisplay => _myEnrollment?.Status.ToString() ?? "Not enrolled";

        public string MyScoreDisplay =>
            _myEnrollment?.Score != null && _myEnrollment.MaxScore != null
                ? $"{_myEnrollment.Score}/{_myEnrollment.MaxScore}"
                : "—";
        public Visibility MyScoreVisible =>
            _myEnrollment?.Score != null ? Visibility.Visible : Visibility.Collapsed;

        public string MyPassedDisplay
        {
            get
            {
                if (_myEnrollment?.Score == null || _myEnrollment.MaxScore == null || _myEnrollment.MaxScore == 0)
                    return "—";
                var pct = (double)_myEnrollment.Score.Value / _myEnrollment.MaxScore.Value;
                return pct >= 0.5 ? "Passed" : "Failed";
            }
        }
        public Visibility MyPassedVisible =>
            _myEnrollment?.Status == ExamEnrollmentStatus.Submitted
                ? Visibility.Visible : Visibility.Collapsed;

        public string AverageScoreDisplay =>
            _averageScore.HasValue ? $"{_averageScore.Value:F1}%" : "—";
        public Visibility AverageScoreVisible =>
            _averageScore.HasValue ? Visibility.Visible : Visibility.Collapsed;

        public Action BackAction { get; set; }
        public RelayCommand<object> BackCommand { get; }

        public ExamDetailReadOnlyViewModel(Guid examId, User currentUser)
        {
            _examService = App.ServiceProvider.GetService<IExamService>();
            _examId = examId;
            _currentUser = currentUser;

            BackCommand = new RelayCommand<object>(_ => BackAction?.Invoke(), _ => true);
            LoadAsync();
        }

        private async void LoadAsync()
        {
            IsLoading = true;
            Error = null;
            try
            {
                Exam = await _examService.GetExamAsync(_examId);

                if (_currentUser?.Role == UserRole.Student)
                {
                    try
                    {
                        var enrollments = await _examService.GetMyExamEnrollmentsAsync();
                        MyEnrollment = enrollments?.FirstOrDefault(e => e.ExamId == _examId);
                    }
                    catch { }
                }
                else
                {
                    // Staff: try to load questions + results for aggregates
                    try
                    {
                        var questions = await _examService.GetExamQuestionsAsync(_examId);
                        QuestionCount = questions?.Count ?? 0;
                    }
                    catch { }

                    if (_exam?.Status == ExamStatus.Completed || _exam?.Status == ExamStatus.GradingPending)
                    {
                        try
                        {
                            var results = await _examService.GetExamResultsAsync(_examId);
                            var scored = results?.Where(r => r.Score.HasValue && r.MaxScore.HasValue && r.MaxScore > 0).ToList();
                            if (scored != null && scored.Count > 0)
                            {
                                AverageScore = scored.Average(r => (double)r.Score.Value / r.MaxScore.Value) * 100.0;
                            }
                        }
                        catch { }
                    }
                }
            }
            catch (ApiException ex) { Error = ex.Message; }
            catch { Error = "Could not load exam."; }
            finally { IsLoading = false; }
        }
    }
}
