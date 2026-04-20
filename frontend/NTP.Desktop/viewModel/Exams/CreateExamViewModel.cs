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
using System.Linq;
using System.Windows;

namespace NTP.Desktop.viewModel.Exams
{
    // ── Answer item in question editor ──

    public class AnswerEditorItem : ObservableObject
    {
        private string _text;
        private bool _isCorrect;

        public string Text
        {
            get => _text;
            set { _text = value; OnPropertyChanged(); }
        }

        public bool IsCorrect
        {
            get => _isCorrect;
            set { _isCorrect = value; OnPropertyChanged(); }
        }
    }

    // ── Question item in question editor ──

    public class QuestionEditorItem : ObservableObject
    {
        private string _text;
        private string _textError;

        public string Text
        {
            get => _text;
            set { _text = value; OnPropertyChanged(); }
        }

        public string TextError
        {
            get => _textError;
            set { _textError = value; OnPropertyChanged(); }
        }

        public ObservableCollection<AnswerEditorItem> Answers { get; } = new()
        {
            new AnswerEditorItem(),
            new AnswerEditorItem()
        };

        public RelayCommand<object> AddAnswerCommand { get; }
        public RelayCommand<AnswerEditorItem> RemoveAnswerCommand { get; }

        public QuestionEditorItem()
        {
            AddAnswerCommand = new RelayCommand<object>(_ => AddAnswer(), _ => Answers.Count < 4);
            RemoveAnswerCommand = new RelayCommand<AnswerEditorItem>(RemoveAnswer, a => Answers.Count > 1);
        }

        private void AddAnswer()
        {
            if (Answers.Count < 4)
                Answers.Add(new AnswerEditorItem());
        }

        private void RemoveAnswer(AnswerEditorItem answer)
        {
            if (answer != null && Answers.Count > 1)
                Answers.Remove(answer);
        }

        public bool Validate()
        {
            TextError = null;
            bool valid = true;
            if (string.IsNullOrWhiteSpace(Text))
            {
                TextError = "Question text is required";
                valid = false;
            }
            if (!Answers.Any(a => a.IsCorrect))
            {
                TextError = (TextError ?? "") + " At least one correct answer required.";
                valid = false;
            }
            if (Answers.Any(a => string.IsNullOrWhiteSpace(a.Text)))
            {
                TextError = (TextError ?? "") + " All answer fields must be filled.";
                valid = false;
            }
            return valid;
        }
    }

    // ── Main ViewModel ──

    public class CreateExamViewModel : ObservableObject
    {
        private readonly IExamService _examService;
        private readonly ICourseService _courseService;

        // Edit mode
        private Guid? _examId;
        private ExamWithDetails _existingExam;

        // Step tracking
        private int _currentStep = 1; // 1 = basic info, 2 = questions

        // Step 1 fields
        private string _examName;
        private CourseType _selectedCourseType;
        private CourseLevel _selectedLevel = CourseLevel.Basic;
        private DateTime _scheduledDate = DateTime.Now.AddDays(7);
        private string _scheduledTime = "10:00";
        private string _durationMinutes;
        private string _maxStudents;

        // Step 1 errors
        private string _examNameError;
        private string _courseTypeError;
        private string _scheduledDateError;
        private string _durationError;
        private string _maxStudentsError;
        private string _step1Error;

        // Step 2: questions
        private ObservableCollection<QuestionEditorItem> _questions = new();
        private string _step2Error;
        private bool _isSubmitting;

        // CourseTypes list
        private List<CourseType> _courseTypes = new();

        public Action SwitchToTeacherExams { get; set; }

        // ── Step 1 Properties ──

        public int CurrentStep
        {
            get => _currentStep;
            set
            {
                _currentStep = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(Step1Visible));
                OnPropertyChanged(nameof(Step2Visible));
                OnPropertyChanged(nameof(StepTitle));
            }
        }

        public Visibility Step1Visible => _currentStep == 1 ? Visibility.Visible : Visibility.Collapsed;
        public Visibility Step2Visible => _currentStep == 2 ? Visibility.Visible : Visibility.Collapsed;

        public string StepTitle => _currentStep == 1 ? "Create Exam" : "Add Questions";

        public string ExamName
        {
            get => _examName;
            set { _examName = value; OnPropertyChanged(); }
        }

        public List<CourseType> CourseTypes
        {
            get => _courseTypes;
            set { _courseTypes = value; OnPropertyChanged(); }
        }

        public CourseType SelectedCourseType
        {
            get => _selectedCourseType;
            set { _selectedCourseType = value; OnPropertyChanged(); }
        }

        public Array Levels => Enum.GetValues(typeof(CourseLevel));

        public CourseLevel SelectedLevel
        {
            get => _selectedLevel;
            set { _selectedLevel = value; OnPropertyChanged(); }
        }

        public DateTime ScheduledDate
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

        // Step 1 error properties
        public string ExamNameError
        {
            get => _examNameError;
            set { _examNameError = value; OnPropertyChanged(); }
        }
        public string CourseTypeError
        {
            get => _courseTypeError;
            set { _courseTypeError = value; OnPropertyChanged(); }
        }
        public string ScheduledDateError
        {
            get => _scheduledDateError;
            set { _scheduledDateError = value; OnPropertyChanged(); }
        }
        public string DurationError
        {
            get => _durationError;
            set { _durationError = value; OnPropertyChanged(); }
        }
        public string MaxStudentsError
        {
            get => _maxStudentsError;
            set { _maxStudentsError = value; OnPropertyChanged(); }
        }
        public string Step1Error
        {
            get => _step1Error;
            set { _step1Error = value; OnPropertyChanged(); }
        }

        // ── Step 2 Properties ──

        public ObservableCollection<QuestionEditorItem> Questions
        {
            get => _questions;
            set { _questions = value; OnPropertyChanged(); }
        }

        public string Step2Error
        {
            get => _step2Error;
            set { _step2Error = value; OnPropertyChanged(); }
        }

        public bool IsSubmitting
        {
            get => _isSubmitting;
            set { _isSubmitting = value; OnPropertyChanged(); }
        }

        // ── Edit mode props ──
        public bool IsEditMode => _examId.HasValue;
        public Visibility PublishButtonVisible =>
            IsEditMode && _existingExam?.Status == ExamStatus.Draft
            ? Visibility.Visible : Visibility.Collapsed;

        // ── Commands ──
        public RelayCommand<object> NextStepCommand { get; private set; }
        public RelayCommand<object> BackToStep1Command { get; private set; }
        public RelayCommand<object> AddQuestionCommand { get; private set; }
        public RelayCommand<QuestionEditorItem> RemoveQuestionCommand { get; private set; }
        public RelayCommand<object> SaveQuestionsCommand { get; private set; }
        public RelayCommand<object> PublishCommand { get; private set; }
        public RelayCommand<object> CancelCommand { get; private set; }

        // ── Constructors ──

        // New exam
        public CreateExamViewModel()
        {
            _examService = App.ServiceProvider.GetService<IExamService>();
            _courseService = App.ServiceProvider.GetService<ICourseService>();
            InitCommands();
            LoadCourseTypes();
        }

        // Edit existing exam
        public CreateExamViewModel(Guid examId)
        {
            _examService = App.ServiceProvider.GetService<IExamService>();
            _courseService = App.ServiceProvider.GetService<ICourseService>();
            _examId = examId;
            InitCommands();
            LoadCourseTypes();
            LoadExistingExam();
        }

        // Legacy constructors (kept for compatibility with MainViewModel)
        public CreateExamViewModel(model.Users.User user) : this() { }
        public CreateExamViewModel(model.Users.User user, Guid examId) : this(examId) { }

        private void InitCommands()
        {
            NextStepCommand = new RelayCommand<object>(_ => GoToStep2(), _ => true);
            BackToStep1Command = new RelayCommand<object>(_ => CurrentStep = 1, _ => true);
            AddQuestionCommand = new RelayCommand<object>(_ => AddQuestion(), _ => _questions.Count < 50);
            RemoveQuestionCommand = new RelayCommand<QuestionEditorItem>(RemoveQuestion, q => _questions.Count > 1);
            SaveQuestionsCommand = new RelayCommand<object>(SaveQuestions, _ => !IsSubmitting);
            PublishCommand = new RelayCommand<object>(Publish, _ => !IsSubmitting);
            CancelCommand = new RelayCommand<object>(_ => SwitchToTeacherExams?.Invoke(), _ => true);
        }

        private async void LoadCourseTypes()
        {
            try
            {
                CourseTypes = await _courseService.GetCourseTypesAsync();
                // If exam was already loaded before course types arrived, match now
                TrySetSelectedCourseType();
            }
            catch
            {
                CourseTypes = new List<CourseType>();
            }
        }

        // Matches SelectedCourseType by ID — safe to call before either async op finishes
        private void TrySetSelectedCourseType()
        {
            if (_existingExam != null && CourseTypes?.Count > 0)
                SelectedCourseType = CourseTypes.FirstOrDefault(ct => ct.Id == _existingExam.CourseTypeId);
        }

        private async void LoadExistingExam()
        {
            try
            {
                _existingExam = await _examService.GetExamAsync(_examId!.Value);

                ExamName = _existingExam.Name;
                SelectedLevel = _existingExam.Level;
                ScheduledDate = _existingExam.ScheduledAt.Date;
                ScheduledTime = _existingExam.ScheduledAt.ToString("HH:mm");
                DurationMinutes = _existingExam.DurationMinutes.ToString();
                MaxStudents = _existingExam.MaxStudents.ToString();

                // If course types were already loaded, match now; otherwise LoadCourseTypes will call it
                TrySetSelectedCourseType();

                OnPropertyChanged(nameof(IsEditMode));
                OnPropertyChanged(nameof(PublishButtonVisible));

                // Load existing questions
                LoadExistingQuestions();

                // Jump straight to step 2 for edit mode
                CurrentStep = 2;
            }
            catch
            {
                Step1Error = "Could not load exam details.";
            }
        }

        private async void LoadExistingQuestions()
        {
            try
            {
                var existing = await _examService.GetExamQuestionsAsync(_examId!.Value);
                if (existing != null && existing.Count > 0)
                {
                    var items = existing.Select(q =>
                    {
                        var item = new QuestionEditorItem { Text = q.Text };
                        item.Answers.Clear();
                        foreach (var a in q.Answers)
                            item.Answers.Add(new AnswerEditorItem { Text = a.Text, IsCorrect = a.IsCorrect });
                        return item;
                    });
                    Questions = new ObservableCollection<QuestionEditorItem>(items);
                }
                else if (Questions.Count == 0)
                {
                    Questions = new ObservableCollection<QuestionEditorItem> { new QuestionEditorItem() };
                }
            }
            catch
            {
                if (Questions.Count == 0)
                    Questions = new ObservableCollection<QuestionEditorItem> { new QuestionEditorItem() };
            }
        }

        // ── Step 1: validate + create/update exam ──

        private async void GoToStep2()
        {
            ClearStep1Errors();
            if (!ValidateStep1()) return;

            Step1Error = null;
            IsSubmitting = true;

            try
            {
                var scheduledAt = BuildScheduledAt();
                var scheduledAtStr = scheduledAt.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ");

                int.TryParse(DurationMinutes, out var duration);
                int.TryParse(MaxStudents, out var maxStudents);

                if (_examId == null)
                {
                    // Create new exam
                    var dto = new CreateExamDto
                    {
                        Name = ExamName.Trim(),
                        CourseTypeId = SelectedCourseType.Id,
                        Level = SelectedLevel,
                        ScheduledAt = scheduledAtStr,
                        DurationMinutes = duration,
                        MaxStudents = maxStudents
                    };

                    var created = await _examService.CreateExamAsync(dto);
                    _examId = created.Id;
                    _existingExam = await _examService.GetExamAsync(created.Id);
                    OnPropertyChanged(nameof(IsEditMode));
                    OnPropertyChanged(nameof(PublishButtonVisible));
                }
                else
                {
                    // Update existing exam
                    var dto = new UpdateExamDto
                    {
                        Name = ExamName.Trim(),
                        CourseTypeId = SelectedCourseType?.Id,
                        Level = SelectedLevel,
                        ScheduledAt = scheduledAtStr,
                        DurationMinutes = duration,
                        MaxStudents = maxStudents
                    };
                    await _examService.UpdateExamAsync(_examId.Value, dto);
                }

                // Ensure at least one blank question row
                if (Questions.Count == 0)
                    Questions = new ObservableCollection<QuestionEditorItem> { new QuestionEditorItem() };

                CurrentStep = 2;
            }
            catch (ApiException ex) { Step1Error = ex.Message; }
            catch { Step1Error = "Could not save exam. Please try again."; }
            finally { IsSubmitting = false; }
        }

        private DateTime BuildScheduledAt()
        {
            var timeParts = (ScheduledTime ?? "10:00").Split(':');
            int hour = timeParts.Length > 0 && int.TryParse(timeParts[0], out var h) ? h : 10;
            int minute = timeParts.Length > 1 && int.TryParse(timeParts[1], out var m) ? m : 0;
            return new DateTime(ScheduledDate.Year, ScheduledDate.Month, ScheduledDate.Day, hour, minute, 0, DateTimeKind.Local);
        }

        private bool ValidateStep1()
        {
            bool valid = true;

            if (string.IsNullOrWhiteSpace(ExamName))
            {
                ExamNameError = "Exam name is required";
                valid = false;
            }

            if (SelectedCourseType == null)
            {
                CourseTypeError = "Select a course type";
                valid = false;
            }

            var scheduledAt = BuildScheduledAt();
            if (scheduledAt <= DateTime.Now)
            {
                ScheduledDateError = "Scheduled date must be in the future";
                valid = false;
            }

            if (!int.TryParse(DurationMinutes, out var dur) || dur <= 0)
            {
                DurationError = "Enter valid duration in minutes (> 0)";
                valid = false;
            }

            if (!int.TryParse(MaxStudents, out var max) || max <= 0)
            {
                MaxStudentsError = "Enter valid max students (> 0)";
                valid = false;
            }

            return valid;
        }

        private void ClearStep1Errors()
        {
            ExamNameError = null;
            CourseTypeError = null;
            ScheduledDateError = null;
            DurationError = null;
            MaxStudentsError = null;
            Step1Error = null;
        }

        // ── Step 2: questions ──

        private void AddQuestion()
        {
            if (_questions.Count < 50)
                Questions.Add(new QuestionEditorItem());
        }

        private void RemoveQuestion(QuestionEditorItem question)
        {
            if (question != null && _questions.Count > 1)
                Questions.Remove(question);
        }

        private async void SaveQuestions(object? _)
        {
            Step2Error = null;

            bool allValid = _questions.All(q => q.Validate());
            if (!allValid)
            {
                Step2Error = "Please fix validation errors above.";
                return;
            }

            if (_examId == null)
            {
                Step2Error = "Exam not yet created. Go back to step 1.";
                return;
            }

            IsSubmitting = true;
            try
            {
                // Delete old questions by re-bulk (backend replaces via bulk endpoint)
                // Actually backend adds on top, so we use bulk which replaces all
                var bulkDto = new CreateExamBulkQuestionsDto
                {
                    Questions = _questions.Select((q, i) => new CreateExamQuestionDto
                    {
                        Text = q.Text.Trim(),
                        OrderIndex = i + 1,
                        Answers = q.Answers.Select(a => new CreateAnswerDto
                        {
                            Text = a.Text.Trim(),
                            IsCorrect = a.IsCorrect
                        }).ToList()
                    }).ToList()
                };

                await _examService.AddExamQuestionsBulkAsync(_examId.Value, bulkDto);

                Step2Error = null;
                SwitchToTeacherExams?.Invoke();
            }
            catch (ApiException ex) { Step2Error = ex.Message; }
            catch { Step2Error = "Could not save questions. Please try again."; }
            finally { IsSubmitting = false; }
        }

        private async void Publish(object? _)
        {
            Step2Error = null;

            if (_examId == null)
            {
                Step2Error = "Save questions first.";
                return;
            }

            IsSubmitting = true;
            try
            {
                await _examService.PublishExamAsync(_examId.Value);
                SwitchToTeacherExams?.Invoke();
            }
            catch (ApiException ex) { Step2Error = ex.Message; }
            catch { Step2Error = "Could not publish exam."; }
            finally { IsSubmitting = false; }
        }
    }
}
