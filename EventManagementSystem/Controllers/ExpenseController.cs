using EventManagementSystem.Data;
using EventManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagementSystem.Controllers
{
    [Authorize(Roles = "EventManager,Admin")]
    public class ExpensesController : Controller
    {
        private readonly ApplicationDbContext _context;
        public ExpensesController(ApplicationDbContext context) { _context = context; }

        // 1. WORKSHOP: Thêm chi phí diễn giả
        [HttpPost]
        public async Task<IActionResult> AddSpeakerExpense(ExpenseSpeaker expense)
        {
            _context.ExpenseSpeakers.Add(expense);
            await _context.SaveChangesAsync();
            return RedirectToAction("Details", "Events", new { id = expense.EventId });
        }

        // 2. SPORT: Thêm giải thưởng
        [HttpPost]
        public async Task<IActionResult> AddAwardExpense(ExpenseAward expense)
        {
            _context.ExpenseAwards.Add(expense);
            await _context.SaveChangesAsync();
            return RedirectToAction("Details", "Events", new { id = expense.EventId });
        }

        // 3. VISIT: Thêm chi phí hậu cần
        [HttpPost]
        public async Task<IActionResult> AddLogisticExpense(ExpenseLogistic expense)
        {
            _context.ExpenseLogistics.Add(expense);
            await _context.SaveChangesAsync();
            return RedirectToAction("Details", "Events", new { id = expense.EventId });
        }

        // 4. EXHIBITION: Thêm chi phí setup
        [HttpPost]
        public async Task<IActionResult> AddSetupExpense(ExpenseSetup expense)
        {
            _context.ExpenseSetups.Add(expense);
            await _context.SaveChangesAsync();
            return RedirectToAction("Details", "Events", new { id = expense.EventId });
        }

        // Xóa khoản chi bất kỳ (Dùng chung logic hoặc tách ra nếu cần)
        [HttpPost]
        public async Task<IActionResult> DeleteSpecific(int id, string type, int eventId)
        {
            if (type == "Speaker") { var x = await _context.ExpenseSpeakers.FindAsync(id); if (x != null) _context.Remove(x); }
            if (type == "Award") { var x = await _context.ExpenseAwards.FindAsync(id); if (x != null) _context.Remove(x); }
            if (type == "Logistic") { var x = await _context.ExpenseLogistics.FindAsync(id); if (x != null) _context.Remove(x); }
            if (type == "Setup") { var x = await _context.ExpenseSetups.FindAsync(id); if (x != null) _context.Remove(x); }

            await _context.SaveChangesAsync();
            return RedirectToAction("Details", "Events", new { id = eventId });
        }
    }
}