using EventManagement.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var publishedEvents = await _context.Events
                .Include(e => e.Organization)
                .Include(e => e.Registrations)
                .Where(e => e.IsPublished)
                .OrderBy(e => e.EventDate)
                .ToListAsync();

            return View(publishedEvents);
        }
    }
}