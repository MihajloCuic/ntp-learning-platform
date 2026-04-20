using NTP.Desktop.core;
using System;

namespace NTP.Desktop.viewModel.Exams
{
    public class GradeExamsViewModel : ObservableObject
    {
        private int _examId;

        public Action SwitchToTeacherExamView { get; set; }

        public GradeExamsViewModel(int examId)
        {
            _examId = examId;
            // TODO: Load exam for grading
        }
    }
}
