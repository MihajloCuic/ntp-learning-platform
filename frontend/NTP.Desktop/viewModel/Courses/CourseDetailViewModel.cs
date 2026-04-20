using NTP.Desktop.core;
using NTP.Desktop.model;
using NTP.Desktop.model.Courses;
using NTP.Desktop.model.Exams;
using NTP.Desktop.service.Api;
using NTP.Desktop.service.Courses;
using NTP.Desktop.service.Exams;
using NTP.Desktop.view;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;

namespace NTP.Desktop.viewModel.Courses
{
    public class CourseDetailViewModel : ObservableObject
    {
        private readonly ICourseService _courseService;
        private readonly IExamService _examService;
        private readonly Guid _courseId;

        private CourseWithDetails _course;
        private ObservableCollection<Lesson> _lessons = new();
        private Lesson _selectedLesson;
        private ObservableCollection<MaterialResponse> _materials = new();

        // New lesson form
        private string _newLessonTitle;
        private string _newLessonDescription;
        private DateTime? _newLessonDeadline;

        // New material form
        private string _newMaterialTitle;
        private string _newYoutubeUrl;

        // Edit form
        private bool _isEditFormOpen;
        private string _editName;
        private string _editDescription;
        private CourseLevel _editSelectedLevel;
        private CourseType _editSelectedCourseType;
        private string _editMaxStudents;
        private string _editDurationWeeks;
        private DateTime _editStartDate = DateTime.Now.AddDays(14);
        private List<CourseType> _editCourseTypes = new();
        private string _editError;

        // Right panel mode: "Materials" or "Quiz"
        private string _rightPanelMode = "Materials";

        // Quiz state
        private ObservableCollection<QuestionWithAnswers> _quizQuestions = new();
        private bool _hasQuiz;
        private string _newQuestionText;
        private string _answerText1;
        private string _answerText2;
        private string _answerText3;
        private string _answerText4;
        private bool _isCorrect1;
        private bool _isCorrect2;
        private bool _isCorrect3;
        private bool _isCorrect4;
        private string _quizError;

        // Errors
        private string _lessonError;
        private string _materialError;
        private string _error;

        public Action BackAction { get; set; }
        public Action<Guid, string> OpenEnrollmentsAction { get; set; }

        public CourseWithDetails Course
        {
            get => _course;
            set
            {
                _course = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsDraft));
                OnPropertyChanged(nameof(PublishButtonVisible));
                OnPropertyChanged(nameof(CompleteCourseButtonVisible));
                OnPropertyChanged(nameof(StatusText));
            }
        }

        public ObservableCollection<Lesson> Lessons
        {
            get => _lessons;
            set { _lessons = value; OnPropertyChanged(); }
        }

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
                OnPropertyChanged(nameof(DeleteQuizVisible));
                if (_selectedLesson != null && _rightPanelMode == "Materials")
                    LoadMaterials();
                else if (_selectedLesson == null)
                    Materials = new ObservableCollection<MaterialResponse>();
            }
        }

        public ObservableCollection<MaterialResponse> Materials
        {
            get => _materials;
            set { _materials = value; OnPropertyChanged(); }
        }

        public string NewLessonTitle
        {
            get => _newLessonTitle;
            set { _newLessonTitle = value; OnPropertyChanged(); }
        }
        public string NewLessonDescription
        {
            get => _newLessonDescription;
            set { _newLessonDescription = value; OnPropertyChanged(); }
        }
        public DateTime? NewLessonDeadline
        {
            get => _newLessonDeadline;
            set { _newLessonDeadline = value; OnPropertyChanged(); }
        }

        public string NewMaterialTitle
        {
            get => _newMaterialTitle;
            set { _newMaterialTitle = value; OnPropertyChanged(); }
        }
        public string NewYoutubeUrl
        {
            get => _newYoutubeUrl;
            set { _newYoutubeUrl = value; OnPropertyChanged(); }
        }

        // Edit form properties
        public bool IsEditFormOpen
        {
            get => _isEditFormOpen;
            set { _isEditFormOpen = value; OnPropertyChanged(); OnPropertyChanged(nameof(EditFormVisible)); }
        }
        public Visibility EditFormVisible => _isEditFormOpen ? Visibility.Visible : Visibility.Collapsed;

        public string EditName
        {
            get => _editName;
            set { _editName = value; OnPropertyChanged(); }
        }
        public string EditDescription
        {
            get => _editDescription;
            set { _editDescription = value; OnPropertyChanged(); }
        }
        public CourseLevel EditSelectedLevel
        {
            get => _editSelectedLevel;
            set { _editSelectedLevel = value; OnPropertyChanged(); }
        }
        public CourseType EditSelectedCourseType
        {
            get => _editSelectedCourseType;
            set { _editSelectedCourseType = value; OnPropertyChanged(); }
        }
        public string EditMaxStudents
        {
            get => _editMaxStudents;
            set { _editMaxStudents = value; OnPropertyChanged(); }
        }
        public string EditDurationWeeks
        {
            get => _editDurationWeeks;
            set { _editDurationWeeks = value; OnPropertyChanged(); }
        }
        public DateTime EditStartDate
        {
            get => _editStartDate;
            set { _editStartDate = value; OnPropertyChanged(); }
        }
        public List<CourseType> EditCourseTypes
        {
            get => _editCourseTypes;
            set { _editCourseTypes = value; OnPropertyChanged(); }
        }
        public string EditError
        {
            get => _editError;
            set { _editError = value; OnPropertyChanged(); }
        }

        public Array Levels => Enum.GetValues(typeof(CourseLevel));

        public string LessonError
        {
            get => _lessonError;
            set { _lessonError = value; OnPropertyChanged(); }
        }
        public string MaterialError
        {
            get => _materialError;
            set { _materialError = value; OnPropertyChanged(); }
        }
        public string Error
        {
            get => _error;
            set { _error = value; OnPropertyChanged(); }
        }

        public bool HasSelectedLesson => _selectedLesson != null;
        public Visibility MaterialsPanelVisible =>
            _selectedLesson != null && _rightPanelMode == "Materials"
            ? Visibility.Visible
            : Visibility.Collapsed;
        public Visibility QuizPanelVisible =>
            _selectedLesson != null && _rightPanelMode == "Quiz"
            ? Visibility.Visible
            : Visibility.Collapsed;
        public Visibility DeleteQuizVisible =>
            _selectedLesson != null && _rightPanelMode == "Quiz" && _hasQuiz
            ? Visibility.Visible
            : Visibility.Collapsed;

        public bool IsDraft => _course?.Status == CourseStatus.Draft;
        public Visibility PublishButtonVisible => IsDraft ? Visibility.Visible : Visibility.Collapsed;
        public Visibility CompleteCourseButtonVisible =>
            _course != null && _course.Status != CourseStatus.Draft && _course.Status != CourseStatus.Completed
            ? Visibility.Visible : Visibility.Collapsed;
        public string StatusText => _course?.Status.ToString() ?? string.Empty;

        // Quiz properties
        public ObservableCollection<QuestionWithAnswers> QuizQuestions
        {
            get => _quizQuestions;
            set { _quizQuestions = value; OnPropertyChanged(); }
        }
        public bool HasQuiz
        {
            get => _hasQuiz;
            set { _hasQuiz = value; OnPropertyChanged(); OnPropertyChanged(nameof(DeleteQuizVisible)); }
        }
        public string NewQuestionText
        {
            get => _newQuestionText;
            set { _newQuestionText = value; OnPropertyChanged(); }
        }
        public string AnswerText1
        {
            get => _answerText1;
            set { _answerText1 = value; OnPropertyChanged(); }
        }
        public string AnswerText2
        {
            get => _answerText2;
            set { _answerText2 = value; OnPropertyChanged(); }
        }
        public string AnswerText3
        {
            get => _answerText3;
            set { _answerText3 = value; OnPropertyChanged(); }
        }
        public string AnswerText4
        {
            get => _answerText4;
            set { _answerText4 = value; OnPropertyChanged(); }
        }
        public bool IsCorrect1
        {
            get => _isCorrect1;
            set { _isCorrect1 = value; OnPropertyChanged(); }
        }
        public bool IsCorrect2
        {
            get => _isCorrect2;
            set { _isCorrect2 = value; OnPropertyChanged(); }
        }
        public bool IsCorrect3
        {
            get => _isCorrect3;
            set { _isCorrect3 = value; OnPropertyChanged(); }
        }
        public bool IsCorrect4
        {
            get => _isCorrect4;
            set { _isCorrect4 = value; OnPropertyChanged(); }
        }
        public string QuizError
        {
            get => _quizError;
            set { _quizError = value; OnPropertyChanged(); }
        }

        // Commands
        public RelayCommand<object> AddLessonCommand { get; set; }
        public RelayCommand<Guid> DeleteLessonCommand { get; set; }
        public RelayCommand<Lesson> SelectLessonCommand { get; set; }
        public RelayCommand<Lesson> OpenQuizCommand { get; set; }
        public RelayCommand<object> AddPdfCommand { get; set; }
        public RelayCommand<object> AddYoutubeCommand { get; set; }
        public RelayCommand<Guid> DeleteMaterialCommand { get; set; }
        public RelayCommand<object> PublishCourseCommand { get; set; }
        public RelayCommand<object> BackCommand { get; set; }
        public RelayCommand<object> OpenEnrollmentsCommand { get; set; }
        public RelayCommand<object> ToggleEditFormCommand { get; set; }
        public RelayCommand<object> SaveEditCommand { get; set; }
        public RelayCommand<object> CancelEditCommand { get; set; }
        public RelayCommand<object> DeleteCourseCommand { get; set; }
        public RelayCommand<object> AddQuizQuestionCommand { get; set; }
        public RelayCommand<Guid> DeleteQuizQuestionCommand { get; set; }
        public RelayCommand<object> DeleteQuizCommand { get; set; }
        public RelayCommand<object> CompleteCourseCommand { get; set; }

        public CourseDetailViewModel(Guid courseId)
        {
            _courseService = App.ServiceProvider.GetService<ICourseService>();
            _examService = App.ServiceProvider.GetService<IExamService>();
            _courseId = courseId;
            _newLessonDeadline = DateTime.Now.AddDays(7);

            OpenEnrollmentsCommand = new RelayCommand<object>(_ => OpenEnrollmentsAction?.Invoke(_courseId, _course?.Name ?? string.Empty), _ => true);
            AddLessonCommand = new RelayCommand<object>(AddLesson, _ => true);
            DeleteLessonCommand = new RelayCommand<Guid>(DeleteLesson, _ => true);
            SelectLessonCommand = new RelayCommand<Lesson>(SelectLesson, _ => true);
            OpenQuizCommand = new RelayCommand<Lesson>(OpenQuiz, _ => true);
            AddPdfCommand = new RelayCommand<object>(AddPdf, _ => HasSelectedLesson);
            AddYoutubeCommand = new RelayCommand<object>(AddYoutube, _ => HasSelectedLesson);
            DeleteMaterialCommand = new RelayCommand<Guid>(DeleteMaterial, _ => true);
            PublishCourseCommand = new RelayCommand<object>(PublishCourse, _ => IsDraft);
            BackCommand = new RelayCommand<object>(_ => BackAction?.Invoke(), _ => true);
            ToggleEditFormCommand = new RelayCommand<object>(ToggleEditForm, _ => true);
            SaveEditCommand = new RelayCommand<object>(SaveEdit, _ => true);
            CancelEditCommand = new RelayCommand<object>(_ => IsEditFormOpen = false, _ => true);
            DeleteCourseCommand = new RelayCommand<object>(DeleteCourse, _ => true);
            AddQuizQuestionCommand = new RelayCommand<object>(AddQuizQuestion, _ => true);
            DeleteQuizQuestionCommand = new RelayCommand<Guid>(DeleteQuizQuestion, _ => true);
            DeleteQuizCommand = new RelayCommand<object>(DeleteQuiz, _ => true);
            CompleteCourseCommand = new RelayCommand<object>(CompleteCourse, _ => true);

            LoadCourse();
            LoadLessons();
            LoadCourseTypes();
        }

        private async void LoadCourse()
        {
            try
            {
                Course = await _courseService.GetCourseAsync(_courseId);
            }
            catch (ApiException ex)
            {
                Error = ex.Message;
            }
            catch
            {
                Error = "Connection error loading course.";
            }
        }

        private async void LoadLessons()
        {
            try
            {
                var lessons = await _courseService.GetLessonsAsync(_courseId);
                Lessons = new ObservableCollection<Lesson>(lessons.OrderBy(l => l.OrderIndex));
            }
            catch
            {
                Lessons = new ObservableCollection<Lesson>();
            }
        }

        private async void LoadCourseTypes()
        {
            try
            {
                EditCourseTypes = await _courseService.GetCourseTypesAsync();
            }
            catch
            {
                EditCourseTypes = new List<CourseType>();
            }
        }

        private async void LoadMaterials()
        {
            if (_selectedLesson == null) return;
            try
            {
                var materials = await _courseService.GetMaterialsAsync(_courseId, _selectedLesson.Id);
                Materials = new ObservableCollection<MaterialResponse>(materials);
            }
            catch
            {
                Materials = new ObservableCollection<MaterialResponse>();
            }
        }

        private async void LoadQuiz()
        {
            if (_selectedLesson == null) return;
            QuizError = null;
            try
            {
                var quiz = await _examService.GetQuizProfessorAsync(_selectedLesson.Id);
                HasQuiz = true;
                QuizQuestions = new ObservableCollection<QuestionWithAnswers>(quiz.Questions);
            }
            catch (ApiException ex) when (ex.IsNotFound)
            {
                HasQuiz = false;
                QuizQuestions = new ObservableCollection<QuestionWithAnswers>();
            }
            catch
            {
                QuizError = "Could not load quiz.";
            }
        }

        private async void AddLesson(object? parameter)
        {
            LessonError = null;

            if (string.IsNullOrWhiteSpace(NewLessonTitle))
            {
                LessonError = "Lesson title is required";
                return;
            }
            if (!NewLessonDeadline.HasValue || NewLessonDeadline.Value <= DateTime.Now)
            {
                LessonError = "Deadline must be in the future";
                return;
            }

            try
            {
                var nextIndex = Lessons.Count > 0 ? Lessons.Max(l => l.OrderIndex) + 1 : 1;
                var dto = new CreateLessonDto
                {
                    Title = NewLessonTitle.Trim(),
                    Description = string.IsNullOrWhiteSpace(NewLessonDescription) ? null : NewLessonDescription.Trim(),
                    OrderIndex = nextIndex,
                    Deadline = NewLessonDeadline.Value.ToString("yyyy-MM-dd")
                };

                var created = await _courseService.CreateLessonAsync(_courseId, dto);
                Lessons.Add(created);

                NewLessonTitle = string.Empty;
                NewLessonDescription = string.Empty;
                NewLessonDeadline = DateTime.Now.AddDays(7);
            }
            catch (ApiException ex)
            {
                LessonError = ex.Message;
            }
            catch
            {
                LessonError = "Could not add lesson.";
            }
        }

        private async void DeleteLesson(Guid lessonId)
        {
            try
            {
                await _courseService.DeleteLessonAsync(_courseId, lessonId);
                var lesson = Lessons.FirstOrDefault(l => l.Id == lessonId);
                if (lesson != null) Lessons.Remove(lesson);
                if (SelectedLesson?.Id == lessonId) SelectedLesson = null;
            }
            catch (ApiException ex)
            {
                Error = ex.Message;
            }
            catch
            {
                Error = "Could not delete lesson.";
            }
        }

        private void SelectLesson(Lesson lesson)
        {
            _rightPanelMode = "Materials";
            SelectedLesson = lesson;
            MaterialError = null;
            NewMaterialTitle = string.Empty;
            NewYoutubeUrl = string.Empty;
        }

        private void OpenQuiz(Lesson lesson)
        {
            _rightPanelMode = "Quiz";
            SelectedLesson = lesson;
            QuizError = null;
            ClearNewQuestionForm();
            LoadQuiz();
        }

        private void ClearNewQuestionForm()
        {
            NewQuestionText = string.Empty;
            AnswerText1 = string.Empty;
            AnswerText2 = string.Empty;
            AnswerText3 = string.Empty;
            AnswerText4 = string.Empty;
            IsCorrect1 = false;
            IsCorrect2 = false;
            IsCorrect3 = false;
            IsCorrect4 = false;
        }

        private async void AddQuizQuestion(object? parameter)
        {
            QuizError = null;

            if (string.IsNullOrWhiteSpace(NewQuestionText))
            {
                QuizError = "Question text is required";
                return;
            }

            var answers = new List<CreateAnswerDto>();
            if (!string.IsNullOrWhiteSpace(AnswerText1))
                answers.Add(new CreateAnswerDto { Text = AnswerText1.Trim(), IsCorrect = IsCorrect1 });
            if (!string.IsNullOrWhiteSpace(AnswerText2))
                answers.Add(new CreateAnswerDto { Text = AnswerText2.Trim(), IsCorrect = IsCorrect2 });
            if (!string.IsNullOrWhiteSpace(AnswerText3))
                answers.Add(new CreateAnswerDto { Text = AnswerText3.Trim(), IsCorrect = IsCorrect3 });
            if (!string.IsNullOrWhiteSpace(AnswerText4))
                answers.Add(new CreateAnswerDto { Text = AnswerText4.Trim(), IsCorrect = IsCorrect4 });

            if (answers.Count < 2)
            {
                QuizError = "Provide at least 2 answers";
                return;
            }
            if (!answers.Any(a => a.IsCorrect))
            {
                QuizError = "Mark at least one answer as correct";
                return;
            }

            try
            {
                var dto = new CreateQuizQuestionDto
                {
                    Text = NewQuestionText.Trim(),
                    OrderIndex = QuizQuestions.Count > 0 ? QuizQuestions.Max(q => q.OrderIndex) + 1 : 1,
                    Answers = answers
                };
                var added = await _examService.AddQuizQuestionAsync(_selectedLesson.Id, dto);
                QuizQuestions.Add(added);
                HasQuiz = true;
                ClearNewQuestionForm();
            }
            catch (ApiException ex)
            {
                QuizError = ex.Message;
            }
            catch
            {
                QuizError = "Could not add question.";
            }
        }

        private async void DeleteQuizQuestion(Guid questionId)
        {
            try
            {
                await _examService.DeleteQuizQuestionAsync(_selectedLesson.Id, questionId);
                var q = QuizQuestions.FirstOrDefault(q => q.Id == questionId);
                if (q != null) QuizQuestions.Remove(q);
            }
            catch (ApiException ex)
            {
                QuizError = ex.Message;
            }
            catch
            {
                QuizError = "Could not delete question.";
            }
        }

        private async void DeleteQuiz(object? parameter)
        {
            var result = MessageBox.Show(
                "Delete the entire quiz for this lesson? This cannot be undone.",
                "Confirm Delete Quiz",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            try
            {
                await _examService.DeleteQuizAsync(_selectedLesson.Id);
                HasQuiz = false;
                QuizQuestions.Clear();
            }
            catch (ApiException ex)
            {
                QuizError = ex.Message;
            }
            catch
            {
                QuizError = "Could not delete quiz.";
            }
        }

        private async void AddPdf(object? parameter)
        {
            MaterialError = null;
            if (_selectedLesson == null) return;

            if (string.IsNullOrWhiteSpace(NewMaterialTitle))
            {
                MaterialError = "Material title is required";
                return;
            }

            var dialog = new OpenFileDialog
            {
                Filter = "PDF files (*.pdf)|*.pdf",
                Title = "Select PDF file"
            };

            if (dialog.ShowDialog() != true) return;

            try
            {
                var bytes = File.ReadAllBytes(dialog.FileName);
                var created = await _courseService.UploadPdfAsync(
                    _courseId, _selectedLesson.Id, NewMaterialTitle.Trim(), bytes);
                Materials.Add(created);
                NewMaterialTitle = string.Empty;
            }
            catch (ApiException ex)
            {
                MaterialError = ex.Message;
            }
            catch
            {
                MaterialError = "Could not upload PDF.";
            }
        }

        private async void AddYoutube(object? parameter)
        {
            MaterialError = null;
            if (_selectedLesson == null) return;

            if (string.IsNullOrWhiteSpace(NewMaterialTitle))
            {
                MaterialError = "Material title is required";
                return;
            }
            if (string.IsNullOrWhiteSpace(NewYoutubeUrl))
            {
                MaterialError = "YouTube URL is required";
                return;
            }

            try
            {
                var dto = new AddYoutubeMaterialDto
                {
                    Title = NewMaterialTitle.Trim(),
                    Url = NewYoutubeUrl.Trim()
                };
                var created = await _courseService.AddYoutubeMaterialAsync(_courseId, _selectedLesson.Id, dto);
                Materials.Add(created);
                NewMaterialTitle = string.Empty;
                NewYoutubeUrl = string.Empty;
            }
            catch (ApiException ex)
            {
                MaterialError = ex.Message;
            }
            catch
            {
                MaterialError = "Could not add YouTube material.";
            }
        }

        private async void DeleteMaterial(Guid materialId)
        {
            if (_selectedLesson == null) return;
            try
            {
                await _courseService.DeleteMaterialAsync(_courseId, _selectedLesson.Id, materialId);
                var material = Materials.FirstOrDefault(m => m.Id == materialId);
                if (material != null) Materials.Remove(material);
            }
            catch (ApiException ex)
            {
                MaterialError = ex.Message;
            }
            catch
            {
                MaterialError = "Could not delete material.";
            }
        }

        private void ToggleEditForm(object? parameter)
        {
            if (!_isEditFormOpen && _course != null)
            {
                EditName = _course.Name;
                EditDescription = _course.Description ?? string.Empty;
                EditSelectedLevel = _course.Level;
                EditMaxStudents = _course.MaxStudents.ToString();
                EditDurationWeeks = _course.DurationWeeks.ToString();
                if (DateTime.TryParse(_course.StartDate, out var dt))
                    EditStartDate = dt;
                EditSelectedCourseType = EditCourseTypes.FirstOrDefault(t => t.Id == _course.CourseTypeId);
                EditError = null;
            }
            IsEditFormOpen = !_isEditFormOpen;
        }

        private async void SaveEdit(object? parameter)
        {
            EditError = null;

            if (string.IsNullOrWhiteSpace(EditName))
            {
                EditError = "Course name is required";
                return;
            }
            if (EditStartDate <= DateTime.Now)
            {
                EditError = "Start date must be in the future";
                return;
            }
            if (!int.TryParse(EditMaxStudents, out var maxStudents) || maxStudents <= 0)
            {
                EditError = "Max participants must be a valid number > 0";
                return;
            }
            if (!int.TryParse(EditDurationWeeks, out var durationWeeks) || durationWeeks <= 0)
            {
                EditError = "Duration must be a valid number > 0";
                return;
            }
            if (EditSelectedCourseType == null)
            {
                EditError = "Select a course type";
                return;
            }

            try
            {
                var dto = new UpdateCourseDto
                {
                    Name = EditName.Trim(),
                    Description = string.IsNullOrWhiteSpace(EditDescription) ? null : EditDescription.Trim(),
                    CourseTypeId = EditSelectedCourseType.Id,
                    Level = EditSelectedLevel,
                    MaxStudents = maxStudents,
                    DurationWeeks = durationWeeks,
                    StartDate = EditStartDate.ToString("yyyy-MM-dd")
                };

                await _courseService.UpdateCourseAsync(_courseId, dto);
                IsEditFormOpen = false;
                LoadCourse();
            }
            catch (ApiException ex)
            {
                EditError = ex.Message;
            }
            catch
            {
                EditError = "Could not update course.";
            }
        }

        private async void DeleteCourse(object? parameter)
        {
            var result = MessageBox.Show(
                "Are you sure you want to delete this course? This action cannot be undone.",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            try
            {
                await _courseService.DeleteCourseAsync(_courseId);
                BackAction?.Invoke();
            }
            catch (ApiException ex)
            {
                Error = ex.Message;
            }
            catch
            {
                Error = "Could not delete course.";
            }
        }

        private async void CompleteCourse(object? parameter)
        {
            var result = MessageBox.Show(
                "Mark this course as completed? Enrolled students will be notified.",
                "Confirm Complete Course",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes) return;

            try
            {
                await _courseService.CompleteCourseAsync(_courseId);

                PopupMessageView successMsg = new PopupMessageView("SUCCESS", "Course marked as completed!");
                successMsg.Show();

                LoadCourse();
            }
            catch (ApiException ex)
            {
                Error = ex.Message;
            }
            catch
            {
                Error = "Could not complete course.";
            }
        }

        private async void PublishCourse(object? parameter)
        {
            if (Lessons.Count == 0)
            {
                Error = "Add at least one lesson before publishing.";
                return;
            }

            try
            {
                await _courseService.PublishCourseAsync(_courseId);

                PopupMessageView successMsg = new PopupMessageView("SUCCESS", "Course published! Enrollment is now open.");
                successMsg.Show();

                BackAction?.Invoke();
            }
            catch (ApiException ex)
            {
                Error = ex.Message;
            }
            catch
            {
                Error = "Could not publish course.";
            }
        }
    }
}
