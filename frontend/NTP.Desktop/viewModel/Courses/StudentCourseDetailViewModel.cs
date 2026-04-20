using NTP.Desktop.core;
using NTP.Desktop.model;
using NTP.Desktop.model.Courses;
using NTP.Desktop.model.Exams;
using NTP.Desktop.service.Api;
using NTP.Desktop.service.Courses;
using NTP.Desktop.service.Exams;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;

namespace NTP.Desktop.viewModel.Courses
{
    public class StudentQuizQuestionItem : ObservableObject
    {
        private AnswerStudentDto _selectedAnswer;

        public QuestionWithAnswersStudent Question { get; set; }

        public AnswerStudentDto SelectedAnswer
        {
            get => _selectedAnswer;
            set { _selectedAnswer = value; OnPropertyChanged(); }
        }

        public RelayCommand<AnswerStudentDto> SelectAnswerCommand { get; }

        public StudentQuizQuestionItem()
        {
            SelectAnswerCommand = new RelayCommand<AnswerStudentDto>(
                a => SelectedAnswer = a, _ => true);
        }
    }

    public class StudentCourseDetailViewModel : ObservableObject
    {
        private readonly ICourseService _courseService;
        private readonly IExamService _examService;
        private readonly Guid _courseId;

        private CourseWithDetails _course;
        private ObservableCollection<Lesson> _lessons = new();
        private Lesson _selectedLesson;
        private ObservableCollection<MaterialResponse> _materials = new();
        private string _error;
        private bool _isDropoutLoading;

        // Right panel mode
        private string _rightPanelMode = "Materials";

        // Quiz state
        private ObservableCollection<StudentQuizQuestionItem> _quizItems = new();
        private bool _hasStudentQuiz;
        private SubmissionResult _quizResult;
        private string _quizError;

        // Rating state
        private MyRatingDto _myRating;
        private int _selectedRating;
        private string _ratingError;

        public CourseWithDetails Course
        {
            get => _course;
            set
            {
                _course = value;
                OnPropertyChanged();
                NotifyCompletedPanelProps();
                if (_course?.Status == CourseStatus.Completed)
                    LoadMyRating();
            }
        }
        public ObservableCollection<Lesson> Lessons { get => _lessons; set { _lessons = value; OnPropertyChanged(); } }

        public Lesson SelectedLesson
        {
            get => _selectedLesson;
            set
            {
                _selectedLesson = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasSelectedLesson));
                OnPropertyChanged(nameof(MaterialsPanelVisible));
                OnPropertyChanged(nameof(QuizPanelVisible));
                OnPropertyChanged(nameof(QuizFormVisible));
                OnPropertyChanged(nameof(QuizSubmitVisible));
                OnPropertyChanged(nameof(QuizResultVisible));
                OnPropertyChanged(nameof(NoStudentQuizVisible));
                if (_selectedLesson != null && _rightPanelMode == "Materials")
                    LoadMaterials();
                else if (_selectedLesson == null)
                    Materials = new ObservableCollection<MaterialResponse>();
            }
        }

        public ObservableCollection<MaterialResponse> Materials { get => _materials; set { _materials = value; OnPropertyChanged(); } }
        public string Error { get => _error; set { _error = value; OnPropertyChanged(); } }

        public bool IsDropoutLoading
        {
            get => _isDropoutLoading;
            set { _isDropoutLoading = value; OnPropertyChanged(); }
        }

        public bool HasSelectedLesson => _selectedLesson != null;

        public Visibility MaterialsPanelVisible =>
            _selectedLesson != null && _rightPanelMode == "Materials"
            ? Visibility.Visible : Visibility.Collapsed;

        public Visibility QuizPanelVisible =>
            _selectedLesson != null && _rightPanelMode == "Quiz"
            ? Visibility.Visible : Visibility.Collapsed;

        public Visibility QuizFormVisible =>
            _selectedLesson != null && _rightPanelMode == "Quiz" && _hasStudentQuiz
            ? Visibility.Visible : Visibility.Collapsed;

        public Visibility QuizSubmitVisible =>
            _selectedLesson != null && _rightPanelMode == "Quiz" && _hasStudentQuiz && _quizResult == null
            ? Visibility.Visible : Visibility.Collapsed;

        public Visibility QuizResultVisible =>
            _selectedLesson != null && _rightPanelMode == "Quiz" && _quizResult != null
            ? Visibility.Visible : Visibility.Collapsed;

        public Visibility NoStudentQuizVisible =>
            _selectedLesson != null && _rightPanelMode == "Quiz" && !_hasStudentQuiz
            ? Visibility.Visible : Visibility.Collapsed;

        // Completed course panel visibility
        public Visibility CourseContentVisible =>
            _course?.Status != CourseStatus.Completed
            ? Visibility.Visible : Visibility.Collapsed;

        public Visibility CompletedPanelVisible =>
            _course?.Status == CourseStatus.Completed
            ? Visibility.Visible : Visibility.Collapsed;

        private bool IsWithinRatingPeriod =>
            _course?.CompletedAt != null &&
            (DateTime.UtcNow - _course.CompletedAt.Value).TotalDays <= 7;

        public Visibility CanRateVisible =>
            _course?.Status == CourseStatus.Completed && IsWithinRatingPeriod && _myRating?.HasRated != true
            ? Visibility.Visible : Visibility.Collapsed;

        public Visibility AlreadyRatedVisible =>
            _course?.Status == CourseStatus.Completed && _myRating?.HasRated == true
            ? Visibility.Visible : Visibility.Collapsed;

        public Visibility RatingExpiredVisible =>
            _course?.Status == CourseStatus.Completed && !IsWithinRatingPeriod && _myRating?.HasRated != true
            ? Visibility.Visible : Visibility.Collapsed;

        public Visibility CourseGradeVisible =>
            _course?.Status == CourseStatus.Completed && _myRating?.CourseGrade != null
            ? Visibility.Visible : Visibility.Collapsed;

        public MyRatingDto MyRating
        {
            get => _myRating;
            set { _myRating = value; OnPropertyChanged(); NotifyCompletedPanelProps(); }
        }

        public int SelectedRating
        {
            get => _selectedRating;
            set { _selectedRating = value; OnPropertyChanged(); }
        }

        public string RatingError
        {
            get => _ratingError;
            set { _ratingError = value; OnPropertyChanged(); }
        }

        public ObservableCollection<StudentQuizQuestionItem> QuizItems
        {
            get => _quizItems;
            set { _quizItems = value; OnPropertyChanged(); }
        }

        public bool HasStudentQuiz
        {
            get => _hasStudentQuiz;
            set
            {
                _hasStudentQuiz = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(QuizFormVisible));
                OnPropertyChanged(nameof(QuizSubmitVisible));
                OnPropertyChanged(nameof(NoStudentQuizVisible));
            }
        }

        public SubmissionResult QuizResult
        {
            get => _quizResult;
            set
            {
                _quizResult = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(QuizResultVisible));
                OnPropertyChanged(nameof(QuizFormVisible));
                OnPropertyChanged(nameof(QuizSubmitVisible));
            }
        }

        public string QuizError
        {
            get => _quizError;
            set { _quizError = value; OnPropertyChanged(); }
        }

        public Action BackAction { get; set; }
        public Action DropoutAction { get; set; }

        public RelayCommand<Lesson> SelectLessonCommand { get; }
        public RelayCommand<Lesson> OpenQuizCommand { get; }
        public RelayCommand<MaterialResponse> OpenMaterialCommand { get; }
        public RelayCommand<object> BackCommand { get; }
        public RelayCommand<object> DropoutCommand { get; }
        public RelayCommand<object> SubmitQuizCommand { get; }
        public RelayCommand<object> SetRatingCommand { get; }
        public RelayCommand<object> SubmitRatingCommand { get; }

        public StudentCourseDetailViewModel(Guid courseId)
        {
            _courseService = App.ServiceProvider.GetService<ICourseService>();
            _examService = App.ServiceProvider.GetService<IExamService>();
            _courseId = courseId;

            SelectLessonCommand = new RelayCommand<Lesson>(SelectLesson, _ => true);
            OpenQuizCommand = new RelayCommand<Lesson>(OpenQuiz, _ => true);
            OpenMaterialCommand = new RelayCommand<MaterialResponse>(OpenMaterial, _ => true);
            BackCommand = new RelayCommand<object>(_ => BackAction?.Invoke(), _ => true);
            DropoutCommand = new RelayCommand<object>(_ => Dropout(), _ => !IsDropoutLoading);
            SubmitQuizCommand = new RelayCommand<object>(SubmitQuiz, _ => true);
            SetRatingCommand = new RelayCommand<object>(o => {
                if (int.TryParse(o?.ToString(), out int r)) SelectedRating = r;
            }, _ => true);
            SubmitRatingCommand = new RelayCommand<object>(SubmitRating, _ => true);

            LoadCourse();
            LoadLessons();
        }

        private void NotifyCompletedPanelProps()
        {
            OnPropertyChanged(nameof(CourseContentVisible));
            OnPropertyChanged(nameof(CompletedPanelVisible));
            OnPropertyChanged(nameof(CanRateVisible));
            OnPropertyChanged(nameof(AlreadyRatedVisible));
            OnPropertyChanged(nameof(RatingExpiredVisible));
            OnPropertyChanged(nameof(CourseGradeVisible));
        }

        private async void LoadMyRating()
        {
            try
            {
                MyRating = await _courseService.GetMyRatingAsync(_courseId);
            }
            catch { }
        }

        private async void SubmitRating(object? parameter)
        {
            RatingError = null;
            if (_selectedRating < 1 || _selectedRating > 5)
            {
                RatingError = "Please select a rating (1-5).";
                return;
            }
            try
            {
                await _courseService.RateProfessorAsync(_courseId, _selectedRating);
                MyRating = new MyRatingDto { HasRated = true, Rating = _selectedRating };
            }
            catch (ApiException ex) when (ex.IsConflict)
            {
                RatingError = "You have already rated this professor.";
                LoadMyRating();
            }
            catch (ApiException ex) { RatingError = ex.Message; }
            catch { RatingError = "Could not submit rating."; }
        }

        private void SelectLesson(Lesson lesson)
        {
            _rightPanelMode = "Materials";
            SelectedLesson = lesson;
        }

        private void OpenQuiz(Lesson lesson)
        {
            _rightPanelMode = "Quiz";
            _quizResult = null;
            _quizError = null;
            SelectedLesson = lesson;
            LoadStudentQuiz();
        }

        private async void LoadStudentQuiz()
        {
            if (_selectedLesson == null) return;
            QuizError = null;
            try
            {
                var quiz = await _examService.GetQuizStudentAsync(_selectedLesson.Id);
                HasStudentQuiz = true;
                QuizItems = new ObservableCollection<StudentQuizQuestionItem>(
                    quiz.Questions.Select(q => new StudentQuizQuestionItem { Question = q }));
            }
            catch (ApiException ex) when (ex.IsNotFound)
            {
                HasStudentQuiz = false;
                QuizItems = new ObservableCollection<StudentQuizQuestionItem>();
            }
            catch
            {
                QuizError = "Could not load quiz.";
            }
        }

        private async void SubmitQuiz(object? parameter)
        {
            QuizError = null;

            if (_quizItems.Any(q => q.SelectedAnswer == null))
            {
                QuizError = "Answer all questions before submitting";
                return;
            }

            var dto = new SubmitQuizDto
            {
                Answers = _quizItems.Select(q => new QuizAnswerSubmission
                {
                    QuestionId = q.Question.Id,
                    AnswerId = q.SelectedAnswer.Id
                }).ToList()
            };

            try
            {
                var result = await _examService.SubmitQuizAsync(_selectedLesson.Id, dto);
                QuizResult = result;
            }
            catch (ApiException ex) when (ex.IsConflict)
            {
                QuizError = "You have already submitted this quiz.";
            }
            catch (ApiException ex)
            {
                QuizError = ex.Message;
            }
            catch
            {
                QuizError = "Could not submit quiz.";
            }
        }

        private async void Dropout()
        {
            IsDropoutLoading = true;
            Error = null;
            try
            {
                await _courseService.UnenrollAsync(_courseId);
                DropoutAction?.Invoke();
            }
            catch (ApiException ex) { Error = ex.Message; }
            catch { Error = "Could not dropout from course."; }
            finally { IsDropoutLoading = false; }
        }

        private async void LoadCourse()
        {
            try { Course = await _courseService.GetCourseAsync(_courseId); }
            catch { Error = "Could not load course."; }
        }

        private async void LoadLessons()
        {
            try
            {
                var lessons = await _courseService.GetLessonsAsync(_courseId);
                Lessons = new ObservableCollection<Lesson>(lessons.OrderBy(l => l.OrderIndex));
            }
            catch { Lessons = new ObservableCollection<Lesson>(); }
        }

        private async void LoadMaterials()
        {
            if (_selectedLesson == null) return;
            try
            {
                var materials = await _courseService.GetMaterialsAsync(_courseId, _selectedLesson.Id);
                Materials = new ObservableCollection<MaterialResponse>(materials);
            }
            catch { Materials = new ObservableCollection<MaterialResponse>(); }
        }

        private async void OpenMaterial(MaterialResponse material)
        {
            if (material == null) return;
            Error = null;
            try
            {
                if (material.MaterialType == MaterialType.YoutubeVideo)
                {
                    Process.Start(new ProcessStartInfo(material.Url) { UseShellExecute = true });
                }
                else if (material.MaterialType == MaterialType.Pdf)
                {
                    var bytes = await _courseService.DownloadMaterialAsync(_courseId, _selectedLesson.Id, material.Id);
                    var tempPath = Path.Combine(Path.GetTempPath(), $"{material.Title}.pdf");
                    await File.WriteAllBytesAsync(tempPath, bytes);
                    Process.Start(new ProcessStartInfo(tempPath) { UseShellExecute = true });
                }
            }
            catch (ApiException ex) { Error = ex.Message; }
            catch { Error = "Could not open material."; }
        }
    }
}
