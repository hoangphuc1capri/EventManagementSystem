using EventManagementSystem.Data;
using EventManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Controllers
{
    [Authorize(Roles = "EventManager,Admin,Staff")]
    public class MatchesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MatchesController(ApplicationDbContext context) { _context = context; }

        // GET: Tạo trận đấu mới
        public IActionResult Create(int eventId)
        {
            ViewBag.EventId = eventId;
            // Lấy danh sách đội của sự kiện này
            var teams = _context.Teams.Where(t => t.EventId == eventId).ToList();
            ViewBag.Teams = new SelectList(teams, "Id", "Name");
            return View();
        }

        // POST: Lưu trận đấu
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Match match)
        {
            if (ModelState.IsValid)
            {
                _context.Add(match);
                await _context.SaveChangesAsync();
                return RedirectToAction("Details", "Events", new { id = match.EventId });
            }
            // (Xử lý load lại ViewBag nếu lỗi - tự làm nhé)
            return View(match);
        }

        // POST: Cập nhật tỷ số (Dùng cho Staff update trực tiếp)
        [HttpPost]
        public async Task<IActionResult> UpdateScore(int matchId, int scoreA, int scoreB, string status)
        {
            var match = await _context.Matches.FindAsync(matchId);
            if (match == null) return NotFound();

            match.ScoreA = scoreA;
            match.ScoreB = scoreB;
            match.Status = status; // Ví dụ chuyển sang "Finished"

            await _context.SaveChangesAsync();
            return RedirectToAction("Details", "Events", new { id = match.EventId });
        }
    }
}