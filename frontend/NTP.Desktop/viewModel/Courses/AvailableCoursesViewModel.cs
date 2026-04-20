using NTP.Desktop.core;
using NTP.Desktop.model;
using NTP.Desktop.model.Courses;
using NTP.Desktop.model.Users;
using NTP.Desktop.service.Api;
using NTP.Desktop.service.Courses;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace NTP.Desktop.viewModel.Courses
{
    // Enrollment state for a course card in available courses
    public enum CourseEnrollmentState { None, Pending, Accepted, Rejected }

    public class AvailableCourseItem : ObservableObject
    {
        public CourseWithDetails Course { get; }

        private CourseEnrollmentState _enrollmentState;
        public CourseEnrollmentState EnrollmentState
        {
            get => _enrollmentState;
            set
            {
                _enrollmentState = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsEnrolled));
            }
        }

        // True when pending enrollment — shows Cancel button
        public bool IsEnrolled => _enrollmentState == CourseEnrollmentState.Pending;

        public AvailableCourseItem(CourseWithDetails course, CourseEnrollmentState state)
        {
            Course = course;
            _enrollmentState = state;
        }
    }

    public class AvailableCoursesViewModel : ObservableObject
    {
        private readonly ICourseService _courseService;
        private readonly User _currentUser;

        private List<AvailableCourseItem> _allItems = new();
        private List<AvailableCourseItem> _filteredItems = new();
        private ObservableCollection<AvailableCourseItem> _availableCourses = new();

        private int _pageNumber = 1;
        private const int PageSize = 6;

        private string _filterName;
        private CourseLevel? _filterLevel;
        private CourseType? _filterType;
        private string _sortBeginningDate = "None";
        private string _sortDuration = "None";

        public ObservableCollection<AvailableCourseItem> AvailableCourses
        {
            get => _availableCourses;
            set { _availableCourses = value; OnPropertyChanged(); }
        }

        public int PageNumber
        {
            get => _pageNumber;
            set { _pageNumber = value; OnPropertyChanged(); }
        }

        public CourseFilterViewModel CourseFilterVM { get; set; }
        public CourseSortingViewModel CourseSortingVM { get; set; }
        public CancelCourseFiltersViewModel CancelCourseFiltersVM { get; set; }

        public RelayCommand<Guid> EnrollCommand { get; set; }
        public RelayCommand<Guid> UnenrollCommand { get; set; }
        public RelayCommand<object> PreviousPageCommand { get; set; }
        public RelayCommand<object> NextPageCommand { get; set; }

        public AvailableCoursesViewModel(User user)
        {
            _currentUser = user;
            _courseService = App.ServiceProvider.GetService<ICourseService>();

            CourseFilterVM = new CourseFilterViewModel(ApplyFilter);
            CourseSortingVM = new CourseSortingViewModel(ApplySort);
            CancelCourseFiltersVM = new CancelCourseFiltersViewModel(CourseFilterVM);

            EnrollCommand = new RelayCommand<Guid>(Enroll, _ => true);
            UnenrollCommand = new RelayCommand<Guid>(Unenroll, _ => true);
            PreviousPageCommand = new RelayCommand<object>(PreviousPage, _ => PageNumber > 1);
            NextPageCommand = new RelayCommand<object>(NextPage, _ => PageNumber * PageSize < _filteredItems.Count);

            LoadData();
        }

        private async void LoadData()
        {
            try
            {
                var filter = new CourseFilter { Status = CourseStatus.EnrollmentOpen };
                var courses = await _courseService.GetCoursesAsync(filter) ?? new List<CourseWithDetails>();

                // Get student's own enrollments with status
                var enrollmentMap = new Dictionary<Guid, EnrollmentStatus>();
                try
                {
                    var myEnrollments = await _courseService.GetMyEnrollmentsAsync();
                    if (myEnrollments != null)
                        foreach (var e in myEnrollments)
                            enrollmentMap[e.CourseId] = e.Status;
                }
                catch { }

                _allItems = courses
                    .Select(c =>
                    {
                        CourseEnrollmentState state = CourseEnrollmentState.None;
                        if (enrollmentMap.TryGetValue(c.Id, out var status))
                        {
                            if (status == EnrollmentStatus.Pending) state = CourseEnrollmentState.Pending;
                            else if (status == EnrollmentStatus.Accepted) state = CourseEnrollmentState.Accepted;
                            else if (status == EnrollmentStatus.Rejected) state = CourseEnrollmentState.Rejected;
                            else if (status == EnrollmentStatus.DroppedOut) state = CourseEnrollmentState.Rejected;
                        }
                        return new AvailableCourseItem(c, state);
                    })
                    .ToList();

                ApplyFiltersAndSort();
            }
            catch (ApiException)
            {
                _allItems = new List<AvailableCourseItem>();
                ApplyFiltersAndSort();
            }
        }

        private async void Enroll(Guid courseId)
        {
            try
            {
                await _courseService.EnrollAsync(courseId);
                var item = _allItems.FirstOrDefault(i => i.Course.Id == courseId);
                if (item != null) item.EnrollmentState = CourseEnrollmentState.Pending;
            }
            catch (ApiException ex)
            {
                var item = _allItems.FirstOrDefault(i => i.Course.Id == courseId);
                if (item != null && ex.StatusCode == System.Net.HttpStatusCode.Conflict)
                    item.EnrollmentState = CourseEnrollmentState.Pending;
            }
            catch { }
        }

        private async void Unenroll(Guid courseId)
        {
            try
            {
                await _courseService.UnenrollAsync(courseId);
                var item = _allItems.FirstOrDefault(i => i.Course.Id == courseId);
                if (item != null) item.EnrollmentState = CourseEnrollmentState.None;
            }
            catch (ApiException) { }
            catch { }
        }

        private void ApplyFilter(string name, CourseLevel? level, CourseType? type)
        {
            _filterName = name;
            _filterLevel = level;
            _filterType = type;
            ApplyFiltersAndSort();
        }

        private void ApplySort(string beginningDate, string duration)
        {
            _sortBeginningDate = beginningDate;
            _sortDuration = duration;
            ApplyFiltersAndSort();
        }

        public void ApplyFiltersAndSort()
        {
            // Hide courses where student is accepted or rejected
            IEnumerable<AvailableCourseItem> result = _allItems
                .Where(i => i.EnrollmentState != CourseEnrollmentState.Accepted
                         && i.EnrollmentState != CourseEnrollmentState.Rejected);

            // Filter
            if (!string.IsNullOrWhiteSpace(_filterName))
            {
                var lower = _filterName.ToLower();
                result = result.Where(i => i.Course.Name.ToLower().Contains(lower));
            }
            if (_filterLevel.HasValue)
                result = result.Where(i => i.Course.Level == _filterLevel.Value);
            if (_filterType != null)
                result = result.Where(i => i.Course.CourseTypeId == _filterType.Id);

            // Sort
            IOrderedEnumerable<AvailableCourseItem> ordered = null;

            if (_sortBeginningDate == "Ascending")
                ordered = result.OrderBy(i => i.Course.StartDate);
            else if (_sortBeginningDate == "Descending")
                ordered = result.OrderByDescending(i => i.Course.StartDate);

            if (_sortDuration == "Ascending")
                ordered = ordered != null
                    ? ordered.ThenBy(i => i.Course.DurationWeeks)
                    : result.OrderBy(i => i.Course.DurationWeeks);
            else if (_sortDuration == "Descending")
                ordered = ordered != null
                    ? ordered.ThenByDescending(i => i.Course.DurationWeeks)
                    : result.OrderByDescending(i => i.Course.DurationWeeks);

            _filteredItems = (ordered != null ? ordered.ToList() : result.ToList());

            PageNumber = 1;
            UpdatePage();
        }

        private void UpdatePage()
        {
            var paged = _filteredItems
                .Skip((PageNumber - 1) * PageSize)
                .Take(PageSize)
                .ToList();
            AvailableCourses = new ObservableCollection<AvailableCourseItem>(paged);
        }

        private void PreviousPage(object? _)
        {
            if (PageNumber > 1) { PageNumber--; UpdatePage(); }
        }

        private void NextPage(object? _)
        {
            if (PageNumber * PageSize < _filteredItems.Count) { PageNumber++; UpdatePage(); }
        }
    }
}
