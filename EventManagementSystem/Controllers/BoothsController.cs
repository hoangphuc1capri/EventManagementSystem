using EventManagementSystem.Data;
using EventManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Controllers
{
    [Authorize(Roles = "EventManager,Admin")]
    public class BoothsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public BoothsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Tạo gian hàng mới
        public IActionResult Create(int eventId)
        {
            ViewBag.EventId = eventId;
            return View();
        }

        // POST: Lưu gian hàng
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Booth booth)
        {
            if (ModelState.IsValid)
            {
                booth.Status = "Available"; // Mặc định trống
                _context.Add(booth);
                await _context.SaveChangesAsync();
                return RedirectToAction("Details", "Events", new { id = booth.EventId });
            }
            ViewBag.EventId = booth.EventId;
            return View(booth);
        }

        // GET: Đặt gian hàng (Gán Exhibitor)
        public async Task<IActionResult> Book(int id)
        {
            var booth = await _context.Booths.FindAsync(id);
            if (booth == null) return NotFound();

            ViewBag.BoothName = booth.Name;
            ViewBag.ExhibitorId = new SelectList(_context.Exhibitors, "Id", "CompanyName", booth.ExhibitorId);
            return View(booth);
        }

        // POST: Lưu thông tin đặt
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Book(int id, int? exhibitorId)
        {
            var booth = await _context.Booths.FindAsync(id);
            if (booth == null) return NotFound();

            if (exhibitorId.HasValue)
            {
                booth.ExhibitorId = exhibitorId;
                booth.Status = "Booked";
            }
            else
            {
                // Nếu chọn null nghĩa là hủy đặt -> Trả về trống
                booth.ExhibitorId = null;
                booth.Status = "Available";
            }

            await _context.SaveChangesAsync();
            return RedirectToAction("Details", "Events", new { id = booth.EventId });
        }
    }
}