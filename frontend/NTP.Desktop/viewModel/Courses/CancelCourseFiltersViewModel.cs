using NTP.Desktop.core;

namespace NTP.Desktop.viewModel.Courses
{
    public class CancelCourseFiltersViewModel : ObservableObject
    {
        public CourseFilterViewModel CourseFilterVM { get; }

        public CancelCourseFiltersViewModel(CourseFilterViewModel courseFilterViewModel)
        {
            CourseFilterVM = courseFilterViewModel;
        }
    }
}
