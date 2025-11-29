using EventManagementSystem.Data;
using EventManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EventManagementSystem.Controllers
{
    [Authorize]
    public class FeedbackController : Controller
    {
        private readonly ApplicationDbContext _context;

        public FeedbackController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Mở form đánh giá
        public async Task<IActionResult> Create(int eventId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // 1. Kiểm tra xem sự kiện tồn tại không
            var @event = await _context.Events.FindAsync(eventId);
            if (@event == null) return NotFound();

            // 2. Kiểm tra user có tham gia sự kiện này không? (Có véConfirmed hoặc CheckedIn)
            var hasTicket = await _context.Registrations.AnyAsync(r => r.EventId == eventId && r.UserId == userId && (r.Status == "Confirmed" || r.Status == "CheckedIn"));

            if (!hasTicket)
            {
                TempData["Error"] = "Bạn chưa tham gia sự kiện này nên không thể đánh giá.";
                return RedirectToAction("Details", "Events", new { id = eventId });
            }

            // 3. Kiểm tra xem đã đánh giá chưa (Tránh spam)
            var existingFeedback = await _context.Feedbacks.AnyAsync(f => f.EventId == eventId && f.UserId == userId);
            if (existingFeedback)
            {
                TempData["Error"] = "Bạn đã đánh giá sự kiện này rồi!";
                return RedirectToAction("Details", "Events", new { id = eventId });
            }

            // Truyền EventId sang View
            var feedback = new Feedback { EventId = eventId };
            ViewBag.EventName = @event.Name;

            return View(feedback);
        }

        // POST: Lưu đánh giá
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Feedback feedback)
        {
            // Gán lại userId (vì form không gửi userId để bảo mật)
            feedback.UserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            feedback.SubmittedAt = DateTime.Now;

            if (ModelState.IsValid)
            {
                _context.Add(feedback);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Cảm ơn bạn đã gửi đánh giá!";
                return RedirectToAction("Details", "Events", new { id = feedback.EventId });
            }

            return View(feedback);
        }
    }
}