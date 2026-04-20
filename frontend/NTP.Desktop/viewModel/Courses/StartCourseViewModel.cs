using NTP.Desktop.core;
using System;

namespace NTP.Desktop.viewModel.Courses
{
    public class StartCourseViewModel : ObservableObject
    {
        private int _courseId;
        private string _email;

        public Action<string> SwitchToTeacherCourses { get; set; }

        public StartCourseViewModel(int courseId, string email)
        {
            _courseId = courseId;
            _email = email;
            // TODO: Start course logic
        }
    }
}
