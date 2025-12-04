using EventManagementSystem.Data;
using EventManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Controllers
{
    [Authorize(Roles = "EventManager,Admin")] // Chỉ quản lý mới được sửa lịch trình
    public class SessionsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SessionsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // 1. TẠO MỐC THỜI GIAN MỚI (CREATE)
        // ==========================================

        // GET: Hiển thị form tạo
        public async Task<IActionResult> Create(int eventId)
        {
            var @event = await _context.Events.FindAsync(eventId);
            if (@event == null) return NotFound();

            ViewBag.EventName = @event.Name;
            ViewBag.EventType = @event.Type; // Để biết là Workshop hay Visit

            // Nếu là Workshop thì cần chọn Diễn giả, nếu Visit thì không cần
            ViewData["SpeakerId"] = new SelectList(_context.Speakers, "Id", "Name");

            // Tạo model với giá trị mặc định cho ngày (lấy ngày bắt đầu của sự kiện)
            var session = new EventSession
            {
                EventId = eventId,
                StartTime = @event.StartDate,
                EndTime = @event.StartDate.AddHours(1)
            };

            return View(session);
        }

        // POST: Lưu vào database
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(EventSession session)
        {
            if (ModelState.IsValid)
            {
                _context.Add(session);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Đã thêm mốc thời gian thành công!";
                // Quan trọng: Quay về trang Chi tiết sự kiện
                return RedirectToAction("Details", "Events", new { id = session.EventId });
            }

            // Nếu lỗi form thì load lại dữ liệu để hiện lại view
            ViewData["SpeakerId"] = new SelectList(_context.Speakers, "Id", "Name", session.SpeakerId);
            return View(session);
        }

        // ==========================================
        // 2. CHỈNH SỬA MỐC THỜI GIAN (EDIT)
        // ==========================================

        // GET: Hiển thị form sửa
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var session = await _context.EventSessions
                .Include(s => s.Event) // Include để lấy tên sự kiện
                .FirstOrDefaultAsync(s => s.Id == id);

            if (session == null) return NotFound();

            ViewBag.EventName = session.Event?.Name;
            ViewData["SpeakerId"] = new SelectList(_context.Speakers, "Id", "Name", session.SpeakerId);

            return View(session);
        }

        // POST: Lưu thay đổi
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, EventSession session)
        {
            if (id != session.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(session);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Cập nhật lịch trình thành công!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.EventSessions.Any(e => e.Id == session.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction("Details", "Events", new { id = session.EventId });
            }
            ViewData["SpeakerId"] = new SelectList(_context.Speakers, "Id", "Name", session.SpeakerId);
            return View(session);
        }

        // ==========================================
        // 3. XÓA MỐC THỜI GIAN (DELETE)
        // ==========================================

        // POST: Xóa trực tiếp (Không cần trang xác nhận)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var session = await _context.EventSessions.FindAsync(id);
            if (session != null)
            {
                int eventId = session.EventId; // Lưu lại ID để quay về
                _context.EventSessions.Remove(session);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Đã xóa mốc thời gian.";

                return RedirectToAction("Details", "Events", new { id = eventId });
            }
            return NotFound();
        }
    }
}