using NTP.Desktop.core;
using NTP.Desktop.model;
using System.Windows;

namespace NTP.Desktop.viewModel.Users
{
    public class TeacherFiltersViewModel : ObservableObject
    {
        private ActiveTeachersViewModel activeTeachersViewModel;

        private string _name;
        private Array _levels;
        private SkillLevel _skillLevel;
        private int _grade;

        private Visibility _skillVisibility = Visibility.Collapsed;
        private Visibility _gradeVisibility = Visibility.Collapsed;

        public string Name 
        { 
            get { return _name; }
            set 
            { 
                _name = value; 
                OnPropertyChanged();
            }
        }
        public Array Levels 
        { 
            get { return _levels; }
            set
            {
                 _levels = value; 
                OnPropertyChanged();
            }
        }
        public SkillLevel SkillLevel 
        { 
            get { return _skillLevel; }
            set
            {
                _skillLevel = value; 
                OnPropertyChanged();
            }
        }
        public int Grade 
        { 
            get { return _grade; }
            set
            {
                _grade = value; 
                OnPropertyChanged();
            }
        }

        public Visibility SkillVisibility 
            { 
                get { return _skillVisibility; }
                set
                {
                    _skillVisibility = value; 
                    OnPropertyChanged();
                }
        }
        public Visibility GradeVisibility
        {
            get { return _gradeVisibility; }
            set
            {
                _gradeVisibility = value;
                OnPropertyChanged();
            }
        }

        public RelayCommand<object> FilterCommand { get; set; }
        public RelayCommand<string> CancelFilterCommand { get; set; }

        public TeacherFiltersViewModel(ActiveTeachersViewModel _activeTeachersViewModel) 
        { 
            activeTeachersViewModel = _activeTeachersViewModel;
            Levels = Enum.GetValues(typeof(SkillLevel));
            Grade = -1;

            FilterCommand = new RelayCommand<object>(SetFilter, CanSetFilter);
            CancelFilterCommand = new RelayCommand<string>(CancelFilter, CanCancelFilter);
        }

        private bool CanSetFilter(object? parameter) { return true; }
        private void SetFilter(object? parameter) 
        {
            if (!string.IsNullOrEmpty(Name) && !string.IsNullOrEmpty(SkillLevel.ToString()))
            {
                SkillVisibility = Visibility.Visible;
            }
            if (Grade != -1)
            {
                GradeVisibility = Visibility.Visible;
            }

            if (activeTeachersViewModel != null)
            { 
                activeTeachersViewModel.FilterTeachers(Name, SkillLevel, Grade);
            }
        }

        private bool CanCancelFilter(string? filterType) { return true; }
        private void CancelFilter(string? filterType)
        {
            switch (filterType)
            {
                case "Skill":
                    Name = string.Empty;
                    SkillVisibility = Visibility.Collapsed;
                    break;
                case "Grade":
                    Grade = -1;
                    GradeVisibility = Visibility.Collapsed;
                    break;
            }

            SetFilter(null);
        }
    }
}
