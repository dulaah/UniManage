using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniManage.Data;
using UniManage.Models;

namespace UniManage.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        
        public DashboardController(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }
                  
              
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var roles = await _userManager.GetRolesAsync(user);
            var role = roles.FirstOrDefault() ?? "Student";
                
            ViewBag.UserName = user.FullName;
            ViewBag.Role = role;
                        
            if (role == "Admin")
            {
                ViewBag.TotalUsers = await _userManager.Users.CountAsync();
                ViewBag.TotalCourses = await _context.Courses.CountAsync();
                ViewBag.TotalEnrollments = await _context.Enrollments.CountAsync();
                ViewBag.TotalStudents = (await _userManager.GetUsersInRoleAsync("Student")).Count;
                return View("AdminDashboard");
            }
            else if (role == "Lecturer")
            {
                var myCourses = await _context.Courses
                    .Where(c => c.LecturerId == user.Id)
                    .Include(c => c.Enrollments)
                    .ToListAsync();
                ViewBag.MyCourses = myCourses;
                ViewBag.TotalStudents = myCourses.Sum(c => c.Enrollments.Count);
                ViewBag.PendingGrades = await _context.Submissions
                    .Where(s => !s.IsGraded && s.Assignment.Course.LecturerId == user.Id)
                    .CountAsync();
                return View("LecturerDashboard");
            }
            else
            {
                var enrollments = await _context.Enrollments
                    .Where(e => e.StudentId == user.Id)
                    .Include(e => e.Course)
                    .ToListAsync();
                var upcomingDeadlines = await _context.Assignments
                    .Where(a => enrollments.Select(e => e.CourseId).Contains(a.CourseId)
                                && a.Deadline >= DateTime.Now)
                    .OrderBy(a => a.Deadline)
                    .Take(5)
                    .Include(a => a.Course)
                    .ToListAsync();
                ViewBag.Enrollments = enrollments;
                ViewBag.Deadlines = upcomingDeadlines;
                return View("StudentDashboard");
            }
        }
    }
}