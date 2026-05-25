namespace UniManage.Models
{
    public class Course
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public int Credits { get; set; }
        public int MaxEnrollment { get; set; } = 30;
        public string? Prerequisite { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public string LecturerId { get; set; } = string.Empty;

        public ApplicationUser? Lecturer { get; set; }
        public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
        public ICollection<Assignment> Assignments { get; set; } = new List<Assignment>();
        public ICollection<CourseMaterial> Materials { get; set; } = new List<CourseMaterial>();
    }
}