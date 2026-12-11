using System.Security.Claims;
using EventManagement.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Controllers
{
    [Authorize] // Sirf logged-in organization hi access kar sakti hai
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var orgId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            // Server-side isolation: Sirf current organization ke hi events fetch honge
            var events = await _context.Events
                .Where(e => e.OrganizationId == orgId)
                .Include(e => e.Registrations)
                .OrderByDescending(e => e.EventDate)
                .ToListAsync();

            var recentRegistrations = await _context.Registrations
                .Include(r => r.Event)
                .Include(r => r.TicketCategory)
                .Where(r => r.Event!.OrganizationId == orgId)
                .OrderByDescending(r => r.RegisteredAt)
                .Take(10)
                .ToListAsync();

            ViewBag.TotalEvents = events.Count;
            ViewBag.ActiveEvents = events.Count(e => e.IsPublished && !e.IsRegistrationClosed);
            ViewBag.TotalRegistrations = events.Sum(e => e.Registrations.Count);
            ViewBag.UpcomingEvents = events.Where(e => e.EventDate.Date >= DateTime.Today).ToList();
            ViewBag.PastEvents = events.Where(e => e.EventDate.Date < DateTime.Today).ToList();
            ViewBag.RecentRegistrations = recentRegistrations;

            return View(events);
        }
    }
}