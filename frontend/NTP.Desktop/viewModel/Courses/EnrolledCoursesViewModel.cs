using NTP.Desktop.core;
using NTP.Desktop.model.Courses;
using NTP.Desktop.model.Users;
using NTP.Desktop.service.Api;
using NTP.Desktop.service.Courses;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace NTP.Desktop.viewModel.Courses
{
    public class EnrolledCoursesViewModel : ObservableObject
    {
        private readonly ICourseService _courseService;
        private List<CourseWithDetails> _allCourses = new();
        private ObservableCollection<CourseWithDetails> _enrolledCourses = new();
        private int _pageNumber = 1;
        private const int PageSize = 6;

        public ObservableCollection<CourseWithDetails> EnrolledCourses
        {
            get => _enrolledCourses;
            set { _enrolledCourses = value; OnPropertyChanged(); }
        }
        public int PageNumber
        {
            get => _pageNumber;
            set { _pageNumber = value; OnPropertyChanged(); }
        }

        public Action<Guid> OpenCourseAction { get; set; }

        public RelayCommand<Guid> OpenCourseCommand { get; }
        public RelayCommand<object> PreviousPageCommand { get; }
        public RelayCommand<object> NextPageCommand { get; }

        public EnrolledCoursesViewModel(User user)
        {
            _courseService = App.ServiceProvider.GetService<ICourseService>();

            OpenCourseCommand = new RelayCommand<Guid>(id => OpenCourseAction?.Invoke(id), _ => true);
            PreviousPageCommand = new RelayCommand<object>(_ => { if (PageNumber > 1) { PageNumber--; UpdatePage(); } }, _ => PageNumber > 1);
            NextPageCommand = new RelayCommand<object>(_ => { if (PageNumber * PageSize < _allCourses.Count) { PageNumber++; UpdatePage(); } }, _ => PageNumber * PageSize < _allCourses.Count);

            LoadCourses();
        }

        private async void LoadCourses()
        {
            try
            {
                var courses = await _courseService.GetEnrolledCoursesAsync();
                _allCourses = courses ?? new List<CourseWithDetails>();
                PageNumber = 1;
                UpdatePage();
            }
            catch (ApiException)
            {
                _allCourses = new List<CourseWithDetails>();
                UpdatePage();
            }
        }

        private void UpdatePage()
        {
            var paged = _allCourses.Skip((PageNumber - 1) * PageSize).Take(PageSize).ToList();
            EnrolledCourses = new ObservableCollection<CourseWithDetails>(paged);
        }
    }
}
