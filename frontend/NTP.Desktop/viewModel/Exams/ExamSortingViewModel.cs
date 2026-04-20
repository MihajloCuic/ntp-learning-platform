using NTP.Desktop.core;
using System;
using System.Windows;

namespace NTP.Desktop.viewModel.Exams
{
    public class ExamSortingViewModel : ObservableObject
    {
        private readonly Action<string> _sortCallback;

        private string _scheduledAtSorting = "None";

        private Visibility _scheduledAtPictureAsc = Visibility.Hidden;
        private Visibility _scheduledAtPictureDesc = Visibility.Hidden;

        public string ScheduledAtSorting
        {
            get => _scheduledAtSorting;
            set { _scheduledAtSorting = value; OnPropertyChanged(); }
        }

        public Visibility ScheduledAtPictureAsc
        {
            get => _scheduledAtPictureAsc;
            set { _scheduledAtPictureAsc = value; OnPropertyChanged(); }
        }

        public Visibility ScheduledAtPictureDesc
        {
            get => _scheduledAtPictureDesc;
            set { _scheduledAtPictureDesc = value; OnPropertyChanged(); }
        }

        public RelayCommand<string> ApplySortingCommand { get; set; }

        public ExamSortingViewModel(Action<string> sortCallback)
        {
            _sortCallback = sortCallback;
            ScheduledAtSorting = "None";
            ApplySortingCommand = new RelayCommand<string>(ApplySorting, _ => true);
        }

        private void ApplySorting(string sortingType)
        {
            switch (ScheduledAtSorting)
            {
                case "None":
                    ScheduledAtSorting = "Ascending";
                    ScheduledAtPictureAsc = Visibility.Visible;
                    ScheduledAtPictureDesc = Visibility.Hidden;
                    break;
                case "Ascending":
                    ScheduledAtSorting = "Descending";
                    ScheduledAtPictureAsc = Visibility.Hidden;
                    ScheduledAtPictureDesc = Visibility.Visible;
                    break;
                default:
                    ScheduledAtSorting = "None";
                    ScheduledAtPictureAsc = Visibility.Hidden;
                    ScheduledAtPictureDesc = Visibility.Hidden;
                    break;
            }

            _sortCallback?.Invoke(ScheduledAtSorting);
        }
    }
}
