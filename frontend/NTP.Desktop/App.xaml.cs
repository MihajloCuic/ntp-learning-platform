using System.Windows;
using NTP.Desktop.repository.Courses;
using NTP.Desktop.repository.Exams;
using NTP.Desktop.repository.Notifications;
using NTP.Desktop.repository.Reports;
using NTP.Desktop.repository.Users;
using NTP.Desktop.service.Api;
using NTP.Desktop.service.Courses;
using NTP.Desktop.service.Exams;
using NTP.Desktop.service.Notifications;
using NTP.Desktop.service.Reports;
using NTP.Desktop.service.Users;
using Microsoft.Extensions.DependencyInjection;

namespace NTP.Desktop
{
    public partial class App : Application
    {
        public static IServiceProvider ServiceProvider { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            var services = new ServiceCollection();
            ConfigureServices(services);
            ServiceProvider = services.BuildServiceProvider();
            base.OnStartup(e);
        }

        private void ConfigureServices(ServiceCollection services)
        {
            // API infrastructure
            services.AddSingleton<ApiClient>();
            services.AddSingleton<AuthService>();

            // Repositories
            services.AddSingleton<IUserRepository, UserRepository>();
            services.AddSingleton<ICourseRepository, CourseRepository>();
            services.AddSingleton<IExamRepository, ExamRepository>();
            services.AddSingleton<INotificationRepository, NotificationRepository>();
            services.AddSingleton<IReportsRepository, ReportsRepository>();

            // Services
            services.AddSingleton<IUserService, UserService>();
            services.AddSingleton<ICourseService, CourseService>();
            services.AddSingleton<IExamService, ExamService>();
            services.AddSingleton<INotificationService, NotificationService>();
            services.AddSingleton<IReportsService, ReportsService>();
        }
    }
}
