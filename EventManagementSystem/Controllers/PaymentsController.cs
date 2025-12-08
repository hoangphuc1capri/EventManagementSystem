using EventManagementSystem.Data;
using EventManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EventManagementSystem.Controllers
{
    [Authorize]
    public class PaymentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        public PaymentsController(ApplicationDbContext context) { _context = context; }

        // POST: Tạo yêu cầu thanh toán (Dành cho Manager/Staff)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PaymentRequest request)
        {
            request.RequesterId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            request.CreatedAt = DateTime.Now;
            request.Status = "Pending"; // Mặc định chờ duyệt

            if (request.Amount > 0 && !string.IsNullOrEmpty(request.Title))
            {
                _context.PaymentRequests.Add(request);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Đã gửi yêu cầu thanh toán. Vui lòng chờ duyệt.";
            }
            else
            {
                TempData["Error"] = "Vui lòng nhập số tiền và nội dung.";
            }
            return RedirectToAction("Details", "Events", new { id = request.EventId });
        }

        // POST: Duyệt yêu cầu (Admin Only)
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Approve(int id)
        {
            var req = await _context.PaymentRequests.FindAsync(id);
            if (req == null) return NotFound();

            req.Status = "Approved"; // Chuyển sang đã duyệt
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã DUYỆT yêu cầu chi.";
            return RedirectToAction("Details", "Events", new { id = req.EventId });
        }

        // POST: Xác nhận đã chuyển khoản (Admin Only)
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> MarkPaid(int id)
        {
            var req = await _context.PaymentRequests.FindAsync(id);
            if (req == null) return NotFound();

            req.Status = "Paid"; // Tiền đã bay khỏi túi
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã xác nhận THANH TOÁN thành công.";
            return RedirectToAction("Details", "Events", new { id = req.EventId });
        }

        // POST: Từ chối (Admin Only)
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Reject(int id)
        {
            var req = await _context.PaymentRequests.FindAsync(id);
            if (req == null) return NotFound();

            req.Status = "Rejected";
            await _context.SaveChangesAsync();

            TempData["Warning"] = "Đã TỪ CHỐI yêu cầu chi.";
            return RedirectToAction("Details", "Events", new { id = req.EventId });
        }
    }
}