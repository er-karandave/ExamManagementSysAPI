using System.ComponentModel.DataAnnotations;

namespace ExamManagementSysAPI.Models
{
    public class ExamSubmissionDto
    {
        [Required]
        public int StudentID { get; set; }

        [Required]
        [Range(2000, 2100, ErrorMessage = "Please enter a valid Exam Year.")]
        public int ExamYear { get; set; }

        [Required]
        [MinLength(1, ErrorMessage = "At least one subject is required.")]
        public List<SubjectMarkDto> Subjects { get; set; } = new();
    }

    public class SubjectMarkDto
    {
        [Required]
        public int SubjectID { get; set; }

        [Required]
        [Range(0, 100, ErrorMessage = "Marks must be between 0 and 100.")]
        public int Marks { get; set; }
    }
}
