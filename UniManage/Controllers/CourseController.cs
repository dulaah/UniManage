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
    public class CourseController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CourseController(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Course/Index
        [Authorize(Roles = "Admin,Lecturer")]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            var roles = await _userManager.GetRolesAsync(user!);

            List<Course> courses;
            if (roles.Contains("Admin"))
            {
                courses = await _context.Courses
                    .Include(c => c.Lecturer)
                    .Include(c => c.Enrollments)
                    .ToListAsync();
            }
            else
            {
                courses = await _context.Courses
                    .Where(c => c.LecturerId == user!.Id)
                    .Include(c => c.Lecturer)
                    .Include(c => c.Enrollments)
                    .ToListAsync();
            }

            ViewBag.IsAdmin = roles.Contains("Admin");
            return View(courses);
        }

        // GET: Course/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var course = await _context.Courses
                .Include(c => c.Lecturer)
                .Include(c => c.Enrollments).ThenInclude(e => e.Student)
                .Include(c => c.Assignments)
                .Include(c => c.Materials)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (course == null) return NotFound();
            return View(course);
        }

        // GET: Course/Create
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            var lecturers = await _userManager.GetUsersInRoleAsync("Lecturer");
            ViewBag.Lecturers = new SelectList(lecturers, "Id", "FullName");
            return View();
        }

        // POST: Course/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(Course model)
        {
            if (ModelState.IsValid)
            {
                _context.Courses.Add(model);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Course created successfully!";
                return RedirectToAction(nameof(Index));
            }
            var lecturers = await _userManager.GetUsersInRoleAsync("Lecturer");
            ViewBag.Lecturers = new SelectList(lecturers, "Id", "FullName");
            return View(model);
        }

        // GET: Course/Edit/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var course = await _context.Courses.FindAsync(id);
            if (course == null) return NotFound();

            var lecturers = await _userManager.GetUsersInRoleAsync("Lecturer");
            ViewBag.Lecturers = new SelectList(lecturers, "Id", "FullName", course.LecturerId);
            return View(course);
        }

        // POST: Course/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, Course model)
        {
            if (id != model.Id) return NotFound();

            if (ModelState.IsValid)
            {
                _context.Update(model);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Course updated successfully!";
                return RedirectToAction(nameof(Index));
            }
            var lecturers = await _userManager.GetUsersInRoleAsync("Lecturer");
            ViewBag.Lecturers = new SelectList(lecturers, "Id", "FullName", model.LecturerId);
            return View(model);
        }

        // POST: Course/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var course = await _context.Courses.FindAsync(id);
            if (course != null)
            {
                _context.Courses.Remove(course);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Course deleted successfully!";
            }
            return RedirectToAction(nameof(Index));
        }

        // POST: Course/UploadMaterial
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Lecturer")]
        public async Task<IActionResult> UploadMaterial(int courseId, string title, IFormFile file)
        {
            if (file != null && file.Length > 0)
            {
                var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                Directory.CreateDirectory(uploadsDir);
                var fileName = Guid.NewGuid() + Path.GetExtension(file.FileName);
                var filePath = Path.Combine(uploadsDir, fileName);

                using var stream = new FileStream(filePath, FileMode.Create);
                await file.CopyToAsync(stream);

                var material = new CourseMaterial
                {
                    Title = title,
                    FilePath = "/uploads/" + fileName,
                    OriginalFileName = file.FileName,
                    FileType = Path.GetExtension(file.FileName),
                    CourseId = courseId
                };
                _context.CourseMaterials.Add(material);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Material uploaded successfully!";
            }
            return RedirectToAction("Details", new { id = courseId });
        }
    }
}