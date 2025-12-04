using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using EventManagementSystem.Data;
using EventManagementSystem.Models;

namespace EventManagementSystem.Controllers
{
    public class ExhibitorsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ExhibitorsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Exhibitors
        public async Task<IActionResult> Index()
        {
            return View(await _context.Exhibitors.ToListAsync());
        }

        // GET: Exhibitors/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var exhibitor = await _context.Exhibitors
                .FirstOrDefaultAsync(m => m.Id == id);
            if (exhibitor == null)
            {
                return NotFound();
            }

            return View(exhibitor);
        }

        // GET: Exhibitors/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Exhibitors/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,CompanyName,Description,LogoUrl,Website,ContactPerson,Phone")] Exhibitor exhibitor)
        {
            if (ModelState.IsValid)
            {
                _context.Add(exhibitor);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(exhibitor);
        }

        // GET: Exhibitors/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var exhibitor = await _context.Exhibitors.FindAsync(id);
            if (exhibitor == null)
            {
                return NotFound();
            }
            return View(exhibitor);
        }

        // POST: Exhibitors/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,CompanyName,Description,LogoUrl,Website,ContactPerson,Phone")] Exhibitor exhibitor)
        {
            if (id != exhibitor.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(exhibitor);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ExhibitorExists(exhibitor.Id))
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
            return View(exhibitor);
        }

        // GET: Exhibitors/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var exhibitor = await _context.Exhibitors
                .FirstOrDefaultAsync(m => m.Id == id);
            if (exhibitor == null)
            {
                return NotFound();
            }

            return View(exhibitor);
        }

        // POST: Exhibitors/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var exhibitor = await _context.Exhibitors.FindAsync(id);
            if (exhibitor != null)
            {
                _context.Exhibitors.Remove(exhibitor);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ExhibitorExists(int id)
        {
            return _context.Exhibitors.Any(e => e.Id == id);
        }
    }
}
