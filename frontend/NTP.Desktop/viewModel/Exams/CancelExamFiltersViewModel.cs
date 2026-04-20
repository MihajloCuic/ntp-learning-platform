using NTP.Desktop.core;

namespace NTP.Desktop.viewModel.Exams
{
    public class CancelExamFiltersViewModel : ObservableObject
    {
        public ExamFilterViewModel ExamFilterVM { get; }

        public CancelExamFiltersViewModel(ExamFilterViewModel examFilterViewModel)
        {
            ExamFilterVM = examFilterViewModel;
        }
    }
}
