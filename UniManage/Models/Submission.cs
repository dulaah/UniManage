namespace UniManage.Models
{
    public class Submission
    {
        public int Id { get; set; }
        public string StudentId { get; set; } = string.Empty;
        public int AssignmentId { get; set; }
        public string FilePath { get; set; } = string.Empty;
        public string OriginalFileName { get; set; } = string.Empty;
        public DateTime SubmittedAt { get; set; } = DateTime.Now;
        public int? Grade { get; set; }
        public string? Feedback { get; set; }
        public bool IsGraded { get; set; } = false;

        public ApplicationUser? Student { get; set; }
        public Assignment? Assignment { get; set; }
    }
}