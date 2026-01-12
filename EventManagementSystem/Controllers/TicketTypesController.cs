using EventManagementSystem.Data;
using EventManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Controllers
{
    [Authorize(Roles = "Admin,EventManager")] // Chỉ quản lý được vào
    public class TicketTypesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public TicketTypesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // 1. TẠO LOẠI VÉ MỚI
        // ==========================================

        // GET: Hiển thị form tạo
        public async Task<IActionResult> Create(int eventId)
        {
            var @event = await _context.Events
                .Include(e => e.Room)
                    .ThenInclude(r => r!.Sections)
                .FirstOrDefaultAsync(e => e.Id == eventId);
            if (@event == null) return NotFound();

            ViewBag.EventName = @event.Name;
            
            // CHẶN tạo TicketType nếu Event đã có Seated sections
            bool hasSeatedSections = @event.Room?.Sections?.Any(s => s.Type == SectionType.Seated) ?? false;
            if (hasSeatedSections)
            {
                TempData["Error"] = "Không thể tạo loại vé cho sự kiện có ghế ngồi. Sự kiện này sử dụng hệ thống đặt ghế theo khu vực. Vui lòng quản lý giá vé thông qua Room Layout Editor thay vì tạo Ticket Types.";
                return RedirectToAction("Details", "Events", new { id = eventId });
            }

            // Tạo model mới gắn với EventId
            var ticketType = new TicketType { EventId = eventId, Quantity = 100 };
            return View(ticketType);
        }

        // POST: Lưu vé mới
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TicketType ticketType)
        {
            if (ticketType == null)
            {
                return BadRequest();
            }
            // CHẶN tạo TicketType nếu Event đã có Seated sections (double check)
            var @event = await _context.Events
                .Include(e => e.Room)
                    .ThenInclude(r => r!.Sections)
                .FirstOrDefaultAsync(e => e.Id == ticketType.EventId);
            
            if (@event == null)
            {
                return NotFound();
            }

            bool hasSeatedSections = @event.Room?.Sections?.Any(s => s.Type == SectionType.Seated) ?? false;
            if (hasSeatedSections)
            {
                TempData["Error"] = "Không thể tạo loại vé cho sự kiện có ghế ngồi. Sự kiện này sử dụng hệ thống đặt ghế theo khu vực. Vui lòng quản lý giá vé thông qua Room Layout Editor.";
                return RedirectToAction("Details", "Events", new { id = ticketType.EventId });
            }

            if (ModelState.IsValid)
            {
                _context.Add(ticketType);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Đã tạo hạng vé mới thành công!";
                // Quay lại trang chi tiết sự kiện
                return RedirectToAction("Details", "Events", new { id = ticketType.EventId });
            }
            
            ViewBag.EventName = @event.Name;
            return View(ticketType);
        }

        // ==========================================
        // 2. CHỈNH SỬA LOẠI VÉ
        // ==========================================

        // GET: Hiển thị form sửa
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var ticketType = await _context.TicketTypes
                .Include(t => t.Event)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (ticketType == null) return NotFound();

            ViewBag.EventName = ticketType.Event?.Name;
            return View(ticketType);
        }

        // POST: Lưu thay đổi
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, TicketType ticketType)
        {
            if (id != ticketType.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(ticketType);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Đã cập nhật thông tin vé.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.TicketTypes.Any(e => e.Id == ticketType.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction("Details", "Events", new { id = ticketType.EventId });
            }
            return View(ticketType);
        }

        // ==========================================
        // 3. XÓA LOẠI VÉ
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var ticketType = await _context.TicketTypes.FindAsync(id);
            if (ticketType != null)
            {
                // Kiểm tra xem đã có ai mua vé loại này chưa
                // Nếu bảng Registration có liên kết TicketTypeId
            
                bool hasSold = await _context.Registrations.AnyAsync(r => r.TicketTypeId == id);
                if (hasSold) {
                    TempData["Error"] = "Không thể xóa loại vé này vì đã có người mua.";
                    return RedirectToAction("Details", "Events", new { id = ticketType.EventId });
                }
               

                int eventId = ticketType.EventId;
                _context.TicketTypes.Remove(ticketType);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Đã xóa loại vé.";

                return RedirectToAction("Details", "Events", new { id = eventId });
            }
            return NotFound();
        }
    }
}