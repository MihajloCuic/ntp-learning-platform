using NTP.Desktop.core;
using NTP.Desktop.model;
using NTP.Desktop.model.Notifications;
using NTP.Desktop.model.Users;
using NTP.Desktop.service.Api;
using NTP.Desktop.service.Notifications;
using NTP.Desktop.service.Users;
using NTP.Desktop.view.Users;
using NTP.Desktop.viewModel.Courses;
using NTP.Desktop.viewModel.Exams;
using NTP.Desktop.viewModel.Notifications;
using NTP.Desktop.viewModel.Reports;
using NTP.Desktop.viewModel.Search;
using NTP.Desktop.viewModel.Users;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.ObjectModel;

namespace NTP.Desktop.viewModel
{
    public class MainViewModel : ObservableObject
    {
        private readonly AuthService _authService;
        private readonly INotificationService _notificationService;
        private readonly IUserService _userService;

        private object _currentView;
        private User _currentUser;
        private string _username;
        private long _unreadNotificationCount;
        private bool _unreadNotificationsExist;
        private bool _isNotificationsOpen;
        private NotificationsOverlayViewModel _notificationsOverlayVM;
        private bool _isSearchOpen;
        private string _searchQuery = string.Empty;
        private GlobalSearchViewModel _globalSearchVM;

        public User CurrentUser
        {
            get { return _currentUser; }
            set { _currentUser = value; OnPropertyChanged(); }
        }
        public object CurrentView
        {
            get { return _currentView; }
            set { _currentView = value; OnPropertyChanged(); }
        }
        public string Username
        {
            get { return _username; }
            set { _username = value; OnPropertyChanged(); }
        }
        public long UnreadNotificationCount
        {
            get { return _unreadNotificationCount; }
            set { _unreadNotificationCount = value; OnPropertyChanged(); }
        }
        public bool UnreadNotificationsExist
        {
            get { return _unreadNotificationsExist; }
            set { _unreadNotificationsExist = value; OnPropertyChanged(); }
        }
        public bool IsNotificationsOpen
        {
            get { return _isNotificationsOpen; }
            set { _isNotificationsOpen = value; OnPropertyChanged(); }
        }
        public NotificationsOverlayViewModel NotificationsOverlayVM
        {
            get { return _notificationsOverlayVM; }
            set { _notificationsOverlayVM = value; OnPropertyChanged(); }
        }
        public bool IsSearchOpen
        {
            get { return _isSearchOpen; }
            set { _isSearchOpen = value; OnPropertyChanged(); }
        }
        public string SearchQuery
        {
            get { return _searchQuery; }
            set { _searchQuery = value; OnPropertyChanged(); }
        }
        public GlobalSearchViewModel GlobalSearchVM
        {
            get { return _globalSearchVM; }
            set { _globalSearchVM = value; OnPropertyChanged(); }
        }

        public RelayCommand<object> ToggleNotificationsCommand { get; set; }
        public RelayCommand<object> SubmitSearchCommand { get; set; }

        public string MenuItem1 { get; set; }
        public string MenuItem2 { get; set; }
        public string MenuItem3 { get; set; }
        public string MenuItem4 { get; set; }

        public RelayCommand<object> ChangeToMenuItem1Command { get; set; }
        public RelayCommand<object> ChangeToMenuItem2Command { get; set; }
        public RelayCommand<object> ChangeToMenuItem3Command { get; set; }
        public RelayCommand<object> ChangeToMenuItem4Command { get; set; }

        // student menu options
        public AvailableCoursesViewModel AvailableCoursesVM { get; set; }
        public EnrolledCoursesViewModel EnrolledCoursesVM { get; set; }
        public AvailableExamsViewModel AvailableExamsVM { get; set; }
        public StudentExamsViewModel StudentExamsVM { get; set; }

        // professor menu options
        public TeacherCoursesViewModel TeacherCoursesVM { get; set; }
        public StartCourseViewModel StartCourseVM { get; set; }
        public CreateCourseViewModel CreateCourseVM { get; set; }
        public CourseDetailViewModel CourseDetailVM { get; set; }
        public CourseEnrollmentsViewModel CourseEnrollmentsVM { get; set; }
        public TeacherExamsViewModel TeacherExamsVM { get; set; }
        public CreateExamViewModel CreateExamVM { get; set; }
        public GradeExamsViewModel GradeExamsVM { get; set; }
        public StartExamViewModel StartExamVM { get; set; }

        // director menu options
        public AllCoursesViewModel AllCoursesVM { get; set; }
        public ActiveTeachersViewModel ActiveTeachersVM { get; set; }
        public CreateTeacherViewModel CreateTeacherVM { get; set; }
        public ReportsViewModel ReportsVM { get; set; }
        public DirectorExamsViewModel DirectorExamsVM { get; set; }
        public SmartExamMakingViewModel SmartExamMakingVM { get; set; }
        public CompleteExamViewModel CompleteExamVM { get; set; }

        public RelayCommand<object> LogoutCommand { get; set; }
        public RelayCommand<object> EditUserProfileCommand { get; set; }
        public Action CloseAction { get; set; }

        public MainViewModel(User currentUser)
        {
            _currentUser = currentUser;
            _username = currentUser.FullName;

            _authService = App.ServiceProvider.GetService<AuthService>();
            _notificationService = App.ServiceProvider.GetService<INotificationService>();
            _userService = App.ServiceProvider.GetService<IUserService>();

            LoadUnreadNotifications();
            SetupMenuForRole(currentUser.Role);

            NotificationsOverlayVM = new NotificationsOverlayViewModel();
            NotificationsOverlayVM.NotificationClicked = OnNotificationClicked;

            GlobalSearchVM = new GlobalSearchViewModel(CurrentUser);
            GlobalSearchVM.ResultClicked = OnSearchResultClicked;
            GlobalSearchVM.CloseRequested = () => IsSearchOpen = false;

            ChangeToMenuItem1Command = new RelayCommand<object>(ChangeToMenuItem1, CanChangeToMenuItem1);
            ChangeToMenuItem2Command = new RelayCommand<object>(ChangeToMenuItem2, CanChangeToMenuItem2);
            ChangeToMenuItem3Command = new RelayCommand<object>(ChangeToMenuItem3, CanChangeToMenuItem3);
            ChangeToMenuItem4Command = new RelayCommand<object>(ChangeToMenuItem4, CanChangeToMenuItem4);
            LogoutCommand = new RelayCommand<object>(Logout, CanLogout);
            EditUserProfileCommand = new RelayCommand<object>(EditUserProfile, CanEditUserProfile);
            ToggleNotificationsCommand = new RelayCommand<object>(async _ => await ToggleNotifications(), _ => true);
            SubmitSearchCommand = new RelayCommand<object>(async _ => await SubmitSearch(), _ => true);
        }

        private async System.Threading.Tasks.Task SubmitSearch()
        {
            var q = SearchQuery?.Trim() ?? string.Empty;
            if (q.Length == 0)
            {
                IsSearchOpen = false;
                return;
            }
            IsSearchOpen = true;
            await GlobalSearchVM.SearchAsync(q);
        }

        private void OnSearchResultClicked(SearchResultItem r)
        {
            if (r == null) return;
            IsSearchOpen = false;

            switch (r.Kind)
            {
                case SearchResultKind.Course:
                    SwitchToCourseDetailReadOnly(r.Id);
                    break;
                case SearchResultKind.Exam:
                    SwitchToExamDetailReadOnly(r.Id);
                    break;
                case SearchResultKind.Teacher:
                    SwitchToTeacherDetailReadOnly(r.Id);
                    break;
            }
        }

        private void SwitchToCourseDetailReadOnly(Guid courseId)
        {
            var previous = CurrentView;
            var vm = new CourseDetailReadOnlyViewModel(courseId, CurrentUser);
            vm.BackAction = () => CurrentView = previous;
            CurrentView = vm;
        }

        private void SwitchToExamDetailReadOnly(Guid examId)
        {
            var previous = CurrentView;
            var vm = new ExamDetailReadOnlyViewModel(examId, CurrentUser);
            vm.BackAction = () => CurrentView = previous;
            CurrentView = vm;
        }

        private void SwitchToTeacherDetailReadOnly(Guid teacherId)
        {
            var previous = CurrentView;
            var vm = new TeacherDetailReadOnlyViewModel(teacherId);
            vm.BackAction = () => CurrentView = previous;
            CurrentView = vm;
        }

        private async System.Threading.Tasks.Task ToggleNotifications()
        {
            if (IsNotificationsOpen)
            {
                IsNotificationsOpen = false;
                return;
            }
            await NotificationsOverlayVM.ReloadAsync();
            IsNotificationsOpen = true;
        }

        private async void OnNotificationClicked(model.Notifications.Notification n)
        {
            if (n == null) return;

            IsNotificationsOpen = false;

            if (!n.IsRead)
            {
                try
                {
                    await _notificationService.MarkAsReadAsync(n.Id);
                    n.IsRead = true;
                }
                catch { }
                LoadUnreadNotifications();
            }

            NavigateFromNotification(n);
        }

        private void NavigateFromNotification(model.Notifications.Notification n)
        {
            var entityType = n.EntityType;
            var entityIdStr = n.EntityId;

            if (entityType == "course" && Guid.TryParse(entityIdStr, out var courseId))
            {
                switch (CurrentUser.Role)
                {
                    case UserRole.Student:
                        SwitchToStudentCourseDetail(courseId);
                        break;
                    case UserRole.Professor:
                    case UserRole.Director:
                        SwitchToCourseDetailView(courseId);
                        break;
                }
                return;
            }

            if (entityType == "exam")
            {
                switch (CurrentUser.Role)
                {
                    case UserRole.Student:
                        SwitchToStudentExams();
                        break;
                    case UserRole.Professor:
                        SwitchToTeacherExams();
                        break;
                    case UserRole.Director:
                        SwitchToDirectorExams();
                        break;
                }
            }
        }

        private async void LoadUnreadNotifications()
        {
            try
            {
                var count = await _notificationService.GetUnreadCountAsync();
                UnreadNotificationCount = count;
                UnreadNotificationsExist = count > 0;
            }
            catch
            {
                UnreadNotificationCount = 0;
                UnreadNotificationsExist = false;
            }
        }

        private void SetupMenuForRole(UserRole role)
        {
            switch (role)
            {
                case UserRole.Student:
                    AvailableCoursesVM = new AvailableCoursesViewModel(CurrentUser);
                    EnrolledCoursesVM = new EnrolledCoursesViewModel(CurrentUser);
                    EnrolledCoursesVM.OpenCourseAction = SwitchToStudentCourseDetail;
                    AvailableExamsVM = new AvailableExamsViewModel(CurrentUser);
                    StudentExamsVM = new StudentExamsViewModel(CurrentUser);
                    StudentExamsVM.SwitchToStartExamView = SwitchToStartExam;
                    CurrentView = AvailableCoursesVM;

                    MenuItem1 = "Available Courses";
                    MenuItem2 = "My Courses";
                    MenuItem3 = "Available Exams";
                    MenuItem4 = "My Exams";
                    break;

                case UserRole.Professor:
                    TeacherCoursesVM = new TeacherCoursesViewModel();
                    TeacherCoursesVM.SwitchToEditCourseView = SwitchToEditCourseView;
                    TeacherCoursesVM.SwitchToStartCourseView = SwitchToStartCourseView;
                    TeacherCoursesVM.SwitchToCourseDetailView = SwitchToCourseDetailView;
                    CreateCourseVM = new CreateCourseViewModel(CurrentUser);
                    CreateCourseVM.SwitchToTeacherCoursesView = _ => SwitchToTeacherCourses();
                    TeacherExamsVM = new TeacherExamsViewModel();
                    TeacherExamsVM.SwitchToEditExamView = SwitchToEditExamView;
                    TeacherExamsVM.SwitchToCreateExamView = SwitchToCreateExam;
                    CreateExamVM = new CreateExamViewModel(CurrentUser);
                    CreateExamVM.SwitchToTeacherExams = SwitchToTeacherExams;
                    CurrentView = TeacherCoursesVM;

                    MenuItem1 = "My Courses";
                    MenuItem2 = "Create Course";
                    MenuItem3 = "My Exams";
                    MenuItem4 = "Create Exam";
                    break;

                case UserRole.Director:
                    ActiveTeachersVM = new ActiveTeachersViewModel();
                    ActiveTeachersVM.OpenEditWindowAction = EditTeacher;
                    ActiveTeachersVM.OpenCreateTeacherView = OpenCreateTeacherView;
                    AllCoursesVM = new AllCoursesViewModel();
                    AllCoursesVM.SwitchToCourseDetailView = SwitchToCourseDetailView;
                    AllCoursesVM.SwitchToCreateCourseView = SwitchToDirectorCreateCourse;
                    DirectorExamsVM = new DirectorExamsViewModel();
                    DirectorExamsVM.SwitchToSmartExamView = SwitchToSmartExam;
                    DirectorExamsVM.SwitchToEditExamView = SwitchToDirectorEditExam;
                    DirectorExamsVM.SwitchToCompleteExamView = SwitchToCompleteExam;
                    ReportsVM = new ReportsViewModel();
                    CurrentView = ActiveTeachersVM;

                    MenuItem1 = "All Teachers";
                    MenuItem2 = "All Courses";
                    MenuItem3 = "All Exams";
                    MenuItem4 = "Reports";
                    break;
            }
        }

        private void SwitchToStartCourseView(int courseId)
        {
            if (CurrentUser.Role == UserRole.Professor)
            {
                StartCourseVM = new StartCourseViewModel(courseId, CurrentUser.Email);
                StartCourseVM.SwitchToTeacherCourses = _ => SwitchToTeacherCourses();
                CurrentView = StartCourseVM;
            }
        }
        private void SwitchToEditCourseView(int courseId)
        {
            if (CurrentUser.Role == UserRole.Professor)
            {
                CreateCourseVM = new CreateCourseViewModel(CurrentUser);
                CreateCourseVM.SwitchToTeacherCoursesView = _ => SwitchToTeacherCourses();
                CurrentView = CreateCourseVM;
            }
        }

        private void SwitchToTeacherCourses()
        {
            TeacherCoursesVM = new TeacherCoursesViewModel();
            TeacherCoursesVM.SwitchToEditCourseView = SwitchToEditCourseView;
            TeacherCoursesVM.SwitchToStartCourseView = SwitchToStartCourseView;
            TeacherCoursesVM.SwitchToCourseDetailView = SwitchToCourseDetailView;
            CurrentView = TeacherCoursesVM;
        }

        private void SwitchToDirectorAllCourses()
        {
            AllCoursesVM = new AllCoursesViewModel();
            AllCoursesVM.SwitchToCourseDetailView = SwitchToCourseDetailView;
            AllCoursesVM.SwitchToCreateCourseView = SwitchToDirectorCreateCourse;
            CurrentView = AllCoursesVM;
        }

        private void SwitchToDirectorCreateCourse()
        {
            var vm = new CreateCourseViewModel();
            vm.SetDirectorUser(CurrentUser);
            vm.SwitchToTeacherCoursesView = _ => SwitchToDirectorAllCourses();
            CurrentView = vm;
        }

        private void SwitchToCourseDetailView(Guid courseId)
        {
            if (CurrentUser.Role == UserRole.Professor || CurrentUser.Role == UserRole.Director)
            {
                CourseDetailVM = new CourseDetailViewModel(courseId);
                CourseDetailVM.BackAction = CurrentUser.Role == UserRole.Director
                    ? SwitchToDirectorAllCourses
                    : (Action)SwitchToTeacherCourses;
                CourseDetailVM.OpenEnrollmentsAction = SwitchToCourseEnrollmentsView;
                CurrentView = CourseDetailVM;
            }
        }

        private void SwitchToCourseEnrollmentsView(Guid courseId, string courseName)
        {
            if (CurrentUser.Role == UserRole.Professor || CurrentUser.Role == UserRole.Director)
            {
                CourseEnrollmentsVM = new CourseEnrollmentsViewModel(courseId, courseName);
                CourseEnrollmentsVM.SwitchBackAction = () => SwitchToCourseDetailView(courseId);
                CurrentView = CourseEnrollmentsVM;
            }
        }

        private void SwitchToStudentCourseDetail(Guid courseId)
        {
            var vm = new StudentCourseDetailViewModel(courseId);

            void GoToEnrolledCourses()
            {
                EnrolledCoursesVM = new EnrolledCoursesViewModel(CurrentUser);
                EnrolledCoursesVM.OpenCourseAction = SwitchToStudentCourseDetail;
                CurrentView = EnrolledCoursesVM;
            }

            vm.BackAction = GoToEnrolledCourses;
            vm.DropoutAction = GoToEnrolledCourses;
            CurrentView = vm;
        }

        private void SwitchToStudentExams()
        {
            StudentExamsVM = new StudentExamsViewModel(CurrentUser);
            StudentExamsVM.SwitchToStartExamView = SwitchToStartExam;
            CurrentView = StudentExamsVM;
        }

        private void SwitchToStartExam(Guid examId)
        {
            if (CurrentUser.Role == UserRole.Student)
            {
                var vm = new StartExamViewModel(examId);
                vm.SwitchToMyExams = SwitchToStudentExams;
                CurrentView = vm;
            }
        }

        private void SwitchToCreateExam()
        {
            if (CurrentUser.Role == UserRole.Professor)
            {
                CreateExamVM = new CreateExamViewModel(CurrentUser);
                CreateExamVM.SwitchToTeacherExams = SwitchToTeacherExams;
                CurrentView = CreateExamVM;
            }
        }

        private void SwitchToEditExamView(Guid examId)
        {
            if (CurrentUser.Role == UserRole.Professor)
            {
                CreateExamVM = new CreateExamViewModel(CurrentUser, examId);
                CreateExamVM.SwitchToTeacherExams = SwitchToTeacherExams;
                CurrentView = CreateExamVM;
            }
        }

        private void SwitchToTeacherExams()
        {
            TeacherExamsVM = new TeacherExamsViewModel();
            TeacherExamsVM.SwitchToEditExamView = SwitchToEditExamView;
            TeacherExamsVM.SwitchToCreateExamView = SwitchToCreateExam;
            CurrentView = TeacherExamsVM;
        }

        private bool CanChangeToMenuItem1(object? parameter)
        {
            return CurrentUser.Role switch
            {
                UserRole.Student => !(CurrentView is AvailableCoursesViewModel),
                UserRole.Professor => !(CurrentView is TeacherCoursesViewModel),
                UserRole.Director => !(CurrentView is ActiveTeachersViewModel),
                _ => false
            };
        }
        private void ChangeToMenuItem1(object parameter)
        {
            switch (CurrentUser.Role)
            {
                case UserRole.Student:
                    AvailableCoursesVM = new AvailableCoursesViewModel(CurrentUser);
                    CurrentView = AvailableCoursesVM;
                    break;
                case UserRole.Professor:
                    SwitchToTeacherCourses();
                    break;
                case UserRole.Director:
                    CurrentView = ActiveTeachersVM;
                    break;
            }
        }

        private bool CanChangeToMenuItem2(object? parameter)
        {
            return CurrentUser.Role switch
            {
                UserRole.Student => !(CurrentView is EnrolledCoursesViewModel),
                UserRole.Professor => !(CurrentView is CreateCourseViewModel),
                UserRole.Director => !(CurrentView is AllCoursesViewModel),
                _ => false
            };
        }
        private void ChangeToMenuItem2(object parameter)
        {
            switch (CurrentUser.Role)
            {
                case UserRole.Student:
                    EnrolledCoursesVM = new EnrolledCoursesViewModel(CurrentUser);
                    EnrolledCoursesVM.OpenCourseAction = SwitchToStudentCourseDetail;
                    CurrentView = EnrolledCoursesVM;
                    break;
                case UserRole.Professor:
                    CreateCourseVM = new CreateCourseViewModel(CurrentUser);
                    CreateCourseVM.SwitchToTeacherCoursesView = _ => SwitchToTeacherCourses();
                    CurrentView = CreateCourseVM;
                    break;
                case UserRole.Director:
                    SwitchToDirectorAllCourses();
                    break;
            }
        }

        private bool CanChangeToMenuItem3(object? parameter)
        {
            return CurrentUser.Role switch
            {
                UserRole.Student => !(CurrentView is AvailableExamsViewModel),
                UserRole.Professor => !(CurrentView is TeacherExamsViewModel),
                UserRole.Director => !(CurrentView is DirectorExamsViewModel),
                _ => false
            };
        }
        private void ChangeToMenuItem3(object parameter)
        {
            switch (CurrentUser.Role)
            {
                case UserRole.Student:
                    CurrentView = AvailableExamsVM;
                    break;
                case UserRole.Professor:
                    SwitchToTeacherExams();
                    break;
                case UserRole.Director:
                    SwitchToDirectorExams();
                    break;
            }
        }

        private bool CanChangeToMenuItem4(object? parameter)
        {
            return CurrentUser.Role switch
            {
                UserRole.Student => !(CurrentView is StudentExamsViewModel || CurrentView is StartExamViewModel),
                UserRole.Professor => !(CurrentView is CreateExamViewModel),
                UserRole.Director => !(CurrentView is ExamGradeNotificationViewModel),
                _ => false
            };
        }
        private void ChangeToMenuItem4(object parameter)
        {
            switch (CurrentUser.Role)
            {
                case UserRole.Student:
                    SwitchToStudentExams();
                    break;
                case UserRole.Professor:
                    SwitchToCreateExam();
                    break;
                case UserRole.Director:
                    SwitchToDirectorReports();
                    break;
            }
        }

        private void SwitchToDirectorReports()
        {
            ReportsVM = new ReportsViewModel();
            CurrentView = ReportsVM;
        }

        private bool CanLogout(object? parameter) { return CurrentUser != null; }
        private async void Logout(object? parameter)
        {
            try
            {
                await _authService.LogoutAsync();
            }
            catch { }

            Login login = new Login();
            login.Show();
            CloseAction();
        }

        private bool CanEditUserProfile(object? parameter) { return CurrentUser != null; }
        private void EditUserProfile(object? parameter)
        {
            Register editProfile = new Register(CurrentUser);
            editProfile.Show();
            CloseAction();
        }

        private async void EditTeacher(string teacherId)
        {
            try
            {
                if (Guid.TryParse(teacherId, out var id))
                {
                    var teacher = await _userService.GetUserByIdAsync(id);
                    Register editTeacherView = new Register(teacher, CurrentUser);
                    editTeacherView.Show();
                    CloseAction();
                }
            }
            catch { }
        }

        private void OpenCreateTeacherView()
        {
            CreateTeacherVM = new CreateTeacherViewModel();
            CreateTeacherVM.CloseAction = CloseCreateTeacherView;
            CurrentView = CreateTeacherVM;
        }

        private void CloseCreateTeacherView()
        {
            if (CurrentUser.Role == UserRole.Director)
            {
                ActiveTeachersVM = new ActiveTeachersViewModel();
                ActiveTeachersVM.OpenEditWindowAction = EditTeacher;
                ActiveTeachersVM.OpenCreateTeacherView = OpenCreateTeacherView;
                CurrentView = ActiveTeachersVM;
            }
        }

        private void SwitchToDirectorExams()
        {
            DirectorExamsVM = new DirectorExamsViewModel();
            DirectorExamsVM.SwitchToSmartExamView = SwitchToSmartExam;
            DirectorExamsVM.SwitchToEditExamView = SwitchToDirectorEditExam;
            DirectorExamsVM.SwitchToCompleteExamView = SwitchToCompleteExam;
            CurrentView = DirectorExamsVM;
        }

        private void SwitchToCompleteExam(Guid examId)
        {
            if (CurrentUser.Role == UserRole.Director)
            {
                CompleteExamVM = new CompleteExamViewModel(examId);
                CompleteExamVM.SwitchToDirectorExams = SwitchToDirectorExams;
                CurrentView = CompleteExamVM;
            }
        }

        private void SwitchToSmartExam()
        {
            if (CurrentUser.Role == UserRole.Director)
            {
                SmartExamMakingVM = new SmartExamMakingViewModel();
                SmartExamMakingVM.SwitchToDirectorExams = SwitchToDirectorExams;
                CurrentView = SmartExamMakingVM;
            }
        }

        private void SwitchToDirectorEditExam(Guid examId)
        {
            if (CurrentUser.Role == UserRole.Director)
            {
                CreateExamVM = new CreateExamViewModel(CurrentUser, examId);
                CreateExamVM.SwitchToTeacherExams = SwitchToDirectorExams;
                CurrentView = CreateExamVM;
            }
        }
    }
}
