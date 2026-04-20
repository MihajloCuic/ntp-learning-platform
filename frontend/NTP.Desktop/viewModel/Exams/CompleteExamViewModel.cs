using Microsoft.Extensions.DependencyInjection;
using NTP.Desktop.core;
using NTP.Desktop.model;
using NTP.Desktop.model.Exams;
using NTP.Desktop.service.Api;
using NTP.Desktop.service.Exams;
using NTP.Desktop.view;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace NTP.Desktop.viewModel.Exams
{
    /// <summary>
    /// Wraps an ExamEnrollmentWithStudent for the director results view.
    /// Pass threshold: 60% of max_score.
    /// </summary>
    public class ExamResultItem
    {
        public ExamEnrollmentWithStudent Enrollment { get; }

        public string StudentName  => Enrollment.StudentFullName;
        public string StudentEmail => Enrollment.StudentEmail;
        public string ScoreDisplay => $"{Enrollment.Score ?? 0} / {Enrollment.MaxScore ?? 0}";

        public bool Passed =>
            Enrollment.Status == ExamEnrollmentStatus.Submitted
            && Enrollment.MaxScore > 0
            && (Enrollment.Score ?? 0) >= (int)Math.Ceiling(Enrollment.MaxScore.Value * 0.6);

        public string StatusDisplay => Enrollment.Status switch
        {
            ExamEnrollmentStatus.Submitted  => Passed ? "Passed"       : "Failed",
            ExamEnrollmentStatus.Started    => "Did not submit",
            ExamEnrollmentStatus.Expired    => "Expired",
            ExamEnrollmentStatus.Registered => "Did not attend",
            ExamEnrollmentStatus.Cancelled  => "Cancelled",
            _                               => Enrollment.Status.ToString()
        };

        public ExamResultItem(ExamEnrollmentWithStudent enrollment) => Enrollment = enrollment;
    }

    public class CompleteExamViewModel : ObservableObject
    {
        private readonly IExamService _examService;
        private readonly Guid _examId;

        private bool   _isLoading   = true;
        private bool   _isCompleting;
        private string _error;
        private string _examName;
        private string _examInfo;
        private bool   _canComplete;

        private ObservableCollection<ExamResultItem> _results = new();

        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); }
        }

        public bool IsCompleting
        {
            get => _isCompleting;
            set { _isCompleting = value; OnPropertyChanged(); }
        }

        public string Error
        {
            get => _error;
            set { _error = value; OnPropertyChanged(); }
        }

        public string ExamName
        {
            get => _examName;
            set { _examName = value; OnPropertyChanged(); }
        }

        public string ExamInfo
        {
            get => _examInfo;
            set { _examInfo = value; OnPropertyChanged(); }
        }

        /// <summary>True when exam status is GradingPending — enables the Complete button.</summary>
        public bool CanComplete
        {
            get => _canComplete;
            set { _canComplete = value; OnPropertyChanged(); }
        }

        public ObservableCollection<ExamResultItem> Results
        {
            get => _results;
            set { _results = value; OnPropertyChanged(); OnPropertyChanged(nameof(ResultsSummary)); }
        }

        public string ResultsSummary
        {
            get
            {
                if (Results == null || Results.Count == 0) return "No students enrolled";
                int passed  = Results.Count(r => r.Passed);
                int failed  = Results.Count - passed;
                return $"{Results.Count} students · {passed} passed · {failed} failed / did not attend";
            }
        }

        // Set by MainViewModel
        public Action SwitchToDirectorExams { get; set; }

        public RelayCommand<object> BackCommand { get; }
        public RelayCommand<object> CompleteExamCommand { get; }

        public CompleteExamViewModel(Guid examId)
        {
            _examId = examId;
            _examService = App.ServiceProvider.GetService<IExamService>();

            BackCommand = new RelayCommand<object>(
                _ => SwitchToDirectorExams?.Invoke(),
                _ => !IsCompleting);

            CompleteExamCommand = new RelayCommand<object>(
                _ => CompleteExam(),
                _ => CanComplete && !IsCompleting);

            LoadResults();
        }

        private async void LoadResults()
        {
            IsLoading = true;
            Error = null;
            try
            {
                var exam = await _examService.GetExamAsync(_examId);
                ExamName = exam.Name;
                ExamInfo = $"{exam.Level} · {exam.ScheduledAt:dd.MM.yyyy HH:mm} · {exam.DurationMinutes} min";
                CanComplete = exam.Status == ExamStatus.GradingPending;

                var results = await _examService.GetExamResultsAsync(_examId);
                var items = (results ?? new List<ExamEnrollmentWithStudent>())
                    .OrderByDescending(r => r.Score ?? 0)
                    .Select(r => new ExamResultItem(r))
                    .ToList();
                Results = new ObservableCollection<ExamResultItem>(items);
            }
            catch (ApiException ex)
            {
                Error = ex.Message;
            }
            catch
            {
                Error = "Could not load exam results.";
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async void CompleteExam()
        {
            IsCompleting = true;
            Error = null;
            try
            {
                await _examService.CompleteExamAsync(_examId);
                CanComplete = false;

                var popup = new PopupMessageView("SUCCESS",
                    "The exam has been marked as completed.");
                popup.ShowDialog();
                SwitchToDirectorExams?.Invoke();
            }
            catch (ApiException ex)
            {
                Error = ex.Message;
            }
            catch
            {
                Error = "Could not complete exam. Please try again.";
            }
            finally
            {
                IsCompleting = false;
            }
        }
    }
}
