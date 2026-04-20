using Microsoft.Extensions.DependencyInjection;
using NTP.Desktop.core;
using NTP.Desktop.model;
using NTP.Desktop.model.Courses;
using NTP.Desktop.model.Exams;
using NTP.Desktop.model.Users;
using NTP.Desktop.service.Courses;
using NTP.Desktop.service.Exams;
using NTP.Desktop.service.Users;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace NTP.Desktop.viewModel.Search
{
    public enum SearchResultKind { Course, Exam, Teacher }

    public class SearchResultItem
    {
        public SearchResultKind Kind { get; set; }
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Subtitle { get; set; } = string.Empty;
        public string KindLabel => Kind switch
        {
            SearchResultKind.Course => "Course",
            SearchResultKind.Exam => "Exam",
            SearchResultKind.Teacher => "Teacher",
            _ => ""
        };
    }

    public class GlobalSearchViewModel : ObservableObject
    {
        private readonly ICourseService _courseService;
        private readonly IExamService _examService;
        private readonly IUserService _userService;
        private readonly User _currentUser;

        private string _query = string.Empty;
        private bool _isLoading;
        private string _message;
        private ObservableCollection<SearchResultItem> _results = new();

        public string Query
        {
            get => _query;
            set { _query = value; OnPropertyChanged(); }
        }

        public bool IsLoading { get => _isLoading; set { _isLoading = value; OnPropertyChanged(); } }

        public string Message { get => _message; set { _message = value; OnPropertyChanged(); } }

        public ObservableCollection<SearchResultItem> Results
        {
            get => _results;
            set
            {
                _results = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsEmpty));
            }
        }

        public bool IsEmpty => _results == null || _results.Count == 0;

        public Action<SearchResultItem> ResultClicked { get; set; }
        public Action CloseRequested { get; set; }

        public RelayCommand<SearchResultItem> ClickCommand { get; }
        public RelayCommand<object> CloseCommand { get; }

        public GlobalSearchViewModel(User currentUser)
        {
            _currentUser = currentUser;
            _courseService = App.ServiceProvider.GetService<ICourseService>();
            _examService = App.ServiceProvider.GetService<IExamService>();
            _userService = App.ServiceProvider.GetService<IUserService>();

            ClickCommand = new RelayCommand<SearchResultItem>(
                r => ResultClicked?.Invoke(r), r => r != null);
            CloseCommand = new RelayCommand<object>(_ => CloseRequested?.Invoke(), _ => true);
        }

        public async Task SearchAsync(string query)
        {
            Query = query ?? string.Empty;
            var q = Query.Trim();
            if (q.Length == 0)
            {
                Results = new ObservableCollection<SearchResultItem>();
                Message = "Type to search…";
                return;
            }

            IsLoading = true;
            Message = null;
            try
            {
                var items = _currentUser?.Role switch
                {
                    UserRole.Student => await SearchForStudentAsync(q),
                    UserRole.Professor => await SearchForProfessorAsync(q),
                    UserRole.Director => await SearchForDirectorAsync(q),
                    _ => new ObservableCollection<SearchResultItem>()
                };
                Results = items;
                if (items.Count == 0) Message = "No results.";
            }
            catch
            {
                Results = new ObservableCollection<SearchResultItem>();
                Message = "Search failed.";
            }
            finally { IsLoading = false; }
        }

        private async Task<ObservableCollection<SearchResultItem>> SearchForStudentAsync(string q)
        {
            var list = new ObservableCollection<SearchResultItem>();

            // Available + enrolled courses (union, dedup by id)
            var availTask = _courseService.GetCoursesAsync(new CourseFilter { Search = q, Status = CourseStatus.EnrollmentOpen });
            var enrolledTask = _courseService.GetEnrolledCoursesAsync();
            var availExamTask = _examService.GetAvailableExamsAsync(new ExamFilter { Search = q });
            await Task.WhenAll(availTask, enrolledTask, availExamTask);

            var seenCourses = new System.Collections.Generic.HashSet<Guid>();
            foreach (var c in availTask.Result ?? new()) AddCourse(list, c, seenCourses);
            foreach (var c in (enrolledTask.Result ?? new()).Where(c => ContainsIgnoreCase(c.Name, q)))
                AddCourse(list, c, seenCourses);

            foreach (var e in availExamTask.Result ?? new())
                AddExam(list, e);

            return list;
        }

        private async Task<ObservableCollection<SearchResultItem>> SearchForProfessorAsync(string q)
        {
            var list = new ObservableCollection<SearchResultItem>();

            var coursesTask = _courseService.GetMyCoursesAsync();
            var examsTask = _examService.GetMyExamsAsync();
            await Task.WhenAll(coursesTask, examsTask);

            foreach (var c in (coursesTask.Result ?? new()).Where(c => ContainsIgnoreCase(c.Name, q)))
                list.Add(new SearchResultItem { Kind = SearchResultKind.Course, Id = c.Id, Title = c.Name, Subtitle = $"{c.CourseTypeName} • {c.Level}" });

            foreach (var e in (examsTask.Result ?? new()).Where(e => ContainsIgnoreCase(e.Name, q)))
                list.Add(new SearchResultItem { Kind = SearchResultKind.Exam, Id = e.Id, Title = e.Name, Subtitle = $"{e.CourseTypeName} • {e.Level}" });

            return list;
        }

        private async Task<ObservableCollection<SearchResultItem>> SearchForDirectorAsync(string q)
        {
            var list = new ObservableCollection<SearchResultItem>();

            var coursesTask = _courseService.GetCoursesAsync(new CourseFilter { Search = q });
            var examsTask = _examService.GetExamsAsync(new ExamFilter { Search = q });
            var teachersTask = _userService.GetAllUsersAsync(UserRole.Professor);
            await Task.WhenAll(coursesTask, examsTask, teachersTask);

            foreach (var c in coursesTask.Result ?? new())
                list.Add(new SearchResultItem { Kind = SearchResultKind.Course, Id = c.Id, Title = c.Name, Subtitle = $"{c.CourseTypeName} • {c.Level}" });

            foreach (var e in examsTask.Result ?? new())
                list.Add(new SearchResultItem { Kind = SearchResultKind.Exam, Id = e.Id, Title = e.Name, Subtitle = $"{e.CourseTypeName} • {e.Level}" });

            foreach (var t in (teachersTask.Result ?? new()).Where(u => ContainsIgnoreCase(u.FullName, q) || ContainsIgnoreCase(u.Email, q)))
                list.Add(new SearchResultItem { Kind = SearchResultKind.Teacher, Id = t.Id, Title = t.FullName, Subtitle = t.Email });

            return list;
        }

        private static void AddCourse(ObservableCollection<SearchResultItem> list, CourseWithDetails c, System.Collections.Generic.HashSet<Guid> seen)
        {
            if (!seen.Add(c.Id)) return;
            list.Add(new SearchResultItem { Kind = SearchResultKind.Course, Id = c.Id, Title = c.Name, Subtitle = $"{c.CourseTypeName} • {c.Level}" });
        }

        private static void AddExam(ObservableCollection<SearchResultItem> list, ExamWithDetails e)
        {
            list.Add(new SearchResultItem { Kind = SearchResultKind.Exam, Id = e.Id, Title = e.Name, Subtitle = $"{e.CourseTypeName} • {e.Level}" });
        }

        private static bool ContainsIgnoreCase(string haystack, string needle) =>
            !string.IsNullOrEmpty(haystack) &&
            haystack.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
