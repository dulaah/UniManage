using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniManage.Data;
using UniManage.Models;

namespace UniManage.Controllers
{
    [Authorize(Roles = "Admin,Lecturer")]
    public class ReportController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ReportController(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            var roles = await _userManager.GetRolesAsync(user!);
            var isAdmin = roles.Contains("Admin");

            // Course popularity
            var courses = isAdmin
                ? await _context.Courses
                    .Include(c => c.Enrollments)
                    .Include(c => c.Lecturer)
                    .ToListAsync()
                : await _context.Courses
                    .Where(c => c.LecturerId == user!.Id)
                    .Include(c => c.Enrollments)
                    .Include(c => c.Lecturer)
                    .ToListAsync();

            // Student performance
            var submissions = isAdmin
                ? await _context.Submissions
                    .Where(s => s.IsGraded)
                    .Include(s => s.Student)
                    .Include(s => s.Assignment).ThenInclude(a => a!.Course)
                    .ToListAsync()
                : await _context.Submissions
                    .Where(s => s.IsGraded && s.Assignment.Course.LecturerId == user!.Id)
                    .Include(s => s.Student)
                    .Include(s => s.Assignment).ThenInclude(a => a!.Course)
                    .ToListAsync();

            // Summary stats
            var totalStudents = (await _userManager.GetUsersInRoleAsync("Student")).Count;
            var totalCourses = courses.Count;
            var totalSubmissions = submissions.Count;
            var avgGrade = submissions.Any()
                ? Math.Round(submissions.Average(s => s.Grade ?? 0), 1)
                : 0;

            // Top performing students
            var studentPerformance = submissions
                .GroupBy(s => s.StudentId)
                .Select(g => new
                {
                    StudentName = g.First().Student?.FullName,
                    Email = g.First().Student?.Email,
                    AvgGrade = Math.Round(g.Average(s => s.Grade ?? 0), 1),
                    Submissions = g.Count()
                })
                .OrderByDescending(s => s.AvgGrade)
                .Take(10)
                .ToList();

            // Course enrollment stats
            var courseStats = courses.Select(c => new
            {
                Title = c.Title,
                Code = c.Code,
                Lecturer = c.Lecturer?.FullName,
                Enrolled = c.Enrollments.Count,
                Max = c.MaxEnrollment,
                Percentage = c.MaxEnrollment > 0
                    ? (int)Math.Round((double)c.Enrollments.Count / c.MaxEnrollment * 100)
                    : 0
            }).OrderByDescending(c => c.Enrolled).ToList();

            ViewBag.IsAdmin = isAdmin;
            ViewBag.TotalStudents = totalStudents;
            ViewBag.TotalCourses = totalCourses;
            ViewBag.TotalSubmissions = totalSubmissions;
            ViewBag.AvgGrade = avgGrade;
            ViewBag.StudentPerformance = studentPerformance;
            ViewBag.CourseStats = courseStats;

            return View();
        }
        [Authorize(Roles = "Lecturer")]
        public async Task<IActionResult> LecturerReport()
        {
            var user = await _userManager.GetUserAsync(User);

            // Get all courses for this lecturer
            var courses = await _context.Courses
                .Where(c => c.LecturerId == user!.Id)
                .Include(c => c.Enrollments).ThenInclude(e => e.Student)
                .Include(c => c.Assignments).ThenInclude(a => a.Submissions)
                    .ThenInclude(s => s.Student)
                .ToListAsync();

            // Build report data
            var reportData = new List<object>();

            foreach (var course in courses)
            {
                var courseReport = new
                {
                    CourseId = course.Id,
                    CourseTitle = course.Title,
                    CourseCode = course.Code,
                    TotalEnrolled = course.Enrollments.Count,
                    MaxEnrollment = course.MaxEnrollment,

                    Assignments = course.Assignments.Select(a =>
                    {
                        var gradedSubmissions = a.Submissions.Where(s => s.IsGraded).ToList();
                        var allSubmissions = a.Submissions.ToList();
                        var enrolledCount = course.Enrollments.Count;

                        return new
                        {
                            AssignmentId = a.Id,
                            Title = a.Title,
                            Deadline = a.Deadline,
                            MaxMarks = a.MaxMarks,
                            TotalEnrolled = enrolledCount,
                            TotalSubmitted = allSubmissions.Count,
                            TotalGraded = gradedSubmissions.Count,
                            NotSubmitted = enrolledCount - allSubmissions.Count,
                            AverageGrade = gradedSubmissions.Any()
                                ? Math.Round(gradedSubmissions.Average(s => s.Grade ?? 0), 1)
                                : 0,
                            HighestGrade = gradedSubmissions.Any()
                                ? gradedSubmissions.Max(s => s.Grade ?? 0)
                                : 0,
                            LowestGrade = gradedSubmissions.Any()
                                ? gradedSubmissions.Min(s => s.Grade ?? 0)
                                : 0,
                            PassRate = gradedSubmissions.Any()
                                ? Math.Round(
                                    (double)gradedSubmissions.Count(s => (s.Grade ?? 0) >= a.MaxMarks * 0.4)
                                    / gradedSubmissions.Count * 100, 1)
                                : 0,
                            StudentGrades = course.Enrollments.Select(e => new
                            {
                                StudentName = e.Student?.FullName,
                                StudentEmail = e.Student?.Email,
                                Submission = a.Submissions
                                    .FirstOrDefault(s => s.StudentId == e.StudentId),
                            }).ToList()
                        };
                    }).ToList()
                };
                reportData.Add(courseReport);
            }

            ViewBag.ReportData = reportData;
            ViewBag.LecturerName = user!.FullName;
            ViewBag.GeneratedAt = DateTime.Now.ToString("dd MMMM yyyy, HH:mm");
            return View();
        }
    }
}