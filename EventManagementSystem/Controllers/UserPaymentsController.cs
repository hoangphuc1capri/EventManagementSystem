using EventManagementSystem.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EventManagementSystem.Controllers
{
    [Authorize]
    public class UserPaymentsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public UserPaymentsController(ApplicationDbContext context)
        {
            _context = context;
        }
        // GET: Danh sách hóa đơn của tôi
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var transactions = await _context.Registrations
                .Include(r => r.Event)
                .Include(r => r.TicketType) // <--- QUAN TRỌNG: Include bảng này
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.RegisterDate)
                .ToListAsync();

            // Lọc lại ở Client side cho chắc chắn (Lấy những vé có tiền)
            var billableTransactions = transactions
                .Where(r => (r.TicketType != null && r.TicketType.Price > 0) || (r.Event != null && r.Event.TicketPrice > 0))
                .ToList();

            return View(billableTransactions);
        }
        // GET: Xem và In Hóa đơn
        public async Task<IActionResult> Invoice(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var reg = await _context.Registrations
                .Include(r => r.Event)
                .Include(r => r.TicketType)
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.Id == id);

            // Bảo mật: Không tìm thấy hoặc không phải chủ sở hữu thì chặn
            if (reg == null || reg.UserId != userId)
            {
                return NotFound();
            }

            return View(reg);
        }
    }
}