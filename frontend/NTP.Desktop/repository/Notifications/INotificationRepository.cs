using System.Collections.Generic;
using System.Threading.Tasks;
using NTP.Desktop.model.Notifications;

namespace NTP.Desktop.repository.Notifications
{
    public interface INotificationRepository
    {
        Task<List<Notification>> GetNotificationsAsync(bool? isRead = null, int? limit = null);
        Task<UnreadCount> GetUnreadCountAsync();
        Task MarkAsReadAsync(string notificationId);
        Task MarkAllAsReadAsync();
    }
}
