using System.Collections.Generic;
using System.Threading.Tasks;
using NTP.Desktop.model.Reports;
using NTP.Desktop.service.Api;

namespace NTP.Desktop.repository.Reports
{
    public class ReportsRepository : IReportsRepository
    {
        private readonly ApiClient _api;

        public ReportsRepository(ApiClient api)
        {
            _api = api;
        }

        public Task<List<CourseTypeCount>> GetCourseTypeCourseCountsAsync() =>
            _api.GetAsync<List<CourseTypeCount>>("/api/courses/reports/course-type-counts");

        public Task<List<CourseTypeCount>> GetCourseTypeExamCountsAsync() =>
            _api.GetAsync<List<CourseTypeCount>>("/api/exams/reports/course-type-counts");

        public Task<List<CourseTypeStudentCount>> GetCourseTypeCompletionsAsync() =>
            _api.GetAsync<List<CourseTypeStudentCount>>("/api/courses/reports/course-type-completions");

        public Task<List<CourseTypeStudentCount>> GetCourseTypeExamPassesAsync() =>
            _api.GetAsync<List<CourseTypeStudentCount>>("/api/exams/reports/course-type-passes");

        public Task<List<ProfessorCourseGrade>> GetProfessorAvgGradesAsync() =>
            _api.GetAsync<List<ProfessorCourseGrade>>("/api/courses/reports/professor-avg-grades");

        public Task<List<ProfessorExamPassRate>> GetProfessorExamPassRatesAsync() =>
            _api.GetAsync<List<ProfessorExamPassRate>>("/api/exams/reports/professor-pass-rates");

        public Task<List<DropoutByLevel>> GetDropoutByLevelAsync() =>
            _api.GetAsync<List<DropoutByLevel>>("/api/courses/reports/dropout-by-level");
    }
}
