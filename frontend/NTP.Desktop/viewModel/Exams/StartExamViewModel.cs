using Microsoft.Extensions.DependencyInjection;
using NTP.Desktop.core;
using NTP.Desktop.model.Exams;
using NTP.Desktop.service.Api;
using NTP.Desktop.service.Exams;
using NTP.Desktop.view;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Threading;

namespace NTP.Desktop.viewModel.Exams
{
    /// <summary>
    /// One question wrapper — tracks which answer the student selected.
    /// </summary>
    public class ExamQuestionItem : ObservableObject
    {
        public QuestionWithAnswersStudent Question { get; }

        private Guid? _selectedAnswerId;
        public Guid? SelectedAnswerId
        {
            get => _selectedAnswerId;
            set { _selectedAnswerId = value; OnPropertyChanged(); }
        }

        public ExamQuestionItem(QuestionWithAnswersStudent question)
        {
            Question = question;
        }
    }

    public class StartExamViewModel : ObservableObject
    {
        private readonly IExamService _examService;
        private readonly Guid _examId;
        private DispatcherTimer _timer;

        private ObservableCollection<ExamQuestionItem> _questions = new();
        private ExamQuestionItem _currentQuestion;
        private int _currentIndex;
        private int _totalQuestions;

        private TimeSpan _timeRemaining;
        private DateTime _deadline;
        private bool _timeExpired;

        private bool _isLoading = true;
        private bool _isSubmitting;
        private string _error;
        private bool _examStarted;
        private string _examName;
        private string _examInfo;

        public ObservableCollection<ExamQuestionItem> Questions
        {
            get => _questions;
            set
            {
                // Unsubscribe old
                if (_questions != null)
                    foreach (var q in _questions) q.PropertyChanged -= OnQuestionPropertyChanged;
                _questions = value;
                // Subscribe new
                if (_questions != null)
                    foreach (var q in _questions) q.PropertyChanged += OnQuestionPropertyChanged;
                OnPropertyChanged();
                OnPropertyChanged(nameof(AnsweredCount));
            }
        }

        private void OnQuestionPropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ExamQuestionItem.SelectedAnswerId))
                OnPropertyChanged(nameof(AnsweredCount));
        }

        public int AnsweredCount => _questions?.Count(q => q.SelectedAnswerId.HasValue) ?? 0;

        public ExamQuestionItem CurrentQuestion
        {
            get => _currentQuestion;
            set { _currentQuestion = value; OnPropertyChanged(); }
        }

        public int CurrentIndex
        {
            get => _currentIndex;
            set { _currentIndex = value; OnPropertyChanged(); OnPropertyChanged(nameof(QuestionProgress)); }
        }

        public int TotalQuestions
        {
            get => _totalQuestions;
            set { _totalQuestions = value; OnPropertyChanged(); OnPropertyChanged(nameof(QuestionProgress)); }
        }

        public string QuestionProgress => TotalQuestions > 0
            ? $"Question {CurrentIndex + 1} / {TotalQuestions}"
            : string.Empty;

        public TimeSpan TimeRemaining
        {
            get => _timeRemaining;
            set
            {
                _timeRemaining = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(TimeDisplay));
                OnPropertyChanged(nameof(IsTimeLow));
            }
        }

        public string TimeDisplay => _timeRemaining.TotalSeconds > 0
            ? $"{(int)_timeRemaining.TotalMinutes:D2}:{_timeRemaining.Seconds:D2}"
            : "00:00";

        /// <summary>True when under 2 minutes — timer turns orange/red.</summary>
        public bool IsTimeLow => _timeRemaining.TotalSeconds <= 120 && _examStarted;

        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); OnPropertyChanged(nameof(ShowLoadingOverlay)); }
        }

        public bool ShowLoadingOverlay => IsLoading || (!string.IsNullOrEmpty(Error) && !ExamStarted);

        public bool IsSubmitting
        {
            get => _isSubmitting;
            set { _isSubmitting = value; OnPropertyChanged(); }
        }

        public string Error
        {
            get => _error;
            set { _error = value; OnPropertyChanged(); OnPropertyChanged(nameof(ShowLoadingOverlay)); }
        }

        public bool ExamStarted
        {
            get => _examStarted;
            set { _examStarted = value; OnPropertyChanged(); OnPropertyChanged(nameof(ShowLoadingOverlay)); }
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

        // Set by MainViewModel
        public Action SwitchToMyExams { get; set; }

        public RelayCommand<object> PreviousQuestionCommand { get; }
        public RelayCommand<object> NextQuestionCommand { get; }
        public RelayCommand<object> SubmitExamCommand { get; }

        public StartExamViewModel(Guid examId)
        {
            _examId = examId;
            _examService = App.ServiceProvider.GetService<IExamService>();

            PreviousQuestionCommand = new RelayCommand<object>(
                _ => GoToPrevious(),
                _ => CurrentIndex > 0 && ExamStarted);

            NextQuestionCommand = new RelayCommand<object>(
                _ => GoToNext(),
                _ => CurrentIndex < TotalQuestions - 1 && ExamStarted);

            SubmitExamCommand = new RelayCommand<object>(
                _ => SubmitExam(),
                _ => ExamStarted && !IsSubmitting);

            StartExam();
        }

        private async void StartExam()
        {
            IsLoading = true;
            Error = null;
            try
            {
                var questions = await _examService.StartExamAsync(_examId);

                if (questions == null || questions.Count == 0)
                {
                    Error = "This exam has no questions.";
                    IsLoading = false;
                    return;
                }

                var exam = await _examService.GetExamAsync(_examId);
                ExamName = exam.Name;
                ExamInfo = $"{exam.Level} · {exam.DurationMinutes} min";

                // Deadline = min(now + duration, grace_end + duration)
                // Matches backend: late starters get reduced time, on-time starters get full duration.
                const int graceMinutes = 10;
                var now = DateTime.UtcNow;
                var graceEnd = exam.ScheduledAt.ToUniversalTime().AddMinutes(graceMinutes);
                var absoluteDeadline = graceEnd.AddMinutes(exam.DurationMinutes);
                var rollingDeadline = now.AddMinutes(exam.DurationMinutes);
                _deadline = rollingDeadline < absoluteDeadline ? rollingDeadline : absoluteDeadline;
                TimeRemaining = _deadline - now;

                Questions = new ObservableCollection<ExamQuestionItem>(
                    questions.OrderBy(q => q.OrderIndex)
                             .Select(q => new ExamQuestionItem(q)));

                TotalQuestions = Questions.Count;
                CurrentIndex = 0;
                CurrentQuestion = Questions[0];

                ExamStarted = true;
                IsLoading = false;

                StartTimer();
            }
            catch (ApiException ex)
            {
                Error = ex.Message;
                IsLoading = false;
            }
            catch
            {
                Error = "Could not start exam. Please try again.";
                IsLoading = false;
            }
        }

        // ── Timer ────────────────────────────────────────────────

        private void StartTimer()
        {
            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _timer.Tick += OnTimerTick;
            _timer.Start();
        }

        private void OnTimerTick(object sender, EventArgs e)
        {
            var remaining = _deadline - DateTime.UtcNow;
            if (remaining <= TimeSpan.Zero)
            {
                _timer.Stop();
                TimeRemaining = TimeSpan.Zero;
                if (!_timeExpired && !IsSubmitting)
                {
                    _timeExpired = true;
                    AutoSubmitOnTimeout();
                }
            }
            else
            {
                TimeRemaining = remaining;
            }
        }

        private async void AutoSubmitOnTimeout()
        {
            IsSubmitting = true;
            try
            {
                var dto = BuildSubmitDto();
                await _examService.SubmitExamAsync(_examId, dto);
            }
            catch { /* best-effort auto-submit */ }
            finally
            {
                IsSubmitting = false;
            }

            var popup = new PopupMessageView("TIME EXPIRED",
                "Your exam time has expired. Your answers have been submitted automatically.");
            popup.ShowDialog();
            SwitchToMyExams?.Invoke();
        }

        // ── Navigation ───────────────────────────────────────────

        private void GoToPrevious()
        {
            if (CurrentIndex > 0)
            {
                CurrentIndex--;
                CurrentQuestion = Questions[CurrentIndex];
            }
        }

        private void GoToNext()
        {
            if (CurrentIndex < TotalQuestions - 1)
            {
                CurrentIndex++;
                CurrentQuestion = Questions[CurrentIndex];
            }
        }

        // ── Submit ───────────────────────────────────────────────

        private async void SubmitExam()
        {
            StopTimer();
            IsSubmitting = true;
            Error = null;

            try
            {
                var dto = BuildSubmitDto();
                await _examService.SubmitExamAsync(_examId, dto);

                var popup = new PopupMessageView("SUCCESS",
                    "Your answers have been submitted.");
                popup.ShowDialog();
                SwitchToMyExams?.Invoke();
            }
            catch (ApiException ex)
            {
                Error = ex.Message;
                // Restart timer only if time still remains
                if (!_timeExpired && _deadline > DateTime.UtcNow)
                    StartTimer();
            }
            catch
            {
                Error = "Could not submit exam. Please try again.";
                if (!_timeExpired && _deadline > DateTime.UtcNow)
                    StartTimer();
            }
            finally
            {
                IsSubmitting = false;
            }
        }

        private SubmitExamDto BuildSubmitDto()
        {
            return new SubmitExamDto
            {
                Answers = Questions
                    .Where(q => q.SelectedAnswerId.HasValue)
                    .Select(q => new ExamAnswerSubmission
                    {
                        QuestionId = q.Question.Id,
                        AnswerId = q.SelectedAnswerId!.Value
                    })
                    .ToList()
            };
        }

        private void StopTimer()
        {
            _timer?.Stop();
        }
    }
}
