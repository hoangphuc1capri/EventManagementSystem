using EventManagementSystem.Data;
using EventManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Controllers
{
    [Authorize(Roles = "EventManager,Admin")]
    public class SessionsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SessionsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Create Session
        public IActionResult Create(int eventId)
        {
            ViewBag.EventId = eventId;
            ViewBag.SpeakerId = new SelectList(_context.Speakers, "Id", "Name");
            return View();
        }

        // POST: Create Session
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(EventSession session)
        {
            if (ModelState.IsValid)
            {
                _context.Add(session);
                await _context.SaveChangesAsync();
                return RedirectToAction("Details", "Events", new { id = session.EventId });
            }
            ViewBag.EventId = session.EventId;
            ViewBag.SpeakerId = new SelectList(_context.Speakers, "Id", "Name", session.SpeakerId);
            return View(session);
        }

        // (Bạn có thể tự thêm Edit/Delete tương tự các controller khác)
    }
}