using EventManagementSystem.Data;
using EventManagementSystem.Services; // Nhớ using namespace này
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Controllers
{
    [Authorize]
    public class CheckoutController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly EmailService _emailService; // 1. Khai báo EmailService

        // 2. Inject vào Constructor
        public CheckoutController(ApplicationDbContext context, EmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        // GET: Trang thanh toán
        public async Task<IActionResult> Index(int registrationId)
        {
            var reg = await _context.Registrations
                .Include(r => r.Event).ThenInclude(e => e!.Room)
                .Include(r => r.TicketType)
                .Include(r => r.Seat) // <-- THÊM DÒNG NÀY ĐỂ LẤY SỐ GHẾ
                .FirstOrDefaultAsync(r => r.Id == registrationId);

            if (reg == null) return RedirectToAction("Index", "Home");

            return View(reg);
        }

        // POST: ProcessPayment (Sửa để gửi mail)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessPayment(int registrationId, string cardName, string cardNumber)
        {
            // Include TicketType để cập nhật số lượng
            var reg = await _context.Registrations
                .Include(r => r.Event).ThenInclude(e => e!.Room)
                .Include(r => r.User)
                .Include(r => r.TicketType) // <--- QUAN TRỌNG
                .FirstOrDefaultAsync(r => r.Id == registrationId);

            if (reg == null) return NotFound();

            // 1. Cập nhật trạng thái
            reg.Status = "Confirmed";

            // 2. CẬP NHẬT SỐ LƯỢNG ĐÃ BÁN (FIX LỖI OVERVIEW KHÔNG TĂNG)
            if (reg.TicketType != null)
            {
                reg.TicketType.SoldCount += 1;
            }

            await _context.SaveChangesAsync();


            // 2. GỬI EMAIL VÉ (Logic mới)
            if (reg.User != null && reg.Event != null)
            {
                string subject = $"[Vé Điện Tử] Xác nhận thanh toán thành công: {reg.Event.Name}";
                string content = $@"
                    <div style='font-family: Arial, sans-serif; border: 1px solid #ddd; padding: 20px; border-radius: 10px;'>
                        <h2 style='color: #0d6efd;'>Cảm ơn bạn đã mua vé!</h2>
                        <p>Thanh toán của bạn đã được xác nhận. Dưới đây là thông tin vé của bạn:</p>
                        <hr>
                        <p><strong>Sự kiện:</strong> {reg.Event.Name}</p>
                        <p><strong>Thời gian:</strong> {reg.Event.StartDate:dd/MM/yyyy HH:mm}</p>
                        <p><strong>Địa điểm:</strong> {reg.Event.Room?.Name ?? "Online"} ({reg.Event.Room?.Location})</p>
                        <div style='background-color: #f8f9fa; padding: 15px; text-align: center; margin: 20px 0;'>
                            <h3 style='margin: 0; color: #198754;'>MÃ VÉ: {reg.TicketCode}</h3>
                            <p style='margin-top: 5px; font-size: 12px; color: #666;'>(Vui lòng dùng mã này để Check-in)</p>
                        </div>
                        <p>Bạn có thể xem vé và mã QR tại website:</p>
                        <a href='https://evensys.somee.com/Tickets' style='background-color: #0B2447; color: white; padding: 10px 20px; text-decoration: none; border-radius: 5px;'>Xem Vé Của Tôi</a>
                    </div>";

                // Gửi bất đồng bộ (không chờ)
                if (!string.IsNullOrEmpty(reg.User.Email))
                {
                    _ = _emailService.SendEmailAsync(reg.User.Email, subject, content);
                }
            }

            TempData["Success"] = "Thanh toán thành công! Vé đã được gửi qua Email.";
            return RedirectToAction("Index", "Tickets");
        }
    }
}