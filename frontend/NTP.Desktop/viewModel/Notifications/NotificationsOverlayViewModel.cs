using Microsoft.Extensions.DependencyInjection;
using NTP.Desktop.core;
using NTP.Desktop.model.Notifications;
using NTP.Desktop.service.Notifications;
using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace NTP.Desktop.viewModel.Notifications
{
    public class NotificationsOverlayViewModel : ObservableObject
    {
        private readonly INotificationService _notificationService;

        private ObservableCollection<Notification> _notifications = new();
        public ObservableCollection<Notification> Notifications
        {
            get => _notifications;
            set { _notifications = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsEmpty)); }
        }

        public bool IsEmpty => _notifications == null || _notifications.Count == 0;

        // Invoked by MainViewModel — takes the clicked notification and does mark-read + navigation.
        public Action<Notification> NotificationClicked { get; set; }

        public RelayCommand<Notification> ClickCommand { get; }
        public RelayCommand<object> MarkAllReadCommand { get; }

        public NotificationsOverlayViewModel()
        {
            _notificationService = App.ServiceProvider.GetService<INotificationService>();

            ClickCommand = new RelayCommand<Notification>(
                n => NotificationClicked?.Invoke(n),
                n => n != null);

            MarkAllReadCommand = new RelayCommand<object>(
                async _ => await MarkAllReadAsync(),
                _ => !IsEmpty);
        }

        public async Task ReloadAsync()
        {
            try
            {
                var list = await _notificationService.GetNotificationsAsync(limit: 50);
                Notifications = new ObservableCollection<Notification>(list ?? new());
            }
            catch
            {
                Notifications = new ObservableCollection<Notification>();
            }
        }

        private async Task MarkAllReadAsync()
        {
            try
            {
                await _notificationService.MarkAllAsReadAsync();
                foreach (var n in _notifications) n.IsRead = true;
                // Force refresh so IsRead visual state updates
                var snapshot = new ObservableCollection<Notification>(_notifications);
                Notifications = snapshot;
            }
            catch { }
        }
    }
}
