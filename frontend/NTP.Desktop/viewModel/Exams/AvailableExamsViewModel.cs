using Microsoft.Extensions.DependencyInjection;
using NTP.Desktop.core;
using NTP.Desktop.model;
using NTP.Desktop.model.Exams;
using NTP.Desktop.model.Users;
using NTP.Desktop.service.Api;
using NTP.Desktop.service.Exams;
using NTP.Desktop.view;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace NTP.Desktop.viewModel.Exams
{
    public enum AvailableExamEnrollmentState { None, Registered, InProgress }

    public class AvailableExamItem : ObservableObject
    {
        public ExamWithDetails Exam { get; }

        private AvailableExamEnrollmentState _enrollmentState;
        public AvailableExamEnrollmentState EnrollmentState
        {
            get => _enrollmentState;
            set
            {
                _enrollmentState = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(CanEnroll));
                OnPropertyChanged(nameof(IsRegistered));
            }
        }

        // Visible when no enrollment yet — shows "Enroll" button
        public bool CanEnroll => _enrollmentState == AvailableExamEnrollmentState.None;

        // Visible when already registered — shows "Cancel" button
        public bool IsRegistered => _enrollmentState == AvailableExamEnrollmentState.Registered;

        public AvailableExamItem(ExamWithDetails exam, AvailableExamEnrollmentState state)
        {
            Exam = exam;
            _enrollmentState = state;
        }
    }

    public class AvailableExamsViewModel : ObservableObject
    {
        private readonly IExamService _examService;

        private List<AvailableExamItem> _allItems = new();
        private List<AvailableExamItem> _filteredItems = new();
        private ObservableCollection<AvailableExamItem> _availableExams = new();

        private int _pageNumber = 1;
        private const int PageSize = 6;

        // Active filter state
        private string _filterName = string.Empty;
        private CourseLevel? _filterLevel;
        private ExamStatus? _filterStatus;
        private string _sortScheduledAt = "None";

        private string _error;

        public ObservableCollection<AvailableExamItem> AvailableExams
        {
            get => _availableExams;
            set { _availableExams = value; OnPropertyChanged(); }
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

        // Sub-ViewModels (filter / sort / cancel)
        public ExamFilterViewModel FilterExamsVM { get; set; }
        public ExamSortingViewModel SortExamsVM { get; set; }
        public CancelExamFiltersViewModel CancelExamFiltersVM { get; set; }

        // Commands
        public RelayCommand<Guid> EnrollCommand { get; set; }
        public RelayCommand<Guid> CancelEnrollmentCommand { get; set; }
        public RelayCommand<object> PreviousPageCommand { get; set; }
        public RelayCommand<object> NextPageCommand { get; set; }

        public AvailableExamsViewModel(User user)
        {
            _examService = App.ServiceProvider.GetService<IExamService>();

            FilterExamsVM = new ExamFilterViewModel(FilterExams);
            SortExamsVM = new ExamSortingViewModel(SortExams);
            CancelExamFiltersVM = new CancelExamFiltersViewModel(FilterExamsVM);

            EnrollCommand = new RelayCommand<Guid>(Enroll, _ => true);
            CancelEnrollmentCommand = new RelayCommand<Guid>(CancelEnrollment, _ => true);
            PreviousPageCommand = new RelayCommand<object>(_ => PreviousPage(), _ => PageNumber > 1);
            NextPageCommand = new RelayCommand<object>(_ => NextPage(), _ => PageNumber * PageSize < (_filteredItems?.Count ?? 0));

            LoadData();
        }

        private async void LoadData()
        {
            Error = null;
            try
            {
                var exams = await _examService.GetAvailableExamsAsync() ?? new List<ExamWithDetails>();

                // Load the student's own exam enrollments to track state
                var enrollmentMap = new Dictionary<Guid, ExamEnrollmentStatus>();
                try
                {
                    var myEnrollments = await _examService.GetMyExamEnrollmentsAsync();
                    if (myEnrollments != null)
                        foreach (var e in myEnrollments)
                            enrollmentMap[e.ExamId] = e.Status;
                }
                catch { }

                _allItems = exams.Select(exam =>
                {
                    var state = AvailableExamEnrollmentState.None;
                    if (enrollmentMap.TryGetValue(exam.Id, out var status))
                    {
                        if (status == ExamEnrollmentStatus.Registered)
                            state = AvailableExamEnrollmentState.Registered;
                        else if (status == ExamEnrollmentStatus.Started)
                            state = AvailableExamEnrollmentState.InProgress;
                    }
                    return new AvailableExamItem(exam, state);
                }).ToList();

                ApplyFiltersAndSort();
            }
            catch (ApiException ex)
            {
                Error = ex.Message;
                _allItems = new List<AvailableExamItem>();
                _filteredItems = new List<AvailableExamItem>();
                UpdatePage();
            }
            catch
            {
                Error = "Could not load available exams.";
                _allItems = new List<AvailableExamItem>();
                _filteredItems = new List<AvailableExamItem>();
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
            IEnumerable<AvailableExamItem> result = _allItems;

            if (!string.IsNullOrWhiteSpace(_filterName))
                result = result.Where(i => i.Exam.Name.Contains(_filterName, StringComparison.OrdinalIgnoreCase));

            if (_filterLevel.HasValue)
                result = result.Where(i => i.Exam.Level == _filterLevel.Value);

            if (_filterStatus.HasValue)
                result = result.Where(i => i.Exam.Status == _filterStatus.Value);

            result = _sortScheduledAt switch
            {
                "Ascending" => result.OrderBy(i => i.Exam.ScheduledAt),
                "Descending" => result.OrderByDescending(i => i.Exam.ScheduledAt),
                _ => result.OrderBy(i => i.Exam.ScheduledAt) // default: soonest first
            };

            _filteredItems = result.ToList();
            PageNumber = 1;
            UpdatePage();
        }

        private void UpdatePage()
        {
            var paged = _filteredItems
                .Skip((PageNumber - 1) * PageSize)
                .Take(PageSize)
                .ToList();
            AvailableExams = new ObservableCollection<AvailableExamItem>(paged);
        }

        private void PreviousPage()
        {
            if (PageNumber > 1) { PageNumber--; UpdatePage(); }
        }

        private void NextPage()
        {
            if (PageNumber * PageSize < _filteredItems.Count) { PageNumber++; UpdatePage(); }
        }

        private async void Enroll(Guid examId)
        {
            try
            {
                await _examService.EnrollInExamAsync(examId);
                var item = _allItems.FirstOrDefault(i => i.Exam.Id == examId);
                if (item != null) item.EnrollmentState = AvailableExamEnrollmentState.Registered;
            }
            catch (ApiException ex)
            {
                PopupMessageView popupMessageView = new PopupMessageView("ERROR", ex.Message);
                popupMessageView.ShowDialog();
            }
            catch
            {
                PopupMessageView popupMessageView = new PopupMessageView("ERROR", "Could not enroll in exam.");
                popupMessageView.ShowDialog();
            }
        }

        private async void CancelEnrollment(Guid examId)
        {
            try
            {
                await _examService.CancelExamEnrollmentAsync(examId);
                var item = _allItems.FirstOrDefault(i => i.Exam.Id == examId);
                if (item != null) item.EnrollmentState = AvailableExamEnrollmentState.None;
            }
            catch (ApiException ex)
            {
                PopupMessageView popupMessageView = new PopupMessageView("ERROR", ex.Message);
                popupMessageView.ShowDialog();
            }
            catch
            {
                PopupMessageView popupMessageView = new PopupMessageView("ERROR", "Could not cancel enrollment.");
                popupMessageView.ShowDialog();
            }
        }
    }
}
