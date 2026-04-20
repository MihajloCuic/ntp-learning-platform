using NTP.Desktop.core;
using NTP.Desktop.model.Users;

namespace NTP.Desktop.viewModel.Notifications
{
    public class CourseGradeNotificationViewModel : ObservableObject
    {
        private User _currentUser;

        public CourseGradeNotificationViewModel(User user)
        {
            _currentUser = user;
            // TODO: Load course grade notifications
        }
    }
}
