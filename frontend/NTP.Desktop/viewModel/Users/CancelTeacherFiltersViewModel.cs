using NTP.Desktop.core;

namespace NTP.Desktop.viewModel.Users
{
    public class CancelTeacherFiltersViewModel : ObservableObject
    {
        public TeacherFiltersViewModel TeacherFiltersVM { get; }
        public CancelTeacherFiltersViewModel(TeacherFiltersViewModel teacherFiltersViewModel)
        {
            TeacherFiltersVM = teacherFiltersViewModel;
        }
    }
}
