using System.Collections.Generic;
using System.Threading.Tasks;
using NTP.Desktop.model.Notifications;
using NTP.Desktop.service.Api;

namespace NTP.Desktop.repository.Notifications
{
    public class NotificationRepository : INotificationRepository
    {
        private readonly ApiClient _api;

        public NotificationRepository(ApiClient api)
        {
            _api = api;
        }

        public async Task<List<Notification>> GetNotificationsAsync(bool? isRead = null, int? limit = null)
        {
            var queryParams = new Dictionary<string, string?>();
            if (isRead.HasValue)
                queryParams["is_read"] = isRead.Value.ToString().ToLower();
            if (limit.HasValue)
                queryParams["limit"] = limit.Value.ToString();
            return await _api.GetAsync<List<Notification>>("/api/notifications", queryParams);
        }

        public async Task<UnreadCount> GetUnreadCountAsync()
        {
            return await _api.GetAsync<UnreadCount>("/api/notifications/unread-count");
        }

        public async Task MarkAsReadAsync(string notificationId)
        {
            await _api.PutAsync($"/api/notifications/{notificationId}/read");
        }

        public async Task MarkAllAsReadAsync()
        {
            await _api.PutAsync("/api/notifications/read-all");
        }
    }
}
