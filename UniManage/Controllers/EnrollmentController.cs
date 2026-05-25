using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniManage.Data;
using UniManage.Models;

namespace UniManage.Controllers
{
    [Authorize]
    public class EnrollmentController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public EnrollmentController(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Enrollment/Browse
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Browse(string? search)
        {
            var user = await _userManager.GetUserAsync(User);

            var enrolledIds = await _context.Enrollments
                .Where(e => e.StudentId == user!.Id)
                .Select(e => e.CourseId)
                .ToListAsync();

            var query = _context.Courses
                .Include(c => c.Lecturer)
                .Include(c => c.Enrollments)
                .Where(c => c.IsActive);

            if (!string.IsNullOrEmpty(search))
                query = query.Where(c => c.Title.Contains(search) || c.Code.Contains(search));

            var courses = await query.ToListAsync();

            ViewBag.EnrolledIds = enrolledIds;
            ViewBag.Search = search;
            return View(courses);
        }

        // POST: Enrollment/Enroll
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Enroll(int courseId)
        {
            var user = await _userManager.GetUserAsync(User);
            var course = await _context.Courses
                .Include(c => c.Enrollments)
                .FirstOrDefaultAsync(c => c.Id == courseId);

            if (course == null)
            {
                TempData["Error"] = "Course not found.";
                return RedirectToAction(nameof(Browse));
            }

            // Check already enrolled
            var alreadyEnrolled = await _context.Enrollments
                .AnyAsync(e => e.StudentId == user!.Id && e.CourseId == courseId);
            if (alreadyEnrolled)
            {
                TempData["Error"] = "You are already enrolled in this course.";
                return RedirectToAction(nameof(Browse));
            }

            // Check enrollment limit
            if (course.Enrollments.Count >= course.MaxEnrollment)
            {
                TempData["Error"] = "This course is full. Enrollment limit reached.";
                return RedirectToAction(nameof(Browse));
            }

            // Check prerequisite
            if (!string.IsNullOrEmpty(course.Prerequisite))
            {
                var hasPrereq = await _context.Enrollments
                    .Include(e => e.Course)
                    .AnyAsync(e => e.StudentId == user!.Id &&
                                   e.Course!.Code == course.Prerequisite &&
                                   e.Status == "Completed");
                if (!hasPrereq)
                {
                    TempData["Error"] = $"You must complete {course.Prerequisite} before enrolling in this course.";
                    return RedirectToAction(nameof(Browse));
                }
            }

            var enrollment = new Enrollment
            {
                StudentId = user!.Id,
                CourseId = courseId,
                Status = "Active"
            };

            _context.Enrollments.Add(enrollment);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Successfully enrolled in {course.Title}!";
            return RedirectToAction(nameof(MyEnrollments));
        }

        // GET: Enrollment/MyEnrollments
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> MyEnrollments()
        {
            var user = await _userManager.GetUserAsync(User);

            var enrollments = await _context.Enrollments
                .Where(e => e.StudentId == user!.Id)
                .Include(e => e.Course).ThenInclude(c => c!.Lecturer)
                .Include(e => e.Course).ThenInclude(c => c!.Assignments)
                .OrderByDescending(e => e.EnrolledAt)
                .ToListAsync();

            return View(enrollments);
        }

        // POST: Enrollment/Drop
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Drop(int enrollmentId)
        {
            var user = await _userManager.GetUserAsync(User);
            var enrollment = await _context.Enrollments
                .FirstOrDefaultAsync(e => e.Id == enrollmentId && e.StudentId == user!.Id);

            if (enrollment != null)
            {
                _context.Enrollments.Remove(enrollment);
                await _context.SaveChangesAsync();
                TempData["Success"] = "You have dropped the course.";
            }
            return RedirectToAction(nameof(MyEnrollments));
        }

        // GET: Enrollment/Index (Admin view)
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Index()
        {
            var enrollments = await _context.Enrollments
                .Include(e => e.Student)
                .Include(e => e.Course)
                .OrderByDescending(e => e.EnrolledAt)
                .ToListAsync();
            return View(enrollments);
        }
    }
}