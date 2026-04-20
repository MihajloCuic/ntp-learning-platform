using NTP.Desktop.core;
using NTP.Desktop.model.Users;

namespace NTP.Desktop.viewModel.Notifications
{
    public class ExamGradeNotificationViewModel : ObservableObject
    {
        private User _currentUser;

        public ExamGradeNotificationViewModel(User user)
        {
            _currentUser = user;
            // TODO: Load exam grade notifications
        }
    }
}
