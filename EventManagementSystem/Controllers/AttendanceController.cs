using EventManagementSystem.Data;
using EventManagementSystem.Hubs;
using EventManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EventManagementSystem.Controllers
{
    [Authorize(Roles = "Staff,EventManager")]
    public class AttendanceController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IHubContext<EventHub> _hubContext;

        public AttendanceController(ApplicationDbContext context, IHubContext<EventHub> hubContext)
        {
            _context = context;
            _hubContext = hubContext;
        }

        // GET: Trang Chấm công chính
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var currentEvent = await _context.StaffAssignments
                .Include(sa => sa.Event)
                .Where(sa => sa.StaffId == userId &&
                             sa.Event!.StartDate <= DateTime.Now && // Thêm dấu ! sau sa.Event
                             sa.Event.EndDate >= DateTime.Now)
                .Select(sa => sa.Event)
                .FirstOrDefaultAsync();

            ViewBag.CurrentEvent = currentEvent;

            // THÊM KIỂM TRA NULL Ở ĐÂY
            if (currentEvent != null)
            {
                var lastAttendance = await _context.StaffAttendances
                    .Where(a => a.StaffId == userId && a.EventId == currentEvent.Id)
                    .OrderByDescending(a => a.CheckInTime)
                    .FirstOrDefaultAsync();

                return View(lastAttendance);
            }

            // Nếu không có sự kiện nào, trả về View với model null
            return View(null);
        }

        // POST: Xử lý Check-in / Check-out
        [HttpPost]
        public async Task<IActionResult> Clock(int eventId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            if (string.IsNullOrEmpty(userId)) return Forbid(); // Cẩn thận hơn, chặn nếu không có userId

            // Tìm bản ghi chấm công hôm nay chưa checkout
            var attendanceRecord = await _context.StaffAttendances
                .FirstOrDefaultAsync(a => a.EventId == eventId &&
                                          a.StaffId == userId &&
                                          a.CheckOutTime == null);

            if (attendanceRecord == null) // Chưa check-in -> Tạo mới
            {
                var newAttendance = new StaffAttendance
                {
                    EventId = eventId,
                    StaffId = userId,
                    CheckInTime = DateTime.Now
                };
                _context.StaffAttendances.Add(newAttendance);
                TempData["Success"] = "Đã Check-in thành công lúc " + DateTime.Now.ToString("HH:mm");
            }
            else // Đã check-in -> Cập nhật giờ checkout
            {
                attendanceRecord.CheckOutTime = DateTime.Now;
                TempData["Success"] = "Đã Check-out thành công lúc " + DateTime.Now.ToString("HH:mm");
            }

            await _context.SaveChangesAsync();
            await _hubContext.Clients.All.SendAsync("UpdateStaffAttendance", eventId);

            return RedirectToAction("Index");
        }
    }
}