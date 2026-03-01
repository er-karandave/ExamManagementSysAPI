using ExamManagementSysAPI.Interface;
using ExamManagementSysAPI.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ExamManagementSysAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ExamController : ControllerBase
    {
        private readonly IExamRepository _repository;

        public ExamController(IExamRepository repository)
        {
            _repository = repository;
        }

        [HttpGet("lookup-data")]
        public async Task<IActionResult> GetLookupData()
        {
            var data = await _repository.GetLookupDataAsync();
            return Ok(data);
        }

        [HttpGet("results")]
        public async Task<IActionResult> GetSavedResults([FromQuery] int page = 1, [FromQuery] int pageSize = 5)
        {
            var (results, totalCount) = await _repository.GetSavedResultsAsync(page, pageSize);
            return Ok(new { results, totalCount });
        }

        [HttpPost("submit")]
        public async Task<IActionResult> SubmitExam([FromBody] ExamSubmissionDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _repository.SubmitExamAsync(dto);

            if (!result.IsSuccess)
            {
                return BadRequest(new { message = result.ErrorMessage });
            }

            return Ok(new { message = "Exam details saved successfully!" });
        }

        [HttpDelete("{masterId}")]
        public async Task<IActionResult> DeleteExam(int masterId)
        {
            var result = await _repository.DeleteExamRecordAsync(masterId);
            if (!result.IsSuccess) return BadRequest(new { message = result.ErrorMessage });

            return Ok(new { message = "Exam record deleted successfully!" });
        }
    }
}
