using NTP.Desktop.core;
using NTP.Desktop.model;
using NTP.Desktop.model.Users;
using NTP.Desktop.service.Api;
using NTP.Desktop.service.Users;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace NTP.Desktop.viewModel.Users
{
    public class ActiveTeachersViewModel : ObservableObject
    {
        private readonly IUserService _userService;

        private ObservableCollection<User> _teachers;
        private List<User> _allTeachers;
        private List<User> _filteredTeachers;
        private object _currentView;
        private int _pageNumber = 1;
        private const int PageSize = 8;

        // Current filter/sort state
        private string _filterName;
        private SkillLevel _filterSkillLevel;
        private int _filterGrade = -1;
        private string _sortName = "None";
        private string _sortGrade = "None";

        public object CurrentView
        {
            get => _currentView;
            set { _currentView = value; OnPropertyChanged(); }
        }
        public ObservableCollection<User> Teachers
        {
            get => _teachers;
            set { _teachers = value; OnPropertyChanged(); }
        }
        public int PageNumber
        {
            get => _pageNumber;
            set { _pageNumber = value; OnPropertyChanged(); }
        }

        public TeacherFiltersViewModel Filters { get; }
        public CancelTeacherFiltersViewModel CancelFilters { get; }
        public SortingTeachersViewModel Sorting { get; }

        public Action<string> OpenEditWindowAction { get; set; }
        public Action OpenCreateTeacherView { get; set; }

        public RelayCommand<object> AddTeacherCommand { get; set; }
        public RelayCommand<string> EditCommand { get; set; }
        public RelayCommand<object> PreviousPageCommand { get; set; }
        public RelayCommand<object> NextPageCommand { get; set; }

        public ActiveTeachersViewModel()
        {
            _userService = App.ServiceProvider.GetService<IUserService>();
            _teachers = new ObservableCollection<User>();
            _allTeachers = new List<User>();
            _filteredTeachers = new List<User>();

            Filters = new TeacherFiltersViewModel(this);
            CancelFilters = new CancelTeacherFiltersViewModel(Filters);
            Sorting = new SortingTeachersViewModel(this);

            AddTeacherCommand = new RelayCommand<object>(AddTeacher, _ => true);
            EditCommand = new RelayCommand<string>(EditTeacher, _ => true);
            PreviousPageCommand = new RelayCommand<object>(PreviousPage, CanPreviousPage);
            NextPageCommand = new RelayCommand<object>(NextPage, CanNextPage);

            LoadTeachers();
        }

        private async void LoadTeachers()
        {
            try
            {
                _allTeachers = await _userService.GetAllUsersAsync(UserRole.Professor);
                _filteredTeachers = new List<User>(_allTeachers);
                ApplyFiltersAndSort();
            }
            catch (ApiException)
            {
                _allTeachers = new List<User>();
                _filteredTeachers = new List<User>();
            }
        }

        private void UpdatePage()
        {
            var paged = _filteredTeachers
                .Skip((PageNumber - 1) * PageSize)
                .Take(PageSize)
                .ToList();
            Teachers = new ObservableCollection<User>(paged);
        }

        private void AddTeacher(object? parameter)
        {
            OpenCreateTeacherView?.Invoke();
        }

        private void EditTeacher(string teacherId)
        {
            OpenEditWindowAction?.Invoke(teacherId);
        }

        private bool CanPreviousPage(object? parameter) => PageNumber > 1;
        private void PreviousPage(object? parameter)
        {
            if (PageNumber > 1)
            {
                PageNumber--;
                UpdatePage();
            }
        }

        private bool CanNextPage(object? parameter) => PageNumber * PageSize < (_filteredTeachers?.Count ?? 0);
        private void NextPage(object? parameter)
        {
            if (PageNumber * PageSize < _filteredTeachers.Count)
            {
                PageNumber++;
                UpdatePage();
            }
        }

        public void FilterTeachers(string name, SkillLevel skillLevel, int grade)
        {
            _filterName = name;
            _filterSkillLevel = skillLevel;
            _filterGrade = grade;
            ApplyFiltersAndSort();
        }

        public void SortTeachers(string nameSorting, string gradeSorting)
        {
            _sortName = nameSorting;
            _sortGrade = gradeSorting;
            ApplyFiltersAndSort();
        }

        private void ApplyFiltersAndSort()
        {
            IEnumerable<User> result = _allTeachers;

            // Filter by skill name + level
            if (!string.IsNullOrWhiteSpace(_filterName))
            {
                var skillName = _filterName.ToLower();
                result = result.Where(u =>
                    u.Skills.Any(s =>
                        s.Name.ToLower().Contains(skillName) && s.Level == _filterSkillLevel));
            }

            // Filter by grade (> selected value)
            if (_filterGrade >= 0)
            {
                result = result.Where(u => u.Grade.HasValue && u.Grade.Value > _filterGrade);
            }

            // Apply sorting — first by name, then by grade (multi-level sort)
            IOrderedEnumerable<User> ordered = null;

            if (_sortName == "Ascending")
                ordered = result.OrderBy(u => u.LastName).ThenBy(u => u.FirstName);
            else if (_sortName == "Descending")
                ordered = result.OrderByDescending(u => u.LastName).ThenByDescending(u => u.FirstName);

            if (_sortGrade == "Ascending")
                ordered = ordered != null
                    ? ordered.ThenBy(u => u.Grade ?? int.MaxValue)
                    : result.OrderBy(u => u.Grade ?? int.MaxValue);
            else if (_sortGrade == "Descending")
                ordered = ordered != null
                    ? ordered.ThenByDescending(u => u.Grade ?? int.MinValue)
                    : result.OrderByDescending(u => u.Grade ?? int.MinValue);

            _filteredTeachers = (ordered != null ? ordered.ToList() : result.ToList());

            PageNumber = 1;
            UpdatePage();
        }
    }
}
