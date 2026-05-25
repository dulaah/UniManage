namespace UniManage.Models
{
    public class Assignment
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime Deadline { get; set; }
        public int MaxMarks { get; set; } = 100;
        public int CourseId { get; set; }

        // NEW - Assignment brief file
        public string? BriefFilePath { get; set; }
        public string? BriefFileName { get; set; }

        public Course? Course { get; set; }
        public ICollection<Submission> Submissions { get; set; } = new List<Submission>();
    }
}