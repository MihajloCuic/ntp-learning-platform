using NTP.Desktop.core;
using NTP.Desktop.model;
using NTP.Desktop.model.Courses;
using NTP.Desktop.service.Api;
using NTP.Desktop.service.Courses;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace NTP.Desktop.viewModel.Courses
{
    // Wrapper za svaki enrollment red — drži lokalni state (reject form otvoren/zatvoren, reason)
    public class EnrollmentItemViewModel : ObservableObject
    {
        public EnrollmentWithStudent Enrollment { get; }

        private bool _showRejectForm;
        public bool ShowRejectForm
        {
            get => _showRejectForm;
            set { _showRejectForm = value; OnPropertyChanged(); }
        }

        private string _rejectionReason = string.Empty;
        public string RejectionReason
        {
            get => _rejectionReason;
            set { _rejectionReason = value; OnPropertyChanged(); }
        }

        public bool IsPending => Enrollment.Status == EnrollmentStatus.Pending;
        public bool IsAccepted => Enrollment.Status == EnrollmentStatus.Accepted;
        public bool IsRejected => Enrollment.Status == EnrollmentStatus.Rejected;

        public EnrollmentItemViewModel(EnrollmentWithStudent enrollment)
        {
            Enrollment = enrollment;
        }
    }

    public class CourseEnrollmentsViewModel : ObservableObject
    {
        private readonly ICourseService _courseService;
        private readonly Guid _courseId;
        private readonly string _courseName;

        private ObservableCollection<EnrollmentItemViewModel> _pending = new();
        private ObservableCollection<EnrollmentItemViewModel> _processed = new();
        private string _error;

        public ObservableCollection<EnrollmentItemViewModel> PendingEnrollments
        {
            get => _pending;
            set { _pending = value; OnPropertyChanged(); }
        }

        public ObservableCollection<EnrollmentItemViewModel> ProcessedEnrollments
        {
            get => _processed;
            set { _processed = value; OnPropertyChanged(); }
        }

        public string CourseName => _courseName;

        public string Error
        {
            get => _error;
            set { _error = value; OnPropertyChanged(); }
        }

        public Action SwitchBackAction { get; set; }

        public RelayCommand<EnrollmentItemViewModel> AcceptCommand { get; }
        public RelayCommand<EnrollmentItemViewModel> OpenRejectFormCommand { get; }
        public RelayCommand<EnrollmentItemViewModel> ConfirmRejectCommand { get; }
        public RelayCommand<EnrollmentItemViewModel> CancelRejectCommand { get; }
        public RelayCommand<object> BackCommand { get; }

        public CourseEnrollmentsViewModel(Guid courseId, string courseName)
        {
            _courseService = App.ServiceProvider.GetService<ICourseService>();
            _courseId = courseId;
            _courseName = courseName;

            AcceptCommand = new RelayCommand<EnrollmentItemViewModel>(Accept, i => i?.IsPending == true);
            OpenRejectFormCommand = new RelayCommand<EnrollmentItemViewModel>(OpenRejectForm, i => i?.IsPending == true);
            ConfirmRejectCommand = new RelayCommand<EnrollmentItemViewModel>(ConfirmReject, i => i?.IsPending == true);
            CancelRejectCommand = new RelayCommand<EnrollmentItemViewModel>(i => { if (i != null) { i.ShowRejectForm = false; i.RejectionReason = string.Empty; } }, _ => true);
            BackCommand = new RelayCommand<object>(_ => SwitchBackAction?.Invoke(), _ => true);

            LoadEnrollments();
        }

        private async void LoadEnrollments()
        {
            try
            {
                var list = await _courseService.GetEnrollmentsAsync(_courseId);
                var items = list.Select(e => new EnrollmentItemViewModel(e)).ToList();

                PendingEnrollments = new ObservableCollection<EnrollmentItemViewModel>(
                    items.Where(i => i.IsPending));
                ProcessedEnrollments = new ObservableCollection<EnrollmentItemViewModel>(
                    items.Where(i => !i.IsPending));
            }
            catch (ApiException ex)
            {
                Error = ex.Message;
            }
            catch
            {
                Error = "Failed to load enrollments.";
            }
        }

        private async void Accept(EnrollmentItemViewModel item)
        {
            if (item == null) return;
            Error = null;
            try
            {
                var result = await _courseService.AcceptEnrollmentAsync(_courseId, item.Enrollment.Id);
                MoveToProcessed(item);
            }
            catch (ApiException ex) { Error = ex.Message; }
            catch { Error = "Could not accept enrollment."; }
        }

        private void OpenRejectForm(EnrollmentItemViewModel item)
        {
            if (item == null) return;
            // Zatvori sve ostale otvorene forme
            foreach (var i in PendingEnrollments)
                i.ShowRejectForm = false;
            item.ShowRejectForm = true;
        }

        private async void ConfirmReject(EnrollmentItemViewModel item)
        {
            if (item == null) return;
            Error = null;
            try
            {
                var dto = new RejectEnrollmentDto { Reason = item.RejectionReason.Trim() };
                await _courseService.RejectEnrollmentAsync(_courseId, item.Enrollment.Id, dto);
                item.ShowRejectForm = false;
                MoveToProcessed(item);
            }
            catch (ApiException ex) { Error = ex.Message; }
            catch { Error = "Could not reject enrollment."; }
        }

        private void MoveToProcessed(EnrollmentItemViewModel item)
        {
            PendingEnrollments.Remove(item);
            ProcessedEnrollments.Insert(0, item);
        }
    }
}
