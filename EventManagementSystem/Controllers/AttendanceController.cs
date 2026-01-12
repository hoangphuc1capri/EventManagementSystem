using EventManagementSystem.Data;
using EventManagementSystem.Models;
using EventManagementSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using ClosedXML.Excel;

namespace EventManagementSystem.Controllers
{
    [Authorize(Roles = "Admin,EventManager,Staff")] // Admin, EventManager và Staff được truy cập
    public class AttendanceController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly NotificationService _notificationService;

        public AttendanceController(ApplicationDbContext context, NotificationService notificationService)
        {
            _context = context;
            _notificationService = notificationService;
        }

        // ==========================================
        // CHỨC NĂNG DÀNH CHO NHÂN VIÊN (STAFF)
        // ==========================================

        // GET: /Attendance/Index
        // Giao diện Chấm công chính của Staff
        public async Task<IActionResult> Index(int? eventId = null)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            bool isEventManager = User.IsInRole("EventManager");
            List<Event> activeEvents;

            if (isEventManager)
            {
                // EventManager: Xem các sự kiện liên quan đến thời gian hiện tại
                // Bao gồm: 
                // 1. Sự kiện đang diễn ra (StartDate <= Now <= EndDate)
                // 2. Sự kiện sắp diễn ra trong 30 ngày tới (StartDate > Now và StartDate <= Now + 30 days)
                // 3. Sự kiện vừa kết thúc trong 24h qua (EndDate >= Now - 24h và EndDate < Now)
                var yesterday = DateTime.Now.AddHours(-24);
                var nextMonth = DateTime.Now.AddDays(30);
                
                activeEvents = await _context.Events
                    .Where(e => e.IsActive && 
                               ((e.StartDate <= DateTime.Now && e.EndDate >= DateTime.Now) || // Đang diễn ra
                                (e.StartDate > DateTime.Now && e.StartDate <= nextMonth) || // Sắp diễn ra trong 30 ngày
                                (e.EndDate >= yesterday && e.EndDate < DateTime.Now))) // Vừa kết thúc trong 24h
                    .OrderBy(e => e.StartDate)
                    .ToListAsync();
            }
            else
            {
                // Staff: CHỈ lấy các sự kiện đang diễn ra mà staff này được phân công
                activeEvents = await _context.StaffAssignments
                    .Where(sa => sa.StaffId == userId &&
                                 sa.Event!.StartDate <= DateTime.Now &&
                                 sa.Event.EndDate >= DateTime.Now &&
                                 sa.Event.IsActive)
                    .Select(sa => sa.Event!)
                    .OrderBy(e => e.StartDate)
                    .ToListAsync();
            }

            ViewBag.ActiveEvents = activeEvents;

            // Xác định sự kiện hiện tại
            Event? currentEvent = null;
            
            // Nếu có eventId được chọn, kiểm tra xem có trong danh sách không
            if (eventId.HasValue)
            {
                currentEvent = activeEvents.FirstOrDefault(e => e.Id == eventId.Value);
            }
            
            // Nếu không có eventId, lấy sự kiện đầu tiên
            if (currentEvent == null && activeEvents.Any())
            {
                currentEvent = activeEvents.First();
            }

            ViewBag.CurrentEvent = currentEvent;

            var attendanceHistory = new List<StaffAttendance>();
            if (currentEvent != null)
            {
                // Lấy toàn bộ lịch sử chấm công của user này cho sự kiện hiện tại
                attendanceHistory = await _context.StaffAttendances
                    .Where(a => a.StaffId == userId && a.EventId == currentEvent.Id)
                    .OrderByDescending(a => a.CheckInTime)
                    .ToListAsync();
            }

            return View(attendanceHistory);
        }

        // POST: /Attendance/Clock
        // Staff thực hiện Check-in hoặc Check-out
        [HttpPost]
        public async Task<IActionResult> Clock(int eventId, double? lat, double? lng)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
            {
                return Unauthorized();
            }

            var @event = await _context.Events
                .Include(e => e.Creator)
                .FirstOrDefaultAsync(e => e.Id == eventId);
            var eventName = @event?.Name ?? "Event";

            var staff = await _context.Users.FindAsync(userId);
            var staffName = staff?.FullName ?? "Staff";

            var record = await _context.StaffAttendances
                .FirstOrDefaultAsync(a => a.EventId == eventId && a.StaffId == userId && a.CheckOutTime == null);

            if (record == null) // ACTION: CHECK-IN
            {
                _context.StaffAttendances.Add(new StaffAttendance
                {
                    EventId = eventId,
                    StaffId = userId,
                    CheckInTime = DateTime.Now,
                    Latitude = lat, // Lưu vĩ độ
                    Longitude = lng  // Lưu kinh độ
                });
                TempData["Success"] = "Clock-in successful! Have a great shift.";

                // Gửi thông báo check-in cho staff
                await _notificationService.NotifyUser(
                    userId,
                    "Check-in successful",
                    $"You have checked in to the event '{eventName}' at {DateTime.Now:HH:mm dd/MM/yyyy}",
                    $"/Attendance/Index?eventId={eventId}"
                );

                // Gửi thông báo cho EventManager (nếu có)
                if (@event?.CreatorId != null && @event.CreatorId != userId)
                {
                    await _notificationService.NotifyUser(
                        @event.CreatorId,
                        "Staff checked in",
                        $"Staff {staffName} has checked in to the event '{eventName}' at {DateTime.Now:HH:mm dd/MM/yyyy}",
                        $"/Attendance/Manage?eventId={eventId}"
                    );
                }
            }
            else // ACTION: CHECK-OUT
            {
                record.CheckOutTime = DateTime.Now;
                var duration = record.CheckOutTime.Value - record.CheckInTime;
                TempData["Success"] = "Clock-out successful! Total time logged.";

                // Gửi thông báo check-out cho staff
                await _notificationService.NotifyUser(
                    userId,
                    "Check-out successful",
                    $"You have checked out from the event '{eventName}' at {DateTime.Now:HH:mm dd/MM/yyyy}. Total working time: {duration.Hours} hours {duration.Minutes} minutes",
                    $"/Attendance/Index?eventId={eventId}"
                );

                // Gửi thông báo cho EventManager (nếu có)
                if (@event?.CreatorId != null && @event.CreatorId != userId)
                {
                    await _notificationService.NotifyUser(
                        @event.CreatorId,
                        "Staff checked out",
                        $"Staff {staffName} has checked out from the event '{eventName}' at {DateTime.Now:HH:mm dd/MM/yyyy}. Total working time: {duration.Hours} hours {duration.Minutes} minutes",
                        $"/Attendance/Manage?eventId={eventId}"
                    );
                }
            }

            await _context.SaveChangesAsync();
            return RedirectToAction("Index");
        }

        // ==========================================
        // CHỨC NĂNG DÀNH CHO QUẢN LÝ (EVENT MANAGER)
        // ==========================================

        // GET: /Attendance/Manage?eventId=...
        // Bảng quản lý chấm công của một sự kiện
        [Authorize(Roles = "EventManager")]
        public async Task<IActionResult> Manage(int eventId)
        {
            var @event = await _context.Events.FindAsync(eventId);
            if (@event == null) return NotFound();
            ViewBag.Event = @event;

            // Lấy danh sách Staff được phân công cho sự kiện này để tạo dropdown
            var assignedStaffs = await _context.StaffAssignments
                .Include(sa => sa.Staff)
                .Where(sa => sa.EventId == eventId)
                .Select(sa => sa.Staff)
                .ToListAsync();
            ViewData["StaffList"] = new SelectList(assignedStaffs, "Id", "FullName");

            var eventAttendances = await _context.StaffAttendances
                .Include(a => a.Staff)
                .Where(a => a.EventId == eventId)
                .OrderBy(a => a.Staff!.FullName).ThenBy(a => a.CheckInTime)
                .ToListAsync();

            return View("Manage", eventAttendances);
        }

        // POST: /Attendance/AddManualEntry
        // Manager thêm giờ chấm công thủ công cho nhân viên
        [HttpPost]
        [Authorize(Roles = "EventManager")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddManualEntry(int eventId, string staffId, DateTime checkInTime, DateTime checkOutTime)
        {
            if (checkOutTime <= checkInTime)
            {
                TempData["Error"] = "Giờ checkout phải sau giờ checkin.";
                return RedirectToAction(nameof(Manage), new { eventId });
            }

            var @event = await _context.Events.FindAsync(eventId);
            var eventName = @event?.Name ?? "Sự kiện";
            var managerName = User.Identity?.Name ?? "Quản lý";

            _context.StaffAttendances.Add(new StaffAttendance
            {
                EventId = eventId,
                StaffId = staffId,
                CheckInTime = checkInTime,
                CheckOutTime = checkOutTime
            });
            await _context.SaveChangesAsync();

            // Gửi thông báo cho nhân viên
            var duration = checkOutTime - checkInTime;
            await _notificationService.NotifyUser(
                staffId,
                "Chấm công thủ công đã được thêm",
                $"Quản lý đã thêm chấm công thủ công cho bạn tại sự kiện '{eventName}'. Thời gian: {checkInTime:HH:mm dd/MM/yyyy} - {checkOutTime:HH:mm dd/MM/yyyy} (Tổng: {duration.Hours} giờ {duration.Minutes} phút)",
                $"/Attendance/Index?eventId={eventId}"
            );

            TempData["Success"] = "Đã thêm chấm công thủ công thành công.";
            return RedirectToAction(nameof(Manage), new { eventId });
        }

        // POST: /Attendance/DeleteEntry
        // Manager xóa một lượt chấm công
        [HttpPost]
        [Authorize(Roles = "EventManager")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteEntry(int id)
        {
            var attendance = await _context.StaffAttendances
                .Include(a => a.Event)
                .FirstOrDefaultAsync(a => a.Id == id);
            if (attendance == null) return NotFound();

            var eventId = attendance.EventId;
            var eventName = attendance.Event?.Name ?? "Sự kiện";
            var staffId = attendance.StaffId;
            var managerName = User.Identity?.Name ?? "Quản lý";

            _context.StaffAttendances.Remove(attendance);
            await _context.SaveChangesAsync();

            // Gửi thông báo cho nhân viên
            await _notificationService.NotifyUser(
                staffId,
                "Chấm công đã bị xóa",
                $"Quản lý đã xóa một lượt chấm công của bạn tại sự kiện '{eventName}'. Thời gian: {attendance.CheckInTime:HH:mm dd/MM/yyyy}",
                $"/Attendance/Index?eventId={eventId}"
            );

            TempData["Success"] = "Đã xóa lượt chấm công.";
            return RedirectToAction(nameof(Manage), new { eventId });
        }

        // GET: /Attendance/Export?eventId=...
        // Xuất Excel bảng chấm công
        [Authorize(Roles = "EventManager")]
        public async Task<IActionResult> Export(int eventId)
        {
            var @event = await _context.Events.FindAsync(eventId);
            if (@event == null) return NotFound();

            var attendances = await _context.StaffAttendances
                .Include(a => a.Staff)
                .Where(a => a.EventId == eventId)
                .OrderBy(a => a.Staff!.FullName).ThenBy(a => a.CheckInTime)
                .ToListAsync();

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("BangChamCong");
                var currentRow = 1;

                // Header
                worksheet.Cell(currentRow, 1).Value = "Tên Nhân viên";
                worksheet.Cell(currentRow, 2).Value = "Email";
                worksheet.Cell(currentRow, 3).Value = "Giờ Check-in";
                worksheet.Cell(currentRow, 4).Value = "Giờ Check-out";
                worksheet.Cell(currentRow, 5).Value = "Tổng thời gian";
                worksheet.Range(1, 1, 1, 5).Style.Font.Bold = true;
                worksheet.Range(1, 1, 1, 5).Style.Fill.BackgroundColor = XLColor.LightGray;

                // Body
                foreach (var record in attendances)
                {
                    currentRow++;
                    worksheet.Cell(currentRow, 1).Value = record.Staff?.FullName;
                    worksheet.Cell(currentRow, 2).Value = record.Staff?.Email;
                    worksheet.Cell(currentRow, 3).Value = record.CheckInTime;
                    worksheet.Cell(currentRow, 4).Value = record.CheckOutTime;

                    if (record.CheckOutTime.HasValue)
                    {
                        var duration = record.CheckOutTime.Value - record.CheckInTime;
                        worksheet.Cell(currentRow, 5).Value = duration.ToString(@"hh\:mm\:ss");
                    }
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return File(stream.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        $"BangChamCong_{@event.Name}.xlsx");
                }
            }
        }
    }
}