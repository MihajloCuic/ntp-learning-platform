using NTP.Desktop.core;
using NTP.Desktop.model.Courses;
using NTP.Desktop.service.Api;
using NTP.Desktop.service.Courses;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using NTP.Desktop.model;

namespace NTP.Desktop.viewModel.Courses
{
    public class TeacherCoursesViewModel : ObservableObject
    {
        private readonly ICourseService? _courseService;
        private string _email;

        private List<CourseWithDetails> _allCourses = new();
        private ObservableCollection<CourseWithDetails> _teacherCourses = new();
        private List<CourseWithDetails> _filteredCourses;
        private int _pageNumber = 1;
        private const int PageSize = 6;

        private string _filterCourseName;
        private CourseLevel? _filterCourseLevel;
        private CourseType? _filterCourseType;
        private string _sortBeginningDate = "None";
        private string _sortDuration = "None";

        public ObservableCollection<CourseWithDetails> TeacherCourses
        {
            get => _teacherCourses;
            set { _teacherCourses = value; OnPropertyChanged(); }
        }
        public int PageNumber
        {
            get => _pageNumber;
            set { _pageNumber = value; OnPropertyChanged(); }
        }

        // Actions set by MainViewModel
        public Action<int> SwitchToActiveCourseView { get; set; }
        public Action<int> SwitchToEditCourseView { get; set; }
        public Action<int> SwitchToStartCourseView { get; set; }
        public Action<Guid> SwitchToCourseDetailView { get; set; }

        // Placeholders for filter/sort ContentControls (stubs for now)
        public CourseFilterViewModel FilterCoursesVM { get; set; }
        public CourseSortingViewModel SortCoursesVM { get; set; }
        public CancelCourseFiltersViewModel CancelFiltersVM { get; set; }

        // Commands
        public RelayCommand<Guid> OpenCourseCommand { get; set; }
        public RelayCommand<object> PreviousPageCommand { get; set; }
        public RelayCommand<object> NextPageCommand { get; set; }

        public TeacherCoursesViewModel()
        {
            _courseService = App.ServiceProvider.GetService<ICourseService>();

            _filteredCourses = new List<CourseWithDetails>();
            FilterCoursesVM = new CourseFilterViewModel(FilterCourses);
            CancelFiltersVM = new CancelCourseFiltersViewModel(FilterCoursesVM);
            SortCoursesVM = new CourseSortingViewModel(SortCourses);

            OpenCourseCommand = new RelayCommand<Guid>(OpenCourse, _ => true);
            PreviousPageCommand = new RelayCommand<object>(PreviousPage, CanPreviousPage);
            NextPageCommand = new RelayCommand<object>(NextPage, CanNextPage);

            LoadCourses();
        }

        private async void LoadCourses()
        {
            try
            {
                var courses = await _courseService!.GetMyCoursesAsync(null);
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
            TeacherCourses = new ObservableCollection<CourseWithDetails>(paged);
        }

        private void OpenCourse(Guid courseId)
        {
            SwitchToCourseDetailView?.Invoke(courseId);
        }

        private bool CanPreviousPage(object? parameter) => PageNumber > 1;
        private void PreviousPage(object? parameter)
        {
            if (PageNumber > 1)
            {
                PageNumber--;
                UpdatePage();
            }
        }

        private bool CanNextPage(object? parameter) => PageNumber * PageSize < (_filteredCourses?.Count ?? 0);
        private void NextPage(object? parameter)
        {
            if (PageNumber * PageSize < _filteredCourses.Count)
            {
                PageNumber++;
                UpdatePage();
            }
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
                var courseName = _filterCourseName.ToLower();
                result = result.Where(c => c.Name.ToLower().Contains(courseName));
            }
            if (_filterCourseLevel.HasValue)
            {
                result = result.Where(c => c.Level == _filterCourseLevel.Value);
            }
            if (_filterCourseType != null)
            { 
                result = result.Where(c => c.CourseTypeId == _filterCourseType.Id);
            }

            IOrderedEnumerable<CourseWithDetails> orderedResult = null;

            if (_sortBeginningDate == "Ascending")
                orderedResult = result.OrderBy(c => DateTime.Parse(c.StartDate));
            else if (_sortBeginningDate == "Descending")
                orderedResult = result.OrderByDescending(c => DateTime.Parse(c.StartDate));

            if(_sortDuration == "Ascending")
                orderedResult = orderedResult != null 
                    ? orderedResult.ThenBy(c => c.DurationWeeks) 
                    : result.OrderBy(c => c.DurationWeeks);
            else if (_sortDuration == "Descending")
                orderedResult = orderedResult != null 
                    ? orderedResult.ThenByDescending(c => c.DurationWeeks) 
                    : result.OrderByDescending(c => c.DurationWeeks);

            _filteredCourses = (orderedResult != null ? orderedResult.ToList() : result.ToList());

            PageNumber = 1;
            UpdatePage();
        }
    }
}
