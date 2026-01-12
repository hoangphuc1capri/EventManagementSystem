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
        private readonly NotificationService _notificationService;

        public FeedbackController(ApplicationDbContext context, SentimentService sentimentService, NotificationService notificationService)
        {
            _context = context;
            _sentimentService = sentimentService;
            _notificationService = notificationService;
        }

        // GET: Mở form đánh giá
        [Authorize]
        public async Task<IActionResult> Create(int eventId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var @event = await _context.Events.FindAsync(eventId);
            if (@event == null) return NotFound();

            // KIỂM TRA: Chỉ cho phép review nếu đã có vé Approved hoặc CheckedIn
            var hasAttended = await _context.Registrations.AnyAsync(r =>
                r.EventId == eventId &&
                r.UserId == userId &&
                (r.Status == "Confirmed" || r.Status == "CheckedIn"));

            if (!hasAttended)
            {
                TempData["Error"] = "You must be a registered participant to review this event.";
                return RedirectToAction("Details", "Events", new { id = eventId });
            }

            // Kiểm tra xem đã review chưa (Tránh spam)
            var alreadyReviewed = await _context.Feedbacks.AnyAsync(f => f.EventId == eventId && f.UserId == userId);
            if (alreadyReviewed)
            {
                TempData["Info"] = "You have already submitted a review for this event.";
                return RedirectToAction("Details", "Events", new { id = eventId });
            }

            ViewBag.EventName = @event.Name;
            return View(new Feedback { EventId = eventId });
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
                ModelState.AddModelError("", "Please rate all criteria.");
            }

            if (ModelState.IsValid)
            {
                var @event = await _context.Events
                    .Include(e => e.Creator)
                    .FirstOrDefaultAsync(e => e.Id == feedback.EventId);

                feedback.Sentiment = _sentimentService.AnalyzeSentiment(feedback.Comment ?? "");
                _context.Add(feedback);
                await _context.SaveChangesAsync();

                // Gửi thông báo cho EventManager khi có feedback mới
                if (@event?.CreatorId != null)
                {
                    var user = await _context.Users.FindAsync(feedback.UserId);
                    var userName = user?.FullName ?? user?.Email ?? "User";
                    await _notificationService.NotifyUser(
                        @event.CreatorId,
                        "New feedback received",
                        $"{userName} has submitted feedback for the event '{@event.Name}'. Rating: {feedback.OverallRating}/5 stars.",
                        $"/Events/Details/{feedback.EventId}"
                    );
                }

                TempData["Success"] = "Thank you for your detailed feedback!";
                return RedirectToAction("Details", "Events", new { id = feedback.EventId });
            }

            // Nếu lỗi, load lại tên sự kiện để hiển thị
            var evt = await _context.Events.FindAsync(feedback.EventId);
            ViewBag.EventName = evt?.Name;

            return View(feedback);
        }
    }
}