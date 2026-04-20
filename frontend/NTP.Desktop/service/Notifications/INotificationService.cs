using System.Collections.Generic;
using System.Threading.Tasks;
using NTP.Desktop.model.Notifications;

namespace NTP.Desktop.service.Notifications
{
    public interface INotificationService
    {
        Task<List<Notification>> GetNotificationsAsync(bool? isRead = null, int? limit = null);
        Task<long> GetUnreadCountAsync();
        Task MarkAsReadAsync(string notificationId);
        Task MarkAllAsReadAsync();
    }
}
