using EventManagementSystem.Data;
using EventManagementSystem.Hubs;
using EventManagementSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EventManagementSystem.Controllers
{
    [Authorize(Roles = "Admin,EventManager,Staff")]
    public class CheckInController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IHubContext<EventHub> _hubContext;
        private readonly NotificationService _notificationService;

        public CheckInController(ApplicationDbContext context, IHubContext<EventHub> hubContext, NotificationService notificationService)
        {
            _context = context;
            _hubContext = hubContext;
            _notificationService = notificationService;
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
                return Json(new { success = false, message = "Invalid ticket code!" });
            }

            // Tìm vé trong DB
            var ticket = await _context.Registrations
                .Include(r => r.Event).ThenInclude(e => e!.Creator)
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.TicketCode == ticketCode);

            // Các trường hợp check lỗi
            if (ticket == null)
            {
                return Json(new { success = false, message = "Ticket does not exist in the system!" });
            }

            if (ticket.Status == "CheckedIn")
            {
                return Json(new { success = false, message = $"This ticket has already been checked in at: {ticket.RegisterDate}" });
            }

            if (ticket.Status == "Cancelled")
            {
                return Json(new { success = false, message = "This ticket has been CANCELLED!" });
            }

            // Nếu OK -> Cập nhật trạng thái
            ticket.Status = "CheckedIn";
            // ticket.CheckInTime = DateTime.Now; // Nếu bạn có tạo cột CheckInTime ở các bước đầu thì uncomment dòng này

            await _context.SaveChangesAsync();
            await _hubContext.Clients.All.SendAsync("UpdateCheckInCount", ticket.EventId);

            // Gửi thông báo cho user khi check-in thành công
            if (!string.IsNullOrEmpty(ticket.UserId))
            {
                await _notificationService.NotifyUser(
                    ticket.UserId,
                    "Check-in successful",
                    $"You have successfully checked in to the event '{ticket.Event?.Name ?? "Event"}' at {DateTime.Now:HH:mm dd/MM/yyyy}.",
                    $"/Tickets"
                );
            }

            // Gửi thông báo cho EventManager
            if (ticket.Event?.CreatorId != null)
            {
                var userName = ticket.User?.FullName ?? ticket.User?.Email ?? "Guest";
                await _notificationService.NotifyUser(
                    ticket.Event.CreatorId,
                    "New check-in",
                    $"{userName} has checked in to the event '{ticket.Event.Name}' at {DateTime.Now:HH:mm dd/MM/yyyy}.",
                    $"/Events/Details/{ticket.EventId}"
                );
            }

            // Trả về thông tin để hiển thị lên màn hình
            return Json(new
            {
                success = true,
                message = "Check-in successful!",
                eventName = ticket.Event?.Name ?? "Unknown",
                userName = ticket.User?.FullName ?? ticket.User?.UserName ?? "Guest",
                time = DateTime.Now.ToString("HH:mm:ss")
            });
        }
        [HttpPost]
        [Authorize(Roles = "Staff,Admin,EventManager")]
        public async Task<IActionResult> VerifyAsset(string unitCode)
        {
            var unit = await _context.EquipmentUnits
                .Include(u => u.Equipment)
                .FirstOrDefaultAsync(u => u.UnitCode == unitCode);

            if (unit == null)
                return Json(new { success = false, message = "Asset not found in system." });

            return Json(new
            {
                success = true,
                message = $"Status: {unit.Status}",
                assetName = unit.Equipment?.Name,
                sn = unit.SerialNumber ?? "N/A"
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