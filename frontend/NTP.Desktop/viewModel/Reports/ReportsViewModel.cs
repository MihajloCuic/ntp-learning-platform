using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using NTP.Desktop.core;
using NTP.Desktop.model;
using NTP.Desktop.service.Reports;

namespace NTP.Desktop.viewModel.Reports
{
    public class ReportsViewModel : ObservableObject
    {
        private readonly IReportsService _reports;

        private CartesianChartViewModel _cartesianChart = new();
        private PieChartViewModel _pieChart = new();
        private string _chart1Description = string.Empty;
        private string _chart2Description = string.Empty;
        private Visibility _reportDetailsVisibility = Visibility.Collapsed;
        private Visibility _cartesianChartVisibility = Visibility.Collapsed;
        private Visibility _pieChartVisibility = Visibility.Collapsed;
        private bool _isLoading;
        private string _error = string.Empty;

        public CartesianChartViewModel CartesianChart
        {
            get => _cartesianChart;
            set { _cartesianChart = value; OnPropertyChanged(nameof(CartesianChart)); }
        }

        public PieChartViewModel PieChart
        {
            get => _pieChart;
            set { _pieChart = value; OnPropertyChanged(nameof(PieChart)); }
        }

        public string Chart1Description
        {
            get => _chart1Description;
            set { _chart1Description = value; OnPropertyChanged(nameof(Chart1Description)); }
        }

        public string Chart2Description
        {
            get => _chart2Description;
            set { _chart2Description = value; OnPropertyChanged(nameof(Chart2Description)); }
        }

        public Visibility ReportDetailsVisibility
        {
            get => _reportDetailsVisibility;
            set { _reportDetailsVisibility = value; OnPropertyChanged(nameof(ReportDetailsVisibility)); }
        }

        public Visibility CartesianChartVisibility
        {
            get => _cartesianChartVisibility;
            set { _cartesianChartVisibility = value; OnPropertyChanged(nameof(CartesianChartVisibility)); }
        }

        public Visibility PieChartVisibility
        {
            get => _pieChartVisibility;
            set { _pieChartVisibility = value; OnPropertyChanged(nameof(PieChartVisibility)); }
        }

        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(nameof(IsLoading)); }
        }

        public string Error
        {
            get => _error;
            set { _error = value; OnPropertyChanged(nameof(Error)); }
        }

        public RelayCommand<string> ChooseReportCommand { get; }

        public ReportsViewModel()
        {
            _reports = App.ServiceProvider.GetRequiredService<IReportsService>();
            ChooseReportCommand = new RelayCommand<string>(OnChooseReport, _ => !IsLoading);
        }

        private async void OnChooseReport(string reportKey)
        {
            if (string.IsNullOrEmpty(reportKey)) return;
            IsLoading = true;
            Error = string.Empty;
            try
            {
                switch (reportKey)
                {
                    case "CourseTypePopularity":
                        await LoadCourseTypePopularityAsync();
                        break;
                    case "CourseTypeCompletion":
                        await LoadCourseTypeCompletionAsync();
                        break;
                    case "ProfessorPerformance":
                        await LoadProfessorPerformanceAsync();
                        break;
                    case "DropoutByLevel":
                        await LoadDropoutByLevelAsync();
                        break;
                }
                ReportDetailsVisibility = Visibility.Visible;
            }
            catch (Exception ex)
            {
                Error = ex.Message;
            }
            finally
            {
                IsLoading = false;
            }
        }

        // ── R1 ──
        private async Task LoadCourseTypePopularityAsync()
        {
            var courses = await _reports.GetCourseTypeCourseCountsAsync();
            var exams = await _reports.GetCourseTypeExamCountsAsync();

            var examByType = exams.ToDictionary(e => e.CourseTypeId, e => e.Count);
            var labels = courses.Select(c => c.Name);
            var courseValues = courses.Select(c => (double)c.Count);
            var examValues = courses.Select(c => (double)(examByType.TryGetValue(c.CourseTypeId, out var v) ? v : 0));

            CartesianChart.SetData(
                labels,
                new[]
                {
                    ("Courses", (IEnumerable<double>)courseValues.ToArray()),
                    ("Exams", (IEnumerable<double>)examValues.ToArray())
                },
                "Course Type",
                "Count");

            PieChart.SetData(courses
                .Where(c => c.Count > 0)
                .Select(c => (c.Name, (double)c.Count)));

            Chart1Description = "Courses vs exams per course type";
            Chart2Description = "Share of courses by type";
            CartesianChartVisibility = Visibility.Visible;
            PieChartVisibility = Visibility.Visible;
        }

        // ── R2 ──
        private async Task LoadCourseTypeCompletionAsync()
        {
            var completions = await _reports.GetCourseTypeCompletionsAsync();
            var passes = await _reports.GetCourseTypeExamPassesAsync();

            var passByType = passes.ToDictionary(p => p.CourseTypeId, p => p.StudentCount);
            var labels = completions.Select(c => c.Name);
            var completionValues = completions.Select(c => (double)c.StudentCount);
            var passValues = completions.Select(c => (double)(passByType.TryGetValue(c.CourseTypeId, out var v) ? v : 0));

            CartesianChart.SetData(
                labels,
                new[]
                {
                    ("Course Completions", (IEnumerable<double>)completionValues.ToArray()),
                    ("Exam Passes", (IEnumerable<double>)passValues.ToArray())
                },
                "Course Type",
                "Students");

            PieChart.SetData(completions
                .Where(c => c.StudentCount > 0)
                .Select(c => (c.Name, (double)c.StudentCount)));

            Chart1Description = "Students who completed courses vs passed exams";
            Chart2Description = "Share of course completions by type";
            CartesianChartVisibility = Visibility.Visible;
            PieChartVisibility = Visibility.Visible;
        }

        // ── R3 ──
        private async Task LoadProfessorPerformanceAsync()
        {
            var grades = await _reports.GetProfessorAvgGradesAsync();
            var passRates = await _reports.GetProfessorExamPassRatesAsync();

            var passByProf = passRates.ToDictionary(p => p.ProfessorId, p => p);

            var withData = grades
                .Where(g => g.AvgGrade.HasValue
                         || (passByProf.TryGetValue(g.ProfessorId, out var pr) && pr.AvgPassRate.HasValue))
                .ToList();

            var labels = withData.Select(g => $"{g.FirstName} {g.LastName}");
            var gradeValues = withData.Select(g => g.AvgGrade ?? 0.0);
            var passValues = withData.Select(g =>
                passByProf.TryGetValue(g.ProfessorId, out var pr) && pr.AvgPassRate.HasValue
                    ? pr.AvgPassRate.Value * 100.0
                    : 0.0);

            CartesianChart.SetDualAxisData(
                labels,
                new[]
                {
                    ("Avg Grade", (IEnumerable<double>)gradeValues.ToArray(), 0),
                    ("Exam Pass Rate (%)", (IEnumerable<double>)passValues.ToArray(), 1)
                },
                "Professor",
                leftAxisTitle: "Avg Grade (1–10)",
                rightAxisTitle: "Pass Rate (%)",
                leftMin: 0, leftMax: 10,
                rightMin: 0, rightMax: 100);

            PieChart.SetData(withData
                .Where(g => g.AvgGrade.HasValue)
                .Select(g => ($"{g.FirstName} {g.LastName}", g.AvgGrade!.Value)));

            Chart1Description = "Avg grade (1–10, left axis) vs exam pass rate (%, right axis) per professor";
            Chart2Description = "Share of average course grade across professors";
            CartesianChartVisibility = Visibility.Visible;
            PieChartVisibility = Visibility.Visible;
        }

        // ── R4 ──
        private async Task LoadDropoutByLevelAsync()
        {
            var data = await _reports.GetDropoutByLevelAsync();

            var labels = data.Select(d => d.Level.ToString());
            var rateValues = data.Select(d => d.DropoutRate * 100.0);

            CartesianChart.SetData(
                labels,
                new[]
                {
                    ("Dropout Rate (%)", (IEnumerable<double>)rateValues.ToArray())
                },
                "Level",
                "Dropout Rate (%)");

            PieChart.SetData(data
                .Where(d => d.Dropouts > 0)
                .Select(d => (d.Level.ToString(), (double)d.Dropouts)));

            Chart1Description = "Dropout rate (%) by course difficulty";
            Chart2Description = "Share of total dropouts by level";
            CartesianChartVisibility = Visibility.Visible;
            PieChartVisibility = Visibility.Visible;
        }
    }
}
