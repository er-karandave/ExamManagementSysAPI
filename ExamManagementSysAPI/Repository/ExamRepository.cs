using Dapper;
using ExamManagementSysAPI.Interface;
using ExamManagementSysAPI.Models;
using Microsoft.Data.SqlClient;

namespace ExamManagementSysAPI.Repository
{
    public class ExamRepository: IExamRepository
    {
        private readonly string _connectionString;

        public ExamRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                                ?? throw new InvalidOperationException("Connection string not found.");
        }

        public async Task<object> GetLookupDataAsync()
        {
            using var connection = new SqlConnection(_connectionString);

            var students = await connection.QueryAsync("SELECT StudentID, StudentName FROM StudentMst WHERE IsSubmitted = 0");
            var subjects = await connection.QueryAsync("SELECT SubjectID, SubjectName FROM SubjectMst");

            return new { students, subjects };
        }

        public async Task<(IEnumerable<object> Results, int TotalCount)> GetSavedResultsAsync(int pageNumber, int pageSize)
        {
            using var connection = new SqlConnection(_connectionString);

            var offset = (pageNumber - 1) * pageSize;

            var sql = @"
                SELECT e.MasterID, s.StudentName, e.ExamYear, e.TotalMark, e.PassOrFail 
                FROM ExamMaster e 
                INNER JOIN StudentMst s ON e.StudentID = s.StudentID 
                ORDER BY e.CreateTime DESC
                OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
                
                SELECT COUNT(1) FROM ExamMaster;";

            using var multi = await connection.QueryMultipleAsync(sql, new { Offset = offset, PageSize = pageSize });

            var results = await multi.ReadAsync<object>();
            var totalCount = await multi.ReadFirstAsync<int>();

            return (results, totalCount);
        }

        public async Task<(bool IsSuccess, string ErrorMessage)> SubmitExamAsync(ExamSubmissionDto dto)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            var checkSql = "SELECT COUNT(1) FROM ExamMaster WHERE StudentID = @StudentID AND ExamYear = @ExamYear";
            var exists = await connection.ExecuteScalarAsync<int>(checkSql, new { dto.StudentID, dto.ExamYear });

            if (exists > 0)
            {
                return (false, "An exam record for this student in the specified year already exists.");
            }

            int totalMarks = dto.Subjects.Sum(s => s.Marks);
            string passOrFail = dto.Subjects.All(s => s.Marks >= 25) ? "PASS" : "FAIL";

            using var transaction = connection.BeginTransaction();
            try
            {
                var insertMasterSql = @"
                    INSERT INTO ExamMaster (StudentID, ExamYear, TotalMark, PassOrFail, CreateTime)
                    OUTPUT INSERTED.MasterID
                    VALUES (@StudentID, @ExamYear, @TotalMark, @PassOrFail, GETDATE());";

                var masterId = await connection.ExecuteScalarAsync<int>(insertMasterSql, new
                {
                    dto.StudentID,
                    dto.ExamYear,
                    TotalMark = totalMarks,
                    PassOrFail = passOrFail
                }, transaction);

                var insertDtlsSql = @"
                    INSERT INTO ExamDtls (MasterID, SubjectID, Marks)
                    VALUES (@MasterID, @SubjectID, @Marks);";

                var detailsData = dto.Subjects.Select(s => new {
                    MasterID = masterId,
                    s.SubjectID,
                    s.Marks
                });

                await connection.ExecuteAsync(insertDtlsSql, detailsData, transaction);

                var updateStudentSql = "UPDATE StudentMst SET IsSubmitted = 1 WHERE StudentID = @StudentID";
                await connection.ExecuteAsync(updateStudentSql, new { dto.StudentID }, transaction);

                transaction.Commit();
                return (true, string.Empty);
            }
            catch (Exception)
            {
                transaction.Rollback();
                return (false, "An error occurred while saving to the database.");
            }
        }
        public async Task<(bool IsSuccess, string ErrorMessage)> DeleteExamRecordAsync(int masterId)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            using var transaction = connection.BeginTransaction();
            try
            {
                var studentId = await connection.ExecuteScalarAsync<int>(
                    "SELECT StudentID FROM ExamMaster WHERE MasterID = @MasterID",
                    new { MasterID = masterId }, transaction);

                if (studentId == 0) return (false, "Exam record not found.");

                await connection.ExecuteAsync("DELETE FROM ExamDtls WHERE MasterID = @MasterID", new { MasterID = masterId }, transaction);

                await connection.ExecuteAsync("DELETE FROM ExamMaster WHERE MasterID = @MasterID", new { MasterID = masterId }, transaction);

                await connection.ExecuteAsync("UPDATE StudentMst SET IsSubmitted = 0 WHERE StudentID = @StudentID", new { StudentID = studentId }, transaction);

                transaction.Commit();
                return (true, string.Empty);
            }
            catch (Exception)
            {
                transaction.Rollback();
                return (false, "An error occurred while deleting the record.");
            }
        }
    }
}
