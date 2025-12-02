using EventManagementSystem.Data;
using EventManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using ClosedXML.Excel;

namespace EventManagementSystem.Controllers
{
    [Authorize(Roles = "Staff,EventManager")] // Chỉ 2 role này được truy cập
    public class AttendanceController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AttendanceController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // CHỨC NĂNG DÀNH CHO NHÂN VIÊN (STAFF)
        // ==========================================

        // GET: /Attendance/Index
        // Giao diện Chấm công chính của Staff
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            // Tìm sự kiện đang diễn ra mà Staff được phân công
            var currentEvent = await _context.StaffAssignments
                .Where(sa => sa.StaffId == userId &&
                             sa.Event!.StartDate <= DateTime.Now &&
                             sa.Event.EndDate >= DateTime.Now)
                .Select(sa => sa.Event)
                .FirstOrDefaultAsync();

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
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Clock(int eventId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            // Tìm bản ghi chấm công gần nhất chưa checkout của user này
            var attendanceRecord = await _context.StaffAttendances
                .FirstOrDefaultAsync(a => a.EventId == eventId &&
                                          a.StaffId == userId &&
                                          a.CheckOutTime == null);

            if (attendanceRecord == null) // Nếu không có -> Bắt đầu ca làm mới (Check-in)
            {
                var newAttendance = new StaffAttendance
                {
                    EventId = eventId,
                    StaffId = userId,
                    CheckInTime = DateTime.Now
                };
                _context.StaffAttendances.Add(newAttendance);
                TempData["Success"] = $"Check-in thành công lúc {DateTime.Now:HH:mm:ss}";
            }
            else // Nếu có -> Kết thúc ca làm (Check-out)
            {
                attendanceRecord.CheckOutTime = DateTime.Now;
                TempData["Success"] = $"Check-out thành công lúc {DateTime.Now:HH:mm:ss}";
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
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

            _context.StaffAttendances.Add(new StaffAttendance
            {
                EventId = eventId,
                StaffId = staffId,
                CheckInTime = checkInTime,
                CheckOutTime = checkOutTime
            });
            await _context.SaveChangesAsync();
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
            var attendance = await _context.StaffAttendances.FindAsync(id);
            if (attendance == null) return NotFound();

            var eventId = attendance.EventId;
            _context.StaffAttendances.Remove(attendance);
            await _context.SaveChangesAsync();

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