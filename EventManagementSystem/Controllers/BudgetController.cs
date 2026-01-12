using EventManagementSystem.Data;
using EventManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Controllers
{
    [Authorize(Roles = "Admin,EventManager")] // Admin và Event Manager được quản lý ngân sách
    public class BudgetsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public BudgetsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Form tạo hạng mục chi phí mới
        public async Task<IActionResult> Create(int eventId)
        {
            var @event = await _context.Events.FindAsync(eventId);
            if (@event == null) return NotFound();

            ViewBag.EventName = @event.Name;
            var model = new Budget { EventId = eventId };
            return View(model);
        }

        // POST: Lưu hạng mục mới
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Budget budget)
        {
            if (ModelState.IsValid)
            {
                _context.Add(budget);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Đã thêm hạng mục chi phí mới.";
                return RedirectToAction("Details", "Events", new { id = budget.EventId });
            }
            return View(budget);

        }

        // GET: Form sửa hạng mục (để nhập chi phí thực tế)
        // GET: Form sửa hạng mục (để nhập chi phí thực tế)
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            // Sửa lại: Include cả Event để lấy tên
            var budget = await _context.Budgets
                .Include(b => b.Event)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (budget == null) return NotFound();

            // Thêm dòng này để truyền tên sự kiện sang View
            ViewBag.EventName = budget.Event?.Name;

            return View(budget);
        }

        // POST: Lưu thay đổi
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Budget budget)
        {
            if (id != budget.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(budget);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Đã cập nhật chi phí.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Budgets.Any(e => e.Id == budget.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction("Details", "Events", new { id = budget.EventId });
            }
            return View(budget);
        }

        // POST: Xóa hạng mục
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var budget = await _context.Budgets.FindAsync(id);
            if (budget == null) return NotFound();

            var eventId = budget.EventId;
            _context.Budgets.Remove(budget);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Đã xóa hạng mục chi phí.";

            return RedirectToAction("Details", "Events", new { id = eventId });
        }
    }
}