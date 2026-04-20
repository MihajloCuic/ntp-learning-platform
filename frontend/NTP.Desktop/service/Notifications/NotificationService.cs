using System.Collections.Generic;
using System.Threading.Tasks;
using NTP.Desktop.model.Notifications;
using NTP.Desktop.repository.Notifications;

namespace NTP.Desktop.service.Notifications
{
    public class NotificationService : INotificationService
    {
        private readonly INotificationRepository _notificationRepository;

        public NotificationService(INotificationRepository notificationRepository)
        {
            _notificationRepository = notificationRepository;
        }

        public async Task<List<Notification>> GetNotificationsAsync(bool? isRead = null, int? limit = null)
        {
            return await _notificationRepository.GetNotificationsAsync(isRead, limit);
        }

        public async Task<long> GetUnreadCountAsync()
        {
            var result = await _notificationRepository.GetUnreadCountAsync();
            return result.Count;
        }

        public async Task MarkAsReadAsync(string notificationId)
        {
            await _notificationRepository.MarkAsReadAsync(notificationId);
        }

        public async Task MarkAllAsReadAsync()
        {
            await _notificationRepository.MarkAllAsReadAsync();
        }
    }
}
