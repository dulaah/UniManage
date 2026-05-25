using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using UniManage.Data;
using UniManage.Models;

namespace UniManage.Controllers
{
    [Authorize]
    public class AssignmentController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AssignmentController(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Assignment/Index (Lecturer)
        [Authorize(Roles = "Lecturer")]
        public async Task<IActionResult> Index(int? courseId)
        {
            var user = await _userManager.GetUserAsync(User);

            var myCourses = await _context.Courses
                .Where(c => c.LecturerId == user!.Id)
                .ToListAsync();

            ViewBag.Courses = new SelectList(myCourses, "Id", "Title", courseId);
            ViewBag.SelectedCourseId = courseId;

            var query = _context.Assignments
                .Include(a => a.Course)
                .Include(a => a.Submissions)
                .Where(a => a.Course!.LecturerId == user!.Id);

            if (courseId.HasValue)
                query = query.Where(a => a.CourseId == courseId);

            var assignments = await query.OrderByDescending(a => a.Deadline).ToListAsync();
            return View(assignments);
        }

        // GET: Assignment/MyAssignments (Student)
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> MyAssignments()
        {
            var user = await _userManager.GetUserAsync(User);

            var enrolledCourseIds = await _context.Enrollments
                .Where(e => e.StudentId == user!.Id)
                .Select(e => e.CourseId)
                .ToListAsync();

            var assignments = await _context.Assignments
                .Where(a => enrolledCourseIds.Contains(a.CourseId))
                .Include(a => a.Course)
                .Include(a => a.Submissions.Where(s => s.StudentId == user!.Id))
                .OrderBy(a => a.Deadline)
                .ToListAsync();

            ViewBag.StudentId = user!.Id;
            return View(assignments);
        }

        // GET: Assignment/Create
        [Authorize(Roles = "Lecturer")]
        public async Task<IActionResult> Create(int? courseId)
        {
            var user = await _userManager.GetUserAsync(User);
            var myCourses = await _context.Courses
                .Where(c => c.LecturerId == user!.Id)
                .ToListAsync();

            ViewBag.Courses = new SelectList(myCourses, "Id", "Title", courseId);
            return View();
        }

        // POST: Assignment/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Lecturer")]
        public async Task<IActionResult> Create(Assignment model, IFormFile? briefFile)
        {
            if (ModelState.IsValid)
            {
                // Upload brief file if provided
                if (briefFile != null && briefFile.Length > 0)
                {
                    var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                    Directory.CreateDirectory(uploadsDir);
                    var fileName = Guid.NewGuid() + Path.GetExtension(briefFile.FileName);
                    var filePath = Path.Combine(uploadsDir, fileName);

                    using var stream = new FileStream(filePath, FileMode.Create);
                    await briefFile.CopyToAsync(stream);

                    model.BriefFilePath = "/uploads/" + fileName;
                    model.BriefFileName = briefFile.FileName;
                }

                _context.Assignments.Add(model);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Assignment created successfully!";
                return RedirectToAction(nameof(Index));
            }

            var user = await _userManager.GetUserAsync(User);
            var myCourses = await _context.Courses
                .Where(c => c.LecturerId == user!.Id).ToListAsync();
            ViewBag.Courses = new SelectList(myCourses, "Id", "Title", model.CourseId);
            return View(model);
        }

        // GET: Assignment/Details/5
        [Authorize(Roles = "Lecturer")]
        public async Task<IActionResult> Details(int id)
        {
            var assignment = await _context.Assignments
                .Include(a => a.Course)
                .Include(a => a.Submissions).ThenInclude(s => s.Student)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (assignment == null) return NotFound();
            return View(assignment);
        }

        // GET: Assignment/Submit/5 (Student)
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Submit(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            var assignment = await _context.Assignments
                .Include(a => a.Course)
                .Include(a => a.Submissions.Where(s => s.StudentId == user!.Id))
                .FirstOrDefaultAsync(a => a.Id == id);

            if (assignment == null) return NotFound();

            if (assignment.Submissions.Any())
            {
                TempData["Error"] = "You have already submitted this assignment.";
                return RedirectToAction(nameof(MyAssignments));
            }

            return View(assignment);
        }

        // POST: Assignment/Submit
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Submit(int assignmentId, IFormFile file)
        {
            var user = await _userManager.GetUserAsync(User);

            if (file == null || file.Length == 0)
            {
                TempData["Error"] = "Please select a file to submit.";
                return RedirectToAction("Submit", new { id = assignmentId });
            }

            var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            Directory.CreateDirectory(uploadsDir);
            var fileName = Guid.NewGuid() + Path.GetExtension(file.FileName);
            var filePath = Path.Combine(uploadsDir, fileName);

            using var stream = new FileStream(filePath, FileMode.Create);
            await file.CopyToAsync(stream);

            var submission = new Submission
            {
                StudentId = user!.Id,
                AssignmentId = assignmentId,
                FilePath = "/uploads/" + fileName,
                OriginalFileName = file.FileName
            };

            _context.Submissions.Add(submission);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Assignment submitted successfully!";
            return RedirectToAction(nameof(MyAssignments));
        }

        // GET: Assignment/Grade/5 (Lecturer grades a submission)
        [Authorize(Roles = "Lecturer")]
        public async Task<IActionResult> Grade(int submissionId)
        {
            var submission = await _context.Submissions
                .Include(s => s.Student)
                .Include(s => s.Assignment).ThenInclude(a => a!.Course)
                .FirstOrDefaultAsync(s => s.Id == submissionId);

            if (submission == null) return NotFound();
            return View(submission);
        }

        // POST: Assignment/Grade
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Lecturer")]
        public async Task<IActionResult> Grade(int submissionId, int gradeValue, string feedback)
        {
            var submission = await _context.Submissions.FindAsync(submissionId);
            if (submission == null) return NotFound();

            submission.Grade = gradeValue;
            submission.Feedback = feedback;
            submission.IsGraded = true;

            await _context.SaveChangesAsync();
            TempData["Success"] = "Grade saved successfully!";
            return RedirectToAction("Details", new { id = submission.AssignmentId });
        }
        // GET: Assignment/Delete/5
        [Authorize(Roles = "Lecturer")]
        public async Task<IActionResult> Delete(int id)
        {
            var assignment = await _context.Assignments
                .Include(a => a.Course)
                .FirstOrDefaultAsync(a => a.Id == id);
            if (assignment == null) return NotFound();
            _context.Assignments.Remove(assignment);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Assignment deleted.";
            return RedirectToAction(nameof(Index));
        }
    }
}