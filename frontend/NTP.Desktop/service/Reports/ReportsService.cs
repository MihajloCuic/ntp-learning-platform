using System.Collections.Generic;
using System.Threading.Tasks;
using NTP.Desktop.model.Reports;
using NTP.Desktop.repository.Reports;

namespace NTP.Desktop.service.Reports
{
    public class ReportsService : IReportsService
    {
        private readonly IReportsRepository _repo;

        public ReportsService(IReportsRepository repo)
        {
            _repo = repo;
        }

        public Task<List<CourseTypeCount>> GetCourseTypeCourseCountsAsync() =>
            _repo.GetCourseTypeCourseCountsAsync();

        public Task<List<CourseTypeCount>> GetCourseTypeExamCountsAsync() =>
            _repo.GetCourseTypeExamCountsAsync();

        public Task<List<CourseTypeStudentCount>> GetCourseTypeCompletionsAsync() =>
            _repo.GetCourseTypeCompletionsAsync();

        public Task<List<CourseTypeStudentCount>> GetCourseTypeExamPassesAsync() =>
            _repo.GetCourseTypeExamPassesAsync();

        public Task<List<ProfessorCourseGrade>> GetProfessorAvgGradesAsync() =>
            _repo.GetProfessorAvgGradesAsync();

        public Task<List<ProfessorExamPassRate>> GetProfessorExamPassRatesAsync() =>
            _repo.GetProfessorExamPassRatesAsync();

        public Task<List<DropoutByLevel>> GetDropoutByLevelAsync() =>
            _repo.GetDropoutByLevelAsync();
    }
}
