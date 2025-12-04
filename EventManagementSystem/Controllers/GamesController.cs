using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using EventManagementSystem.Data;
using EventManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;

namespace EventManagementSystem.Controllers
{
    // Chỉ Event Manager và Admin được quyền quản lý trò chơi
    [Authorize(Roles = "EventManager,Admin")]
    public class GamesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public GamesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // 1. QUẢN LÝ TRÒ CHƠI (CRUD)
        // ==========================================

        // POST: Games/Create
        // Hàm này được gọi từ Modal trong trang Details của sự kiện
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Name,Rules,MaxPoints,EventId")] Game game)
        {
            if (ModelState.IsValid)
            {
                _context.Add(game);
                await _context.SaveChangesAsync();

                TempData["Success"] = $"Đã thêm trò chơi: {game.Name}";
                return RedirectToAction("Details", "Events", new { id = game.EventId });
            }

            // Nếu lỗi, trả về trang Details và báo lỗi (thường ít khi vào đây nếu validate client tốt)
            TempData["Error"] = "Lỗi khi thêm trò chơi. Vui lòng kiểm tra lại.";
            return RedirectToAction("Details", "Events", new { id = game.EventId });
        }

        // GET: Games/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var game = await _context.Games
                .Include(g => g.Event) // Include để lấy tên sự kiện hiển thị
                .FirstOrDefaultAsync(m => m.Id == id);

            if (game == null) return NotFound();

            // Truyền tên sự kiện sang View để hiển thị cho đẹp
            ViewBag.EventName = game.Event?.Name;

            return View(game);
        }

        // POST: Games/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Rules,MaxPoints,EventId")] Game game)
        {
            if (id != game.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(game);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Đã cập nhật thông tin trò chơi.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!GameExists(game.Id)) return NotFound();
                    else throw;
                }
                // Sửa xong quay về trang chi tiết sự kiện
                return RedirectToAction("Details", "Events", new { id = game.EventId });
            }
            return View(game);
        }

        // POST: Games/Delete/5
        // Dùng POST để bảo mật, tránh bị xóa khi click nhầm link GET
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var game = await _context.Games.FindAsync(id);
            if (game != null)
            {
                var eventId = game.EventId; // Lưu lại ID sự kiện để quay về

                // Lưu ý: Nhờ cấu hình Fluent API OnDelete.Cascade (hoặc Restrict), 
                // các điểm số (GameScore) liên quan có thể tự xóa hoặc cần xóa tay tùy cấu hình.
                // Ở đây ta giả định xóa Game sẽ xóa luôn điểm số của game đó.

                _context.Games.Remove(game);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Đã xóa trò chơi thành công.";

                return RedirectToAction("Details", "Events", new { id = eventId });
            }

            TempData["Error"] = "Không tìm thấy trò chơi để xóa.";
            return RedirectToAction("Index", "Home");
        }

        // ==========================================
        // 2. XỬ LÝ NHẬP ĐIỂM (SCORING API)
        // ==========================================

        // POST: Games/UpdateScore
        // Hàm này được gọi bằng AJAX (JavaScript) từ bảng Ma trận điểm số
        [HttpPost]
        public async Task<IActionResult> UpdateScore(int gameId, int teamId, int score)
        {
            try
            {
                // 1. Tìm xem đã có bản ghi điểm cho (Game này + Team này) chưa
                var gameScore = await _context.GameScores
                    .FirstOrDefaultAsync(s => s.GameId == gameId && s.TeamId == teamId);

                if (gameScore == null)
                {
                    // 2. Nếu chưa có -> Tạo mới
                    gameScore = new GameScore
                    {
                        GameId = gameId,
                        TeamId = teamId,
                        Score = score
                    };
                    _context.GameScores.Add(gameScore);
                }
                else
                {
                    // 3. Nếu có rồi -> Cập nhật điểm
                    gameScore.Score = score;
                    _context.GameScores.Update(gameScore);
                }

                await _context.SaveChangesAsync();

                // Trả về HTTP 200 OK để JS biết là đã lưu thành công
                return Ok(new { success = true, message = "Saved" });
            }
            catch (Exception ex)
            {
                // Trả về lỗi để JS xử lý (ví dụ hiện thông báo đỏ)
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        // Helper
        private bool GameExists(int id)
        {
            return _context.Games.Any(e => e.Id == id);
        }
    }
}