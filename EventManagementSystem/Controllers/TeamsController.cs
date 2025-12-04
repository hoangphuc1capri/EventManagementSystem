using EventManagementSystem.Data;
using EventManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace EventManagementSystem.Controllers
{
    public class TeamsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public TeamsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Teams
        public async Task<IActionResult> Index()
        {
            var applicationDbContext = _context.Teams.Include(t => t.Event);
            return View(await applicationDbContext.ToListAsync());
        }

        // GET: Teams/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var team = await _context.Teams
                .Include(t => t.Event)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (team == null)
            {
                return NotFound();
            }

            return View(team);
        }

        // GET: Teams/Create
        public IActionResult Create()
        {
            ViewData["EventId"] = new SelectList(_context.Events, "Id", "Name");
            return View();
        }

        // POST: Teams/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Name,LogoUrl,CaptainName,EventId")] Team team)
        {
            if (ModelState.IsValid)
            {
                _context.Add(team);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["EventId"] = new SelectList(_context.Events, "Id", "Name", team.EventId);
            return View(team);
        }

        // GET: Teams/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var team = await _context.Teams.FindAsync(id);
            if (team == null)
            {
                return NotFound();
            }
            ViewData["EventId"] = new SelectList(_context.Events, "Id", "Name", team.EventId);
            return View(team);
        }

        // POST: Teams/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,LogoUrl,CaptainName,EventId")] Team team)
        {
            if (id != team.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(team);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TeamExists(team.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["EventId"] = new SelectList(_context.Events, "Id", "Name", team.EventId);
            return View(team);
        }

        // GET: Teams/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var team = await _context.Teams
                .Include(t => t.Event)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (team == null)
            {
                return NotFound();
            }

            return View(team);
        }

        // POST: Teams/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var team = await _context.Teams.FindAsync(id);
            if (team != null)
            {
                _context.Teams.Remove(team);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        // POST: Tự động chia đội
        [HttpPost]
        [Authorize(Roles = "EventManager")]
        public async Task<IActionResult> AutoGenerateTeams(int eventId, int numberOfTeams)
        {
            // 1. Tạo danh sách tên đội và màu sắc
            var colors = new[] { "Red", "Blue", "Green", "Yellow", "Orange", "Purple", "Pink", "Black" };

            int createdCount = 0;

            // 2. Tạo khung Đội (Teams) trước (Kể cả chưa có người tham gia vẫn tạo được)
            for (int i = 0; i < numberOfTeams; i++)
            {
                var teamName = $"Team {colors[i % colors.Length]}";

                // Kiểm tra trùng tên đội trong sự kiện này
                if (!_context.Teams.Any(t => t.EventId == eventId && t.Name == teamName))
                {
                    var team = new Team
                    {
                        Name = teamName,
                        EventId = eventId,
                        // Logo placeholder theo màu
                        LogoUrl = $"https://ui-avatars.com/api/?name={teamName}&background=random&color=fff&size=128"
                    };
                    _context.Teams.Add(team);
                    createdCount++;
                }
            }
            await _context.SaveChangesAsync();

            // 3. (Tuỳ chọn) Chia người tham gia vào đội nếu có
            var participants = await _context.Registrations
                .Where(r => r.EventId == eventId && (r.Status == "Confirmed" || r.Status == "CheckedIn"))
                .ToListAsync();

            string message = "";
            if (createdCount > 0)
            {
                // Thông báo Xanh (Thành công)
                TempData["Success"] = $"Successfully created {createdCount} teams!";

                if (participants.Count == 0)
                {
                    // Cảnh báo nhẹ (Vàng) nếu tạo đội nhưng chưa có ai chơi
                    // Lưu ý: TempData chỉ hiện 1 cái, nên ta cộng chuỗi hoặc ưu tiên Success
                    message = " (Note: No attendees found to assign yet).";
                }
            }
            else
            {
                // Thông báo Đỏ (Lỗi/Cảnh báo)
                TempData["Error"] = "Teams already exist or could not be created.";
            }

            // --- QUAN TRỌNG: DÒNG NÀY GIÚP QUAY VỀ TRANG GIAO DIỆN ĐẸP ---
            return RedirectToAction("Details", "Events", new { id = eventId, tab = "teams" });
        }
        private bool TeamExists(int id)
        {
            return _context.Teams.Any(e => e.Id == id);
        }
    }
}
