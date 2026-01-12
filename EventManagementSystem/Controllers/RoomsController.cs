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
        public async Task<IActionResult> Create(Room room) // Bỏ cái [Bind] đi cho an toàn
        {
            if (ModelState.IsValid)
            {
                _context.Add(room);
                await _context.SaveChangesAsync();

                // Nếu chọn Structured -> Chuyển thẳng vào trang Layout Editor
                if (room.IsStructured)
                {
                    return RedirectToAction("Details", new { id = room.Id });
                }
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
        public async Task<IActionResult> Edit(int id, Room room)
        {
            if (id != room.Id) return NotFound();
            if (ModelState.IsValid)
            {
                _context.Update(room);
                await _context.SaveChangesAsync();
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
                .Include(r => r.Sections).ThenInclude(s => s.Seats)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);
            if (room == null) return NotFound();
            return View(room);
        }


        // POST: Rooms/AddSection (Thêm khu vực & tự sinh ghế)
        [HttpPost]
        public async Task<IActionResult> AddSection([FromBody] SectionCreateModel model)
        {
            if (model == null)
            {
                return BadRequest();
            }

            // VALIDATION: Kiểm tra RoomId có tồn tại không
            var room = await _context.Rooms.FindAsync(model.RoomId);
            if (room == null)
            {
                return Json(new { success = false, error = "Room does not exist." });
            }

            // VALIDATION: Kiểm tra capacity hợp lệ (nếu là Seated thì capacity = RowCount * ColCount)
            if (model.Type == SectionType.Seated)
            {
                if (model.RowCount <= 0 || model.ColCount <= 0)
                {
                    return Json(new { success = false, error = "Row count and column count must be greater than 0 for seated sections." });
                }
            }
            else if (model.Capacity <= 0)
            {
                return Json(new { success = false, error = "Capacity must be greater than 0." });
            }

            // VALIDATION: Kiểm tra tổng capacity của các sections không vượt quá room capacity
            var existingSectionsCapacity = await _context.Sections
                .Where(s => s.RoomId == model.RoomId)
                .SumAsync(s => s.Capacity);
            int newSectionCapacity = model.Type == SectionType.Seated ? (model.RowCount * model.ColCount) : model.Capacity;
            if (existingSectionsCapacity + newSectionCapacity > room.Capacity)
            {
                return Json(new { success = false, error = $"Total capacity exceeds room capacity. Available: {room.Capacity - existingSectionsCapacity}" });
            }

            // 1. Tính toán kích thước hiển thị mặc định
            int defaultWidth = 200;
            int defaultHeight = 150;

            // Nếu là Seated: Tự tính rộng/cao dựa trên số ghế (mỗi ghế ~35px + gap)
            if (model.Type == SectionType.Seated)
            {
                defaultWidth = (model.ColCount * 35) + 20; // +padding
                defaultHeight = (model.RowCount * 35) + 40; // +header height
            }
            // Nếu là Visual: Lấy kích thước người dùng nhập
            else if (model.Type == SectionType.Visual)
            {
                defaultWidth = model.Width > 0 ? model.Width : 300;
                defaultHeight = model.Height > 0 ? model.Height : 100;
            }

            // 2. Tạo đối tượng Section
            var section = new Section
            {
                RoomId = model.RoomId,
                Name = model.Name ?? string.Empty,
                Type = model.Type,
                BasePrice = model.Type == SectionType.Visual ? 0 : model.BasePrice, // Visual thì giá = 0
                RowCount = model.RowCount,
                ColCount = model.ColCount,
                Capacity = model.Type == SectionType.Seated ? (model.RowCount * model.ColCount) : model.Capacity,

                // Tọa độ & Kích thước
                X = 50,
                Y = 50,
                Width = defaultWidth,
                Height = defaultHeight,
                ColorCode = GetColorByType(model.Type) // Hàm helper chọn màu
            };

            // 3. Sinh ghế (Chỉ cho Seated)
            if (model.Type == SectionType.Seated)
            {
                var seats = new List<Seat>();
                char[] rows = "ABCDEFGHIJKLMNOPQRSTUVWXYZ".ToCharArray();
                for (int r = 0; r < model.RowCount; r++)
                {
                    string rowName = r < 26 ? rows[r].ToString() : "R" + (r + 1);
                    for (int c = 1; c <= model.ColCount; c++)
                    {
                        seats.Add(new Seat { Name = $"{rowName}-{c}", RowIndex = r, ColIndex = c });
                    }
                }
                section.Seats = seats;
            }

            _context.Sections.Add(section);
            await _context.SaveChangesAsync();

            return Json(new { success = true });
        }

        // ==========================================
        // API: LƯU VỊ TRÍ & KÍCH THƯỚC (DRAG & DROP)
        // ==========================================
        [HttpPost]
        public async Task<IActionResult> UpdatePositions([FromBody] List<SectionPositionModel> positions)
        {
            foreach (var pos in positions)
            {
                var section = await _context.Sections.FindAsync(pos.Id);
                if (section != null)
                {
                    section.X = pos.X;
                    section.Y = pos.Y;
                    section.Width = pos.Width;
                    section.Height = pos.Height;
                }
            }
            await _context.SaveChangesAsync();
            return Ok();
        }

        // POST: Xóa Section
        [HttpPost]
        public async Task<IActionResult> DeleteSection(int sectionId)
        {
            var section = await _context.Sections.Include(s => s.Seats).FirstOrDefaultAsync(s => s.Id == sectionId);
            if (section != null)
            {
                _context.Seats.RemoveRange(section.Seats);
                _context.Sections.Remove(section);
                await _context.SaveChangesAsync();
            }
            return Ok();
        }

        // Helper chọn màu
        private string GetColorByType(SectionType type)
        {
            return type switch
            {
                SectionType.Seated => "#4f46e5", // Indigo
                SectionType.Standing => "#0ea5e9", // Sky Blue
                SectionType.Visual => "#334155", // Dark Slate (Sân khấu)
                _ => "#64748b"
            };
        }
    

    
        private bool RoomExists(int id)
        {
            return _context.Rooms.Any(e => e.Id == id);
        }
    }
}
// --- DTO CLASSES ---
public class SectionCreateModel
{
    public int RoomId { get; set; }
    public string? Name { get; set; }
    public SectionType Type { get; set; }
    public int RowCount { get; set; }
    public int ColCount { get; set; }
    public int Capacity { get; set; }
    public decimal BasePrice { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
}

public class SectionPositionModel
{
    public int Id { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
}
