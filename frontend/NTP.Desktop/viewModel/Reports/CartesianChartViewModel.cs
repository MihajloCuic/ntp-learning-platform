using System.Collections.Generic;
using System.Linq;
using System.Windows;
using LiveCharts;
using LiveCharts.Wpf;
using NTP.Desktop.core;

namespace NTP.Desktop.viewModel.Reports
{
    public class CartesianChartViewModel : ObservableObject
    {
        private SeriesCollection _seriesValues = new();
        private string[] _labels = System.Array.Empty<string>();
        private string _xTitle = string.Empty;

        private string _leftAxisTitle = string.Empty;
        private double _leftAxisMin = double.NaN;
        private double _leftAxisMax = double.NaN;

        private string _rightAxisTitle = string.Empty;
        private double _rightAxisMin = double.NaN;
        private double _rightAxisMax = double.NaN;
        private Visibility _rightAxisVisibility = Visibility.Collapsed;

        public SeriesCollection SeriesValues
        {
            get => _seriesValues;
            set { _seriesValues = value; OnPropertyChanged(nameof(SeriesValues)); }
        }

        public string[] Labels
        {
            get => _labels;
            set { _labels = value; OnPropertyChanged(nameof(Labels)); }
        }

        public string XTitle
        {
            get => _xTitle;
            set { _xTitle = value; OnPropertyChanged(nameof(XTitle)); }
        }

        public string LeftAxisTitle
        {
            get => _leftAxisTitle;
            set { _leftAxisTitle = value; OnPropertyChanged(nameof(LeftAxisTitle)); }
        }

        public double LeftAxisMin
        {
            get => _leftAxisMin;
            set { _leftAxisMin = value; OnPropertyChanged(nameof(LeftAxisMin)); }
        }

        public double LeftAxisMax
        {
            get => _leftAxisMax;
            set { _leftAxisMax = value; OnPropertyChanged(nameof(LeftAxisMax)); }
        }

        public string RightAxisTitle
        {
            get => _rightAxisTitle;
            set { _rightAxisTitle = value; OnPropertyChanged(nameof(RightAxisTitle)); }
        }

        public double RightAxisMin
        {
            get => _rightAxisMin;
            set { _rightAxisMin = value; OnPropertyChanged(nameof(RightAxisMin)); }
        }

        public double RightAxisMax
        {
            get => _rightAxisMax;
            set { _rightAxisMax = value; OnPropertyChanged(nameof(RightAxisMax)); }
        }

        public Visibility RightAxisVisibility
        {
            get => _rightAxisVisibility;
            set { _rightAxisVisibility = value; OnPropertyChanged(nameof(RightAxisVisibility)); }
        }

        /// <summary>Single-axis bar chart.</summary>
        public void SetData(
            IEnumerable<string> labels,
            IEnumerable<(string seriesTitle, IEnumerable<double> values)> series,
            string xTitle,
            string yTitle)
        {
            Labels = labels.ToArray();
            var collection = new SeriesCollection();
            foreach (var (title, values) in series)
            {
                collection.Add(new ColumnSeries
                {
                    Title = title,
                    Values = new ChartValues<double>(values),
                    ScalesYAt = 0
                });
            }
            SeriesValues = collection;
            XTitle = xTitle;
            LeftAxisTitle = yTitle;
            LeftAxisMin = double.NaN;
            LeftAxisMax = double.NaN;
            RightAxisVisibility = Visibility.Collapsed;
        }

        /// <summary>Dual-axis bar chart. Each series binds to axisIndex (0 = left, 1 = right).</summary>
        public void SetDualAxisData(
            IEnumerable<string> labels,
            IEnumerable<(string seriesTitle, IEnumerable<double> values, int axisIndex)> series,
            string xTitle,
            string leftAxisTitle,
            string rightAxisTitle,
            double leftMin = double.NaN,
            double leftMax = double.NaN,
            double rightMin = double.NaN,
            double rightMax = double.NaN)
        {
            Labels = labels.ToArray();
            var collection = new SeriesCollection();
            foreach (var (title, values, axisIndex) in series)
            {
                collection.Add(new ColumnSeries
                {
                    Title = title,
                    Values = new ChartValues<double>(values),
                    ScalesYAt = axisIndex
                });
            }
            SeriesValues = collection;
            XTitle = xTitle;

            LeftAxisTitle = leftAxisTitle;
            LeftAxisMin = leftMin;
            LeftAxisMax = leftMax;

            RightAxisTitle = rightAxisTitle;
            RightAxisMin = rightMin;
            RightAxisMax = rightMax;
            RightAxisVisibility = Visibility.Visible;
        }
    }
}
