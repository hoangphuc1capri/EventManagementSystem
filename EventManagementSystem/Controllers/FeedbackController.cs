using EventManagementSystem.Data;
using EventManagementSystem.Models;
using EventManagementSystem.Services;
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
        private readonly SentimentService _sentimentService;
        public FeedbackController(ApplicationDbContext context, SentimentService sentimentService)
        {
            _context = context;
            _sentimentService = sentimentService;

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
            feedback.UserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            feedback.SubmittedAt = DateTime.Now;

            // Validate thủ công nếu cần
            if (feedback.OverallRating < 1 || feedback.ContentRating < 1)
            {
                ModelState.AddModelError("", "Vui lòng chấm điểm tất cả tiêu chí.");
            }

            if (ModelState.IsValid)
            {

                feedback.Sentiment = _sentimentService.AnalyzeSentiment(feedback.Comment ?? "");
                _context.Add(feedback);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Cảm ơn đánh giá chi tiết của bạn!";
                return RedirectToAction("Details", "Events", new { id = feedback.EventId });
            }

            // Nếu lỗi, load lại tên sự kiện để hiển thị
            var evt = await _context.Events.FindAsync(feedback.EventId);
            ViewBag.EventName = evt?.Name;

            return View(feedback);
        }
    }
}