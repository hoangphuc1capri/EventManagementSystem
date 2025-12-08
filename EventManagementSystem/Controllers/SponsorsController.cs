using EventManagementSystem.Data;
using EventManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Controllers
{
    [Authorize(Roles = "EventManager,Admin")]
    public class SponsorsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SponsorsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Create
        public IActionResult Create(int eventId)
        {
            return View(new Sponsor { EventId = eventId });
        }

        // POST: Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Sponsor sponsor)
        {
            if (ModelState.IsValid)
            {
                _context.Add(sponsor);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Đã thêm nhà tài trợ thành công!";
                return RedirectToAction("Details", "Events", new { id = sponsor.EventId });
            }
            return View(sponsor);
        }

        // POST: Xác nhận đã nhận tiền (Mark as Received)
        [HttpPost]
        public async Task<IActionResult> MarkReceived(int id)
        {
            var sponsor = await _context.Sponsors.FindAsync(id);
            if (sponsor == null) return NotFound();

            sponsor.IsReceived = !sponsor.IsReceived; // Đảo trạng thái
            await _context.SaveChangesAsync();

            return RedirectToAction("Details", "Events", new { id = sponsor.EventId });
        }

        // GET: Form Sửa nhà tài trợ
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var sponsor = await _context.Sponsors
                .Include(s => s.Event) // Lấy tên sự kiện để hiển thị
                .FirstOrDefaultAsync(s => s.Id == id);

            if (sponsor == null) return NotFound();

            ViewBag.EventName = sponsor.Event?.Name;
            return View(sponsor);
        }

        // POST: Lưu sửa đổi
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Sponsor sponsor)
        {
            if (id != sponsor.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(sponsor);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Đã cập nhật thông tin nhà tài trợ.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Sponsors.Any(e => e.Id == sponsor.Id)) return NotFound();
                    else throw;
                }
                // Quay lại trang chi tiết sự kiện
                return RedirectToAction("Details", "Events", new { id = sponsor.EventId });
            }
            return View(sponsor);
        }

        // POST: Xóa nhà tài trợ
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var sponsor = await _context.Sponsors.FindAsync(id);
            if (sponsor != null)
            {
                var eventId = sponsor.EventId; // Lưu lại ID để quay về
                _context.Sponsors.Remove(sponsor);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Đã xóa nhà tài trợ.";
                return RedirectToAction("Details", "Events", new { id = eventId });
            }
            return NotFound();
        }
    }
}