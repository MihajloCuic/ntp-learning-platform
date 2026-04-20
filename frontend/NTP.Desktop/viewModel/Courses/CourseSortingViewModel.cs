using NTP.Desktop.core;
using System.Windows;

namespace NTP.Desktop.viewModel.Courses
{
    public class CourseSortingViewModel : ObservableObject
    {
        private readonly Action<string, string> _sortCallback;

        private string _beginningDateSorting;
        private string _durationSorting;

        private Visibility _beginningDatePictureasc = Visibility.Hidden;
        private Visibility _beginningDatePictureDesc = Visibility.Hidden;
        private Visibility _durationPictureAsc = Visibility.Hidden;
        private Visibility _durationPictureDesc = Visibility.Hidden;

        public string BeginningDateSorting
        {
            get => _beginningDateSorting;
            set { _beginningDateSorting = value; OnPropertyChanged(); }
        }
        public string DurationSorting
        {
            get => _durationSorting;
            set { _durationSorting = value; OnPropertyChanged(); }
        }

        public Visibility BeginningDatePictureAsc
        {
            get => _beginningDatePictureasc;
            set { _beginningDatePictureasc = value; OnPropertyChanged(); }
        }
        public Visibility BeginningDatePictureDesc
        {
            get => _beginningDatePictureDesc;
            set { _beginningDatePictureDesc = value; OnPropertyChanged(); }
        }
        public Visibility DurationPictureAsc
        {
            get => _durationPictureAsc;
            set { _durationPictureAsc = value; OnPropertyChanged(); }
        }
        public Visibility DurationPictureDesc
        {
            get => _durationPictureDesc;
            set { _durationPictureDesc = value; OnPropertyChanged(); }
        }

        public RelayCommand<string> ApplySortingCommand { get; set; }

        public CourseSortingViewModel(Action<string, string> sortCallback)
        {
            _sortCallback = sortCallback;
            BeginningDateSorting = "None";
            DurationSorting = "None";
            ApplySortingCommand = new RelayCommand<string>(ApplySorting, CanApplySorting);
        }

        private bool CanApplySorting(string parameter) { return true; }
        private void ApplySorting(string sortingType)
        {
            if (sortingType == "beginningDate")
            {
                BeginningDateSorting = SortingType(BeginningDateSorting, sortingType);
            }
            if (sortingType == "duration")
            {
                DurationSorting = SortingType(DurationSorting, sortingType);
            }

            _sortCallback?.Invoke(BeginningDateSorting, DurationSorting);
        }

        private string SortingType(string direction, string sortingType)
        {
            string newDirection = "";
            if (direction == "None" && sortingType == "beginningDate")
            {
                BeginningDatePictureDesc = Visibility.Hidden;
                BeginningDatePictureAsc = Visibility.Visible;
                newDirection = "Ascending";
            }
            else if (direction == "None" && sortingType == "duration")
            {
                DurationPictureDesc = Visibility.Hidden;
                DurationPictureAsc = Visibility.Visible;
                newDirection = "Ascending";
            }
            else if (direction == "Descending" && sortingType == "beginningDate")
            {
                BeginningDatePictureDesc = Visibility.Hidden;
                BeginningDatePictureAsc = Visibility.Hidden;
                newDirection = "None";
            }
            else if (direction == "Descending" && sortingType == "duration")
            {
                DurationPictureDesc = Visibility.Hidden;
                DurationPictureAsc = Visibility.Hidden;
                newDirection = "None";
            }
            else if (direction == "Ascending" && sortingType == "beginningDate")
            {
                BeginningDatePictureDesc = Visibility.Visible;
                BeginningDatePictureAsc = Visibility.Hidden;
                newDirection = "Descending";
            }
            else if (direction == "Ascending" && sortingType == "duration")
            {
                DurationPictureDesc = Visibility.Visible;
                DurationPictureAsc = Visibility.Hidden;
                newDirection = "Descending";
            }
            return newDirection;
        }
    }
}
