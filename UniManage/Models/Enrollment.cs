namespace UniManage.Models
{
    public class Enrollment
    {
        public int Id { get; set; }
        public string StudentId { get; set; } = string.Empty;
        public int CourseId { get; set; }
        public DateTime EnrolledAt { get; set; } = DateTime.Now;
        public string Status { get; set; } = "Active";

        public ApplicationUser? Student { get; set; }
        public Course? Course { get; set; }
    }
}