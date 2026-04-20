using System.Collections.Generic;
using System.Threading.Tasks;
using NTP.Desktop.model.Reports;

namespace NTP.Desktop.repository.Reports
{
    public interface IReportsRepository
    {
        Task<List<CourseTypeCount>> GetCourseTypeCourseCountsAsync();
        Task<List<CourseTypeCount>> GetCourseTypeExamCountsAsync();
        Task<List<CourseTypeStudentCount>> GetCourseTypeCompletionsAsync();
        Task<List<CourseTypeStudentCount>> GetCourseTypeExamPassesAsync();
        Task<List<ProfessorCourseGrade>> GetProfessorAvgGradesAsync();
        Task<List<ProfessorExamPassRate>> GetProfessorExamPassRatesAsync();
        Task<List<DropoutByLevel>> GetDropoutByLevelAsync();
    }
}
