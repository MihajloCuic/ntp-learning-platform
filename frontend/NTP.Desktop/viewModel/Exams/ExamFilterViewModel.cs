using NTP.Desktop.core;
using NTP.Desktop.model;
using System;
using System.Windows;

namespace NTP.Desktop.viewModel.Exams
{
    public class ExamFilterViewModel : ObservableObject
    {
        private readonly Action<string, CourseLevel?, ExamStatus?> _filterCallback;

        private string _examNameFilter = string.Empty;
        private CourseLevel? _examLevelFilter;
        private ExamStatus? _examStatusFilter;

        private Visibility _examNameVisible = Visibility.Collapsed;
        private Visibility _examLevelVisible = Visibility.Collapsed;
        private Visibility _examStatusVisible = Visibility.Collapsed;

        public string ExamNameFilter
        {
            get => _examNameFilter;
            set { _examNameFilter = value; OnPropertyChanged(); }
        }

        public Array Levels => Enum.GetValues(typeof(CourseLevel));
        public Array Statuses => Enum.GetValues(typeof(ExamStatus));

        public CourseLevel? ExamLevelFilter
        {
            get => _examLevelFilter;
            set { _examLevelFilter = value; OnPropertyChanged(); }
        }

        public ExamStatus? ExamStatusFilter
        {
            get => _examStatusFilter;
            set { _examStatusFilter = value; OnPropertyChanged(); }
        }

        public Visibility ExamNameVisible
        {
            get => _examNameVisible;
            set { _examNameVisible = value; OnPropertyChanged(); }
        }

        public Visibility ExamLevelVisible
        {
            get => _examLevelVisible;
            set { _examLevelVisible = value; OnPropertyChanged(); }
        }

        public Visibility ExamStatusVisible
        {
            get => _examStatusVisible;
            set { _examStatusVisible = value; OnPropertyChanged(); }
        }

        public RelayCommand<object> FilterCommand { get; set; }
        public RelayCommand<string> CancelFilterCommand { get; set; }

        public ExamFilterViewModel(Action<string, CourseLevel?, ExamStatus?> filterCallback)
        {
            _filterCallback = filterCallback;
            FilterCommand = new RelayCommand<object>(ApplyFilters, _ => true);
            CancelFilterCommand = new RelayCommand<string>(CancelFilter, _ => true);
        }

        private void ApplyFilters(object? parameter)
        {
            ExamNameVisible = !string.IsNullOrEmpty(_examNameFilter) ? Visibility.Visible : Visibility.Collapsed;
            ExamLevelVisible = _examLevelFilter.HasValue ? Visibility.Visible : Visibility.Collapsed;
            ExamStatusVisible = _examStatusFilter.HasValue ? Visibility.Visible : Visibility.Collapsed;

            _filterCallback?.Invoke(_examNameFilter, _examLevelFilter, _examStatusFilter);
        }

        private void CancelFilter(string filterType)
        {
            switch (filterType)
            {
                case "ExamName":
                    ExamNameFilter = string.Empty;
                    ExamNameVisible = Visibility.Collapsed;
                    break;
                case "ExamLevel":
                    ExamLevelFilter = null;
                    ExamLevelVisible = Visibility.Collapsed;
                    break;
                case "ExamStatus":
                    ExamStatusFilter = null;
                    ExamStatusVisible = Visibility.Collapsed;
                    break;
            }
            _filterCallback?.Invoke(_examNameFilter, _examLevelFilter, _examStatusFilter);
        }
    }
}
