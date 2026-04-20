using NTP.Desktop.core;
using NTP.Desktop.model;
using NTP.Desktop.model.Courses;
using NTP.Desktop.service.Api;
using NTP.Desktop.service.Courses;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace NTP.Desktop.viewModel.Courses
{
    public class AllCoursesViewModel : ObservableObject
    {
        private readonly ICourseService? _courseService;

        private List<CourseWithDetails> _allCourses = new();
        private ObservableCollection<CourseWithDetails> _courses = new();
        private List<CourseWithDetails> _filteredCourses = new();
        private int _pageNumber = 1;
        private const int PageSize = 6;

        private string _filterCourseName;
        private CourseLevel? _filterCourseLevel;
        private CourseType? _filterCourseType;
        private string _sortBeginningDate = "None";
        private string _sortDuration = "None";

        public ObservableCollection<CourseWithDetails> Courses
        {
            get => _courses;
            set { _courses = value; OnPropertyChanged(); }
        }
        public int PageNumber
        {
            get => _pageNumber;
            set { _pageNumber = value; OnPropertyChanged(); }
        }

        public Action<Guid> SwitchToCourseDetailView { get; set; }
        public Action SwitchToCreateCourseView { get; set; }

        public CourseFilterViewModel FilterCoursesVM { get; set; }
        public CourseSortingViewModel SortCoursesVM { get; set; }
        public CancelCourseFiltersViewModel CancelFiltersVM { get; set; }

        public RelayCommand<Guid> OpenCourseCommand { get; set; }
        public RelayCommand<object> CreateCourseCommand { get; set; }
        public RelayCommand<object> PreviousPageCommand { get; set; }
        public RelayCommand<object> NextPageCommand { get; set; }

        public AllCoursesViewModel()
        {
            _courseService = App.ServiceProvider.GetService<ICourseService>();

            FilterCoursesVM = new CourseFilterViewModel(FilterCourses);
            CancelFiltersVM = new CancelCourseFiltersViewModel(FilterCoursesVM);
            SortCoursesVM = new CourseSortingViewModel(SortCourses);

            OpenCourseCommand = new RelayCommand<Guid>(OpenCourse, _ => true);
            CreateCourseCommand = new RelayCommand<object>(_ => SwitchToCreateCourseView?.Invoke(), _ => true);
            PreviousPageCommand = new RelayCommand<object>(PreviousPage, CanPreviousPage);
            NextPageCommand = new RelayCommand<object>(NextPage, CanNextPage);

            LoadCourses();
        }

        private async void LoadCourses()
        {
            try
            {
                var courses = await _courseService!.GetCoursesAsync();
                _allCourses = courses ?? new List<CourseWithDetails>();
                _filteredCourses = new List<CourseWithDetails>(_allCourses);
                ApplyFiltersAndSort();
            }
            catch (ApiException)
            {
                _allCourses = new List<CourseWithDetails>();
                _filteredCourses = new List<CourseWithDetails>();
            }
        }

        private void UpdatePage()
        {
            var paged = _filteredCourses
                .Skip((PageNumber - 1) * PageSize)
                .Take(PageSize)
                .ToList();
            Courses = new ObservableCollection<CourseWithDetails>(paged);
        }

        private void OpenCourse(Guid courseId)
        {
            SwitchToCourseDetailView?.Invoke(courseId);
        }

        private bool CanPreviousPage(object? parameter) => PageNumber > 1;
        private void PreviousPage(object? parameter)
        {
            if (PageNumber > 1) { PageNumber--; UpdatePage(); }
        }

        private bool CanNextPage(object? parameter) => PageNumber * PageSize < (_filteredCourses?.Count ?? 0);
        private void NextPage(object? parameter)
        {
            if (PageNumber * PageSize < _filteredCourses.Count) { PageNumber++; UpdatePage(); }
        }

        public void FilterCourses(string courseName, CourseLevel? courseLevel, CourseType? courseType)
        {
            _filterCourseName = courseName;
            _filterCourseLevel = courseLevel;
            _filterCourseType = courseType;
            ApplyFiltersAndSort();
        }

        public void SortCourses(string beginningDateSorting, string durationSorting)
        {
            _sortBeginningDate = beginningDateSorting;
            _sortDuration = durationSorting;
            ApplyFiltersAndSort();
        }

        public void ApplyFiltersAndSort()
        {
            IEnumerable<CourseWithDetails> result = _allCourses;

            if (!string.IsNullOrEmpty(_filterCourseName))
            {
                var name = _filterCourseName.ToLower();
                result = result.Where(c => c.Name.ToLower().Contains(name));
            }
            if (_filterCourseLevel.HasValue)
                result = result.Where(c => c.Level == _filterCourseLevel.Value);
            if (_filterCourseType != null)
                result = result.Where(c => c.CourseTypeId == _filterCourseType.Id);

            IOrderedEnumerable<CourseWithDetails> orderedResult = null;

            if (_sortBeginningDate == "Ascending")
                orderedResult = result.OrderBy(c => DateTime.Parse(c.StartDate));
            else if (_sortBeginningDate == "Descending")
                orderedResult = result.OrderByDescending(c => DateTime.Parse(c.StartDate));

            if (_sortDuration == "Ascending")
                orderedResult = orderedResult != null
                    ? orderedResult.ThenBy(c => c.DurationWeeks)
                    : result.OrderBy(c => c.DurationWeeks);
            else if (_sortDuration == "Descending")
                orderedResult = orderedResult != null
                    ? orderedResult.ThenByDescending(c => c.DurationWeeks)
                    : result.OrderByDescending(c => c.DurationWeeks);

            _filteredCourses = orderedResult?.ToList() ?? result.ToList();
            PageNumber = 1;
            UpdatePage();
        }
    }
}
