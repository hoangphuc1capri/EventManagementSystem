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
    [Authorize(Roles = "Admin")]
    public class RoomsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public RoomsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Rooms
        public async Task<IActionResult> Index()
        {
            return View(await _context.Rooms.ToListAsync());
        }


        // GET: Rooms/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Rooms/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Name,Location,Capacity,Description")] Room room)
        {
            if (ModelState.IsValid)
            {
                _context.Add(room);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(room);
        }

        // GET: Rooms/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var room = await _context.Rooms.FindAsync(id);
            if (room == null)
            {
                return NotFound();
            }
            return View(room);
        }

        // POST: Rooms/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Location,Capacity,Description")] Room room)
        {
            if (id != room.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(room);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!RoomExists(room.Id))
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
            return View(room);
        }

        // GET: Rooms/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var room = await _context.Rooms
                .FirstOrDefaultAsync(m => m.Id == id);
            if (room == null)
            {
                return NotFound();
            }

            return View(room);
        }

        // POST: Rooms/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var room = await _context.Rooms.FindAsync(id);
            if (room != null)
            {
                _context.Rooms.Remove(room);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // GET: Rooms/Details/5 (Hiển thị sơ đồ)
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var room = await _context.Rooms
                .Include(r => r.Sections)
                    .ThenInclude(s => s.Seats)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (room == null) return NotFound();

            return View(room);
        }

        // POST: Rooms/AddSection (Thêm khu vực & tự sinh ghế)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSection(int roomId, string name, SectionType type, int? rowCount, int? colCount, int? capacity, decimal basePrice)
        {
            var room = await _context.Rooms.FindAsync(roomId);
            if (room == null) return NotFound();

            var section = new Section
            {
                RoomId = roomId,
                Name = name,
                Type = type,
                BasePrice = basePrice,
                X = 50,
                Y = 50
            };

            // Logic tùy theo loại khu vực
            if (type == SectionType.Seated && rowCount.HasValue && colCount.HasValue)
            {
                section.RowCount = rowCount.Value;
                section.ColCount = colCount.Value;
                section.Capacity = rowCount.Value * colCount.Value;

                // Tự động sinh ghế
                var seats = new List<Seat>();
                char[] rowLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ".ToCharArray();

                for (int r = 0; r < section.RowCount; r++)
                {
                    for (int c = 1; c <= section.ColCount; c++)
                    {
                        seats.Add(new Seat
                        {
                            Name = $"{rowLetters[r]}-{c:00}", // A-01, A-02...
                            RowIndex = r,
                            ColIndex = c
                        });
                    }
                }
                section.Seats = seats;
            }
            else if (type == SectionType.Standing && capacity.HasValue)
            {
                section.Capacity = capacity.Value;
            }
            else if (type == SectionType.Object)
            {
                // Object không cần ghế, không cần sức chứa, giá = 0
                section.Capacity = 0;
                section.BasePrice = 0;
                // Có thể set Width/Height khác nếu muốn (ví dụ Sân khấu thì to hơn)
            }

            _context.Sections.Add(section);
            await _context.SaveChangesAsync();

            TempData["Success"] = "New section has been added.";
            return RedirectToAction("Details", new { id = roomId });
        }

        // POST: Rooms/DeleteSection
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSection(int sectionId)
        {
            var section = await _context.Sections.Include(s => s.Seats).FirstOrDefaultAsync(s => s.Id == sectionId);
            if (section == null) return NotFound();

            var roomId = section.RoomId;
            // Xóa các ghế con trước
            _context.Seats.RemoveRange(section.Seats);
            // Xóa section cha
            _context.Sections.Remove(section);

            await _context.SaveChangesAsync();
            TempData["Success"] = "Section has been deleted.";
            return RedirectToAction("Details", new { id = roomId });
        }
        public class SectionPosition
        {
            public int Id { get; set; }
            public int X { get; set; }
            public int Y { get; set; }
        }

        [HttpPost]
        public async Task<IActionResult> UpdatePositions([FromBody] List<SectionPosition> positions)
        {
            foreach (var pos in positions)
            {
                var section = await _context.Sections.FindAsync(pos.Id);
                if (section != null)
                {
                    section.X = pos.X;
                    section.Y = pos.Y;
                }
            }
            await _context.SaveChangesAsync();
            return Ok();
        }
        private bool RoomExists(int id)
        {
            return _context.Rooms.Any(e => e.Id == id);
        }
    }
}
