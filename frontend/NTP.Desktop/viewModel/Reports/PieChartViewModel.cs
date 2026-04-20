using System.Collections.Generic;
using LiveCharts;
using LiveCharts.Wpf;
using NTP.Desktop.core;

namespace NTP.Desktop.viewModel.Reports
{
    public class PieChartViewModel : ObservableObject
    {
        private SeriesCollection _seriesValues = new();

        public SeriesCollection SeriesValues
        {
            get => _seriesValues;
            set { _seriesValues = value; OnPropertyChanged(nameof(SeriesValues)); }
        }

        public void SetData(IEnumerable<(string label, double value)> slices)
        {
            var collection = new SeriesCollection();
            foreach (var (label, value) in slices)
            {
                collection.Add(new PieSeries
                {
                    Title = label,
                    Values = new ChartValues<double> { value },
                    DataLabels = true
                });
            }
            SeriesValues = collection;
        }
    }
}
