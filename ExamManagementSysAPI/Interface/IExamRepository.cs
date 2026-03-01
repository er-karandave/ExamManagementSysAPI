using ExamManagementSysAPI.Models;

namespace ExamManagementSysAPI.Interface
{
    public interface IExamRepository
    {
        Task<object> GetLookupDataAsync();
        Task<(IEnumerable<object> Results, int TotalCount)> GetSavedResultsAsync(int pageNumber, int pageSize);
        Task<(bool IsSuccess, string ErrorMessage)> DeleteExamRecordAsync(int masterId);
        Task<(bool IsSuccess, string ErrorMessage)> SubmitExamAsync(ExamSubmissionDto dto);
    }
}
