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
    [Authorize] // Bắt buộc đăng nhập mới xem được vé
    public class TicketsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public TicketsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Trang danh sách vé của tôi
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var tickets = await _context.Registrations
                .Include(r => r.Event)
                // SỬA DÒNG NÀY: Thêm dấu chấm than sau chữ e
                .ThenInclude(e => e!.Room)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.RegisterDate)
                .ToListAsync();

            return View(tickets);
        }

        // Hàm helper để tạo ảnh QR từ chuỗi TicketCode
        public IActionResult GetQrImage(string ticketCode)
        {
            if (string.IsNullOrEmpty(ticketCode)) return NotFound();

            using (QRCodeGenerator qrGenerator = new QRCodeGenerator())
            {
                // Tạo data QR
                QRCodeData qrCodeData = qrGenerator.CreateQrCode(ticketCode, QRCodeGenerator.ECCLevel.Q);

                // Tạo ảnh từ data (Dùng PngByteQRCode để không phụ thuộc System.Drawing quá nhiều)
                PngByteQRCode qrCode = new PngByteQRCode(qrCodeData);
                byte[] qrCodeImage = qrCode.GetGraphic(20); // 20 là kích thước pixel

                return File(qrCodeImage, "image/png");
            }
        }
        // GET: Xem giao diện in vé
        public async Task<IActionResult> Print(string ticketCode)
        {
            var ticket = await _context.Registrations
                .Include(r => r.Event).ThenInclude(e => e!.Room)
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.TicketCode == ticketCode);

            if (ticket == null) return NotFound();

            // Kiểm tra quyền: Chỉ chủ vé hoặc Admin mới được in
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ticket.UserId != currentUserId && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            return View(ticket);
        }
    }
}