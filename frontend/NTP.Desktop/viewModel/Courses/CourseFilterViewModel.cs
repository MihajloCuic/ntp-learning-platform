using Microsoft.Extensions.DependencyInjection;
using NTP.Desktop.core;
using NTP.Desktop.model;
using NTP.Desktop.model.Courses;
using NTP.Desktop.service.Courses;
using NTP.Desktop.view;
using System.Windows;

namespace NTP.Desktop.viewModel.Courses
{
    public class CourseFilterViewModel : ObservableObject
    {
        private readonly Action<string, CourseLevel?, CourseType?> _filterCallback;
        private readonly ICourseService courseService;

        private string _courseNameFilter;
        private Array _levels;
        private CourseLevel? _courseLevelFilter;
        private Array _courseTypes;
        private CourseType? _courseTypeFilter;

        private Visibility _courseNameVisible = Visibility.Collapsed;
        private Visibility _courseLevelVisible = Visibility.Collapsed;
        private Visibility _courseTypeVisible = Visibility.Collapsed;

        public string CourseNameFilter
        {
            get { return _courseNameFilter; }
            set
            {
                _courseNameFilter = value;
                OnPropertyChanged();
            }
        }
        public Array Levels
        {
            get { return _levels; }
            set
            {
                _levels = value;
                OnPropertyChanged();
            }
        }
        public CourseLevel? CourseLevelFilter
        {
            get { return _courseLevelFilter; }
            set
            {
                _courseLevelFilter = value;
                OnPropertyChanged();
            }
        }
        public Array CourseTypes
        {
            get { return _courseTypes; }
            set
            {
                _courseTypes = value;
                OnPropertyChanged();
            }
        }
        public CourseType? CourseTypeFilter
        {
            get { return _courseTypeFilter; }
            set
            {
                _courseTypeFilter = value;
                OnPropertyChanged();
            }
        }

        public Visibility CourseNameVisible
        { 
            get { return _courseNameVisible; }
            set
            {
                _courseNameVisible = value;
                OnPropertyChanged();
            }
        }
        public Visibility CourseLevelVisible
        {
            get { return _courseLevelVisible; }
            set
            {
                _courseLevelVisible = value;
                OnPropertyChanged();
            }
        }
        public Visibility CourseTypeVisible
        {
            get { return _courseTypeVisible; }
            set
            {
                _courseTypeVisible = value;
                OnPropertyChanged();
            }
        }

        public RelayCommand<object> FilterCommand { get; set; }
        public RelayCommand<string> CancelFilterCommand { get; set; }

        public CourseFilterViewModel(Action<string, CourseLevel?, CourseType?> filterCallback)
        {
            _filterCallback = filterCallback;
            courseService = App.ServiceProvider.GetService<ICourseService>();
            // Initialize filter options
            Levels = Enum.GetValues(typeof(CourseLevel));
            CourseLevelFilter = null;
            CourseTypes = Array.Empty<CourseType>();
            CourseNameFilter = string.Empty;

            // Initialize commands
            FilterCommand = new RelayCommand<object>(ApplyFilters, _ => true);
            CancelFilterCommand = new RelayCommand<string>(CancelFilter, _ => true);

            LoadCourseTypes();
        }

        private async void LoadCourseTypes()
        {
            try 
            { 
                var types = await courseService.GetCourseTypesAsync();
                CourseTypes = types.ToArray();
            }
            catch (Exception)
            {
                PopupMessageView errorMsg = new PopupMessageView("ERROR", "Failed to load course types.");
                errorMsg.Show();
            }
        }

        private void ApplyFilters(object? parameter)
        {
            if (!string.IsNullOrEmpty(CourseNameFilter))
            {
                CourseNameVisible = Visibility.Visible;
            }
            if (!string.IsNullOrEmpty(CourseLevelFilter.ToString()))
            {
                CourseLevelVisible = Visibility.Visible;
            }
            if (CourseTypeFilter != null)
            {
                CourseTypeVisible = Visibility.Visible;
            }

            _filterCallback?.Invoke(CourseNameFilter, CourseLevelFilter, CourseTypeFilter);
        }

        private void CancelFilter(string filterType)
        {
            switch (filterType)
            {
                case "CourseName":
                    CourseNameFilter = string.Empty;
                    CourseNameVisible = Visibility.Collapsed;
                    break;
                case "CourseLevel":
                    CourseLevelFilter = null;
                    CourseLevelVisible = Visibility.Collapsed;
                    break;
                case "CourseType":
                    CourseTypeFilter = null;
                    CourseTypeVisible = Visibility.Collapsed;
                    break;
            }

            ApplyFilters(null);
        }
    }
}
