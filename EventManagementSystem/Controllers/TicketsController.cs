using EventManagementSystem.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QRCoder;
using System.Drawing;
using System.Drawing.Imaging;
using System.Security.Claims;

namespace EventManagementSystem.Controllers
{
    [Authorize] // Bắt buộc đăng nhập mới được xem vé
    public class TicketsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public TicketsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // 1. DANH SÁCH VÉ CỦA TÔI (MY WALLET)
        // ==========================================
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var tickets = await _context.Registrations
                .Include(r => r.Event)
                    .ThenInclude(e => e!.Room) // Lấy thông tin phòng
                .Include(r => r.Vehicle)       // QUAN TRỌNG: Lấy thông tin Xe (cho Industrial Visit)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.RegisterDate)
                .ToListAsync();

            return View(tickets);
        }

        // ==========================================
        // 2. XÁC NHẬN QUY ĐỊNH AN TOÀN (INDUSTRIAL VISIT)
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AgreeRules(int registrationId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // Tìm vé của đúng user này
            var ticket = await _context.Registrations
                .FirstOrDefaultAsync(r => r.Id == registrationId && r.UserId == userId);

            if (ticket != null)
            {
                ticket.HasAgreedToSafetyRules = true;
                await _context.SaveChangesAsync();
                TempData["Success"] = "You have agreed to the safety rules. QR Code is now visible.";
            }
            else
            {
                TempData["Error"] = "Ticket not found or access denied.";
            }

            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // 3. XEM GIAO DIỆN IN VÉ (PRINT VIEW)
        // ==========================================
        public async Task<IActionResult> Print(string ticketCode)
        {
            if (string.IsNullOrEmpty(ticketCode)) return NotFound();

            var ticket = await _context.Registrations
                .Include(r => r.Event).ThenInclude(e => e!.Room)
                .Include(r => r.User)
                .Include(r => r.Vehicle) // In cả thông tin xe nếu có
                .FirstOrDefaultAsync(r => r.TicketCode == ticketCode);

            if (ticket == null) return NotFound();

            // Bảo mật: Chỉ chủ vé hoặc Admin/Manager mới được xem trang in
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ticket.UserId != currentUserId && !User.IsInRole("Admin") && !User.IsInRole("EventManager"))
            {
                return Forbid();
            }

            return View(ticket);
        }

        // ==========================================
        // 4. HÀM TẠO ẢNH QR CODE (HELPER)
        // ==========================================
        [HttpGet]
        public IActionResult GetQrImage(string ticketCode)
        {
            if (string.IsNullOrEmpty(ticketCode)) return NotFound();

            using (QRCodeGenerator qrGenerator = new QRCodeGenerator())
            {
                // Tạo data QR
                QRCodeData qrCodeData = qrGenerator.CreateQrCode(ticketCode, QRCodeGenerator.ECCLevel.Q);

                // Tạo ảnh từ data
                PngByteQRCode qrCode = new PngByteQRCode(qrCodeData);
                byte[] qrCodeImage = qrCode.GetGraphic(20); // 20 pixels per module

                return File(qrCodeImage, "image/png");
            }
        }
    }
}