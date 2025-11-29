using EventManagementSystem.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EventManagementSystem.Controllers
{
    [Authorize(Roles = "Admin,Staff")] // Admin hoặc Staff đều được
    public class CheckInController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CheckInController(ApplicationDbContext context)
        {
            _context = context;
        }

        // 1. Giao diện trang quét QR
        public IActionResult Index()
        {
            return View();
        }

        // 2. API Xử lý khi quét xong
        [HttpPost]
        public async Task<IActionResult> VerifyTicket(string ticketCode)
        {
            if (string.IsNullOrEmpty(ticketCode))
            {
                return Json(new { success = false, message = "Mã vé không hợp lệ!" });
            }

            // Tìm vé trong DB
            var ticket = await _context.Registrations
                .Include(r => r.Event)
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.TicketCode == ticketCode);

            // Các trường hợp check lỗi
            if (ticket == null)
            {
                return Json(new { success = false, message = "Vé không tồn tại trong hệ thống!" });
            }

            if (ticket.Status == "CheckedIn")
            {
                return Json(new { success = false, message = $"Vé này ĐÃ check-in trước đó vào lúc: {ticket.RegisterDate}" });
            }

            if (ticket.Status == "Cancelled")
            {
                return Json(new { success = false, message = "Vé này đã bị HỦY!" });
            }

            // Nếu OK -> Cập nhật trạng thái
            ticket.Status = "CheckedIn";
            // ticket.CheckInTime = DateTime.Now; // Nếu bạn có tạo cột CheckInTime ở các bước đầu thì uncomment dòng này

            await _context.SaveChangesAsync();

            // Trả về thông tin để hiển thị lên màn hình
            return Json(new
            {
                success = true,
                message = "Check-in thành công!",
                eventName = ticket.Event?.Name ?? "Không xác định",
                userName = ticket.User?.FullName ?? ticket.User?.UserName ?? "Khách",
                time = DateTime.Now.ToString("HH:mm:ss")
            });
        }
        // GET: Danh sách sự kiện được phân công
        public async Task<IActionResult> MyTasks()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var assignments = await _context.StaffAssignments
            .Include(sa => sa.Event).ThenInclude(e => e!.Room) // Thêm dấu ! sau chữ e
            .Where(sa => sa.StaffId == userId && sa.Event!.EndDate > DateTime.Now) // Thêm dấu ! sau sa.Event
            .OrderBy(sa => sa.Event!.StartDate) // Thêm dấu ! sau sa.Event
            .ToListAsync();

            return View(assignments);
        }
    }
}