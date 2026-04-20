using Microsoft.Extensions.DependencyInjection;
using NTP.Desktop.core;
using NTP.Desktop.model;
using NTP.Desktop.model.Courses;
using NTP.Desktop.model.Users;
using NTP.Desktop.service.Api;
using NTP.Desktop.service.Courses;
using System;
using System.Linq;
using System.Windows;

namespace NTP.Desktop.viewModel.Courses
{
    public class CourseDetailReadOnlyViewModel : ObservableObject
    {
        private readonly ICourseService _courseService;
        private readonly Guid _courseId;
        private readonly User _currentUser;

        private CourseWithDetails _course;
        private MyRatingDto _myRating;
        private CourseEnrollment _myEnrollment;
        private string _error;
        private bool _isLoading;

        public CourseWithDetails Course
        {
            get => _course;
            set
            {
                _course = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(StartDateDisplay));
                OnPropertyChanged(nameof(CompletedAtDisplay));
                OnPropertyChanged(nameof(CompletedAtVisible));
            }
        }

        public MyRatingDto MyRating
        {
            get => _myRating;
            set
            {
                _myRating = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(CourseGradeDisplay));
                OnPropertyChanged(nameof(CourseGradeVisible));
                OnPropertyChanged(nameof(MyRatingDisplay));
                OnPropertyChanged(nameof(MyRatingVisible));
            }
        }

        public CourseEnrollment MyEnrollment
        {
            get => _myEnrollment;
            set
            {
                _myEnrollment = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(MyEnrollmentStatusDisplay));
                OnPropertyChanged(nameof(MyEnrollmentVisible));
            }
        }

        public string Error { get => _error; set { _error = value; OnPropertyChanged(); } }
        public bool IsLoading { get => _isLoading; set { _isLoading = value; OnPropertyChanged(); } }

        // Role visibility flags
        public Visibility StudentSectionVisible =>
            _currentUser?.Role == UserRole.Student ? Visibility.Visible : Visibility.Collapsed;
        public Visibility StaffSectionVisible =>
            (_currentUser?.Role == UserRole.Professor || _currentUser?.Role == UserRole.Director)
                ? Visibility.Visible : Visibility.Collapsed;

        // Displays
        public string StartDateDisplay => _course?.StartDate ?? "—";
        public string CompletedAtDisplay => _course?.CompletedAt?.ToString("dd.MM.yyyy") ?? "—";
        public Visibility CompletedAtVisible =>
            _course?.CompletedAt != null ? Visibility.Visible : Visibility.Collapsed;

        public string CourseGradeDisplay =>
            _myRating?.CourseGrade != null ? $"{_myRating.CourseGrade:F2}" : "—";
        public Visibility CourseGradeVisible =>
            _myRating?.CourseGrade != null ? Visibility.Visible : Visibility.Collapsed;

        public string MyRatingDisplay =>
            _myRating?.HasRated == true && _myRating.Rating.HasValue ? $"{_myRating.Rating}/5" : "Not rated";
        public Visibility MyRatingVisible =>
            _course?.Status == CourseStatus.Completed ? Visibility.Visible : Visibility.Collapsed;

        public string MyEnrollmentStatusDisplay => _myEnrollment?.Status.ToString() ?? "Not enrolled";
        public Visibility MyEnrollmentVisible =>
            _myEnrollment != null ? Visibility.Visible : Visibility.Collapsed;

        public Action BackAction { get; set; }
        public RelayCommand<object> BackCommand { get; }

        public CourseDetailReadOnlyViewModel(Guid courseId, User currentUser)
        {
            _courseService = App.ServiceProvider.GetService<ICourseService>();
            _courseId = courseId;
            _currentUser = currentUser;

            BackCommand = new RelayCommand<object>(_ => BackAction?.Invoke(), _ => true);

            LoadAsync();
        }

        private async void LoadAsync()
        {
            IsLoading = true;
            Error = null;
            try
            {
                Course = await _courseService.GetCourseAsync(_courseId);

                if (_currentUser?.Role == UserRole.Student)
                {
                    try
                    {
                        var enrollments = await _courseService.GetMyEnrollmentsAsync();
                        MyEnrollment = enrollments?.FirstOrDefault(e => e.CourseId == _courseId);
                    }
                    catch { }

                    if (_course?.Status == CourseStatus.Completed)
                    {
                        try { MyRating = await _courseService.GetMyRatingAsync(_courseId); }
                        catch { }
                    }
                }
            }
            catch (ApiException ex) { Error = ex.Message; }
            catch { Error = "Could not load course."; }
            finally { IsLoading = false; }
        }
    }
}
