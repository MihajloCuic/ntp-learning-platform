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
using System.Security.Policy;
using System.Windows.Documents;

namespace NTP.Desktop.viewModel.Exams
{
    public class TeacherExamsViewModel : ObservableObject
    {
        private readonly IExamService _examService;

        private List<ExamWithDetails> _allExams = new();
        private List<ExamWithDetails> _filteredExams = new();
        private ObservableCollection<ExamWithDetails> _exams = new();
        private int _pageNumber = 1;
        private const int PageSize = 6;

        // Active filter state
        private string _filterName = string.Empty;
        private CourseLevel? _filterLevel;
        private ExamStatus? _filterStatus;
        private string _sortScheduledAt = "None";

        private string _error;

        public ObservableCollection<ExamWithDetails> Exams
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

        // Sub-ViewModels (filter / sort / cancel) — same pattern as TeacherCoursesViewModel
        public ExamFilterViewModel FilterExamsVM { get; set; }
        public ExamSortingViewModel SortExamsVM { get; set; }
        public CancelExamFiltersViewModel CancelExamFiltersVM { get; set; }

        // Actions set by MainViewModel
        public Action<Guid> SwitchToEditExamView { get; set; }
        public Action<Guid> SwitchToFinishExamView { get; set; }
        public Action<Guid> SwitchToStartExamView { get; set; }
        public Action SwitchToCreateExamView { get; set; }

        // Commands
        public RelayCommand<object> CreateExamCommand { get; }
        public RelayCommand<ExamWithDetails> EditExamCommand { get; }
        public RelayCommand<ExamWithDetails> PublishCommand { get; }
        public RelayCommand<ExamWithDetails> DeleteCommand { get; }
        public RelayCommand<object> PreviousPageCommand { get; }
        public RelayCommand<object> NextPageCommand { get; }

        public TeacherExamsViewModel()
        {
            _examService = App.ServiceProvider.GetService<IExamService>();

            FilterExamsVM = new ExamFilterViewModel(FilterExams);
            SortExamsVM = new ExamSortingViewModel(SortExams);
            CancelExamFiltersVM = new CancelExamFiltersViewModel(FilterExamsVM);

            CreateExamCommand = new RelayCommand<object>(_ => SwitchToCreateExamView?.Invoke(), _ => true);
            EditExamCommand = new RelayCommand<ExamWithDetails>(EditExam, e => e?.Status == ExamStatus.Draft);
            PublishCommand = new RelayCommand<ExamWithDetails>(PublishExam, e => e?.Status == ExamStatus.Draft);
            DeleteCommand = new RelayCommand<ExamWithDetails>(DeleteExam, e => e?.Status == ExamStatus.Draft);
            PreviousPageCommand = new RelayCommand<object>(_ => PreviousPage(), _ => PageNumber > 1);
            NextPageCommand = new RelayCommand<object>(_ => NextPage(), _ => PageNumber * PageSize < (_filteredExams?.Count ?? 0));

            LoadExams();
        }

        private async void LoadExams()
        {
            Error = null;
            try
            {
                var exams = await _examService.GetMyExamsAsync();
                _allExams = exams ?? new List<ExamWithDetails>();
                ApplyFiltersAndSort();
            }
            catch (ApiException ex)
            {
                Error = ex.Message;
                _allExams = new List<ExamWithDetails>();
                _filteredExams = new List<ExamWithDetails>();
                UpdatePage();
            }
            catch
            {
                Error = "Could not load exams.";
                _allExams = new List<ExamWithDetails>();
                _filteredExams = new List<ExamWithDetails>();
                UpdatePage();
            }
        }

        public void FilterExams(string name, CourseLevel? level, ExamStatus? status)
        {
            _filterName = name;
            _filterLevel = level;
            _filterStatus = status;
            ApplyFiltersAndSort();
        }

        public void SortExams(string scheduledAtSort)
        {
            _sortScheduledAt = scheduledAtSort;
            ApplyFiltersAndSort();
        }

        private void ApplyFiltersAndSort()
        {
            IEnumerable<ExamWithDetails> result = _allExams;

            if (!string.IsNullOrWhiteSpace(_filterName))
                result = result.Where(e => e.Name.Contains(_filterName, StringComparison.OrdinalIgnoreCase));

            if (_filterLevel.HasValue)
                result = result.Where(e => e.Level == _filterLevel.Value);

            if (_filterStatus.HasValue)
                result = result.Where(e => e.Status == _filterStatus.Value);

            result = _sortScheduledAt switch
            {
                "Ascending" => result.OrderBy(e => e.ScheduledAt),
                "Descending" => result.OrderByDescending(e => e.ScheduledAt),
                _ => result.OrderByDescending(e => e.ScheduledAt) // default: newest first
            };

            _filteredExams = result.ToList();
            PageNumber = 1;
            UpdatePage();
        }

        private void UpdatePage()
        {
            var paged = _filteredExams
                .Skip((PageNumber - 1) * PageSize)
                .Take(PageSize)
                .ToList();
            Exams = new ObservableCollection<ExamWithDetails>(paged);
        }

        private void PreviousPage()
        {
            if (PageNumber > 1) { PageNumber--; UpdatePage(); }
        }

        private void NextPage()
        {
            if (PageNumber * PageSize < _filteredExams.Count) { PageNumber++; UpdatePage(); }
        }

        private void EditExam(ExamWithDetails exam)
        {
            if (exam == null) return;
            SwitchToEditExamView?.Invoke(exam.Id);
        }

        private async void PublishExam(ExamWithDetails exam)
        {
            if (exam == null) return;
            Error = null;
            try
            {
                await _examService.PublishExamAsync(exam.Id);
                LoadExams();
            }
            catch (ApiException ex) 
            {
                PopupMessageView popupMessageView = new PopupMessageView("ERROR", ex.Message);
                popupMessageView.ShowDialog();
            }
            catch 
            {
                PopupMessageView popupMessageView = new PopupMessageView("ERROR", "Could not publish exam.");
                popupMessageView.ShowDialog();
            }
        }

        private async void DeleteExam(ExamWithDetails exam)
        {
            if (exam == null) return;
            Error = null;
            try
            {
                await _examService.DeleteExamAsync(exam.Id);
                LoadExams();
            }
            catch (ApiException ex) 
            {
                PopupMessageView popupMessageView = new PopupMessageView("ERROR", ex.Message);
                popupMessageView.ShowDialog();
            }
            catch 
            {
                PopupMessageView popupMessageView = new PopupMessageView("ERROR", "Could not delete exam.");
                popupMessageView.ShowDialog();
            }
        }
    }
}
