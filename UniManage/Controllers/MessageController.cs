using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniManage.Data;
using UniManage.Models;

namespace UniManage.Controllers
{
    [Authorize]
    public class MessageController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public MessageController(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Message/Index
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            var received = await _context.Messages
                .Where(m => m.ReceiverId == user!.Id)
                .Include(m => m.Sender)
                .OrderByDescending(m => m.SentAt)
                .ToListAsync();

            var sent = await _context.Messages
                .Where(m => m.SenderId == user!.Id)
                .Include(m => m.Receiver)
                .OrderByDescending(m => m.SentAt)
                .ToListAsync();

            ViewBag.Received = received;
            ViewBag.Sent = sent;
            ViewBag.UnreadCount = received.Count(m => !m.IsRead);
            return View();
        }

        // GET: Message/Compose
        public async Task<IActionResult> Compose(string? receiverId)
        {
            var user = await _userManager.GetUserAsync(User);
            var roles = await _userManager.GetRolesAsync(user!);

            List<ApplicationUser> contacts;
            if (roles.Contains("Student"))
            {
                // Students can only message lecturers of enrolled courses
                var lecturerIds = await _context.Enrollments
                    .Where(e => e.StudentId == user!.Id)
                    .Select(e => e.Course!.LecturerId)
                    .Distinct()
                    .ToListAsync();
                contacts = _userManager.Users
                    .Where(u => lecturerIds.Contains(u.Id))
                    .ToList();
            }
            else
            {
                // Lecturers and Admins can message anyone
                contacts = _userManager.Users
                    .Where(u => u.Id != user!.Id)
                    .ToList();
            }

            ViewBag.Contacts = contacts;
            ViewBag.SelectedReceiverId = receiverId;
            return View();
        }

        // POST: Message/Compose
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Compose(string receiverId, string subject, string body)
        {
            var user = await _userManager.GetUserAsync(User);

            var message = new Message
            {
                SenderId = user!.Id,
                ReceiverId = receiverId,
                Subject = subject,
                Body = body
            };

            _context.Messages.Add(message);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Message sent successfully!";
            return RedirectToAction(nameof(Index));
        }

        // GET: Message/Read/5
        public async Task<IActionResult> Read(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            var message = await _context.Messages
                .Include(m => m.Sender)
                .Include(m => m.Receiver)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (message == null) return NotFound();

            // Mark as read
            if (message.ReceiverId == user!.Id && !message.IsRead)
            {
                message.IsRead = true;
                await _context.SaveChangesAsync();
            }

            return View(message);
        }

        // POST: Message/Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var message = await _context.Messages.FindAsync(id);
            if (message != null)
            {
                _context.Messages.Remove(message);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Message deleted.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}