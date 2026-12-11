using System.Security.Claims;
using System.Text.Json;
using EventManagement.Data;
using EventManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Controllers
{
    public class PublicEventController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PublicEventController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /event/{slug}
        [HttpGet("/event/{slug}")]
        public async Task<IActionResult> Details(string slug, bool preview = false)
        {
            var ev = await _context.Events
                .Include(e => e.Organization)
                .Include(e => e.LandingSections.OrderBy(s => s.DisplayOrder))
                .Include(e => e.FormFields.OrderBy(f => f.DisplayOrder))
                .Include(e => e.TicketCategories)
                .Include(e => e.Registrations)
                .FirstOrDefaultAsync(e => e.Slug == slug);

            if (ev == null) return NotFound();

            // Allow preview only if logged-in owner; otherwise must be published
            if (!ev.IsPublished)
            {
                var orgIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!preview || orgIdStr == null || int.Parse(orgIdStr) != ev.OrganizationId)
                {
                    return NotFound("This event is not published yet.");
                }
                ViewBag.IsPreview = true;
            }

            return View(ev);
        }

        // POST: /event/{slug}/register
        [HttpPost("/event/{slug}/register")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(string slug, int ticketCategoryId, IFormCollection form)
        {
            var ev = await _context.Events
                .Include(e => e.FormFields.OrderBy(f => f.DisplayOrder))
                .Include(e => e.TicketCategories)
                .Include(e => e.Registrations)
                .FirstOrDefaultAsync(e => e.Slug == slug && e.IsPublished);

            if (ev == null) return NotFound();

            // Check registration status, dates, and overall capacity
            var now = DateTime.Today;
            if (ev.IsRegistrationClosed || now < ev.RegistrationStart.Date || now > ev.RegistrationEnd.Date || ev.Registrations.Count >= ev.MaxCapacity)
            {
                TempData["Error"] = "Registrations are currently closed or full for this event.";
                return RedirectToAction(nameof(Details), new { slug });
            }

            // Check selected ticket category availability
            var ticket = ev.TicketCategories.FirstOrDefault(t => t.Id == ticketCategoryId);
            if (ticket == null)
            {
                TempData["Error"] = "Please select a valid ticket category.";
                return RedirectToAction(nameof(Details), new { slug });
            }

            var ticketBookedCount = ev.Registrations.Count(r => r.TicketCategoryId == ticket.Id);
            if (ticketBookedCount >= ticket.Quantity)
            {
                TempData["Error"] = $"Sorry, '{ticket.Name}' tickets are sold out!";
                return RedirectToAction(nameof(Details), new { slug });
            }

            // Collect dynamic form responses & validate mandatory fields
            var responses = new Dictionary<string, string>();
            string participantName = "Participant";
            string participantEmail = "";
            string participantPhone = "";

            foreach (var field in ev.FormFields)
            {
                var key = $"field_{field.Id}";
                var value = form[key].ToString().Trim();

                if (field.IsRequired && string.IsNullOrWhiteSpace(value))
                {
                    TempData["Error"] = $"'{field.Label}' is required.";
                    return RedirectToAction(nameof(Details), new { slug });
                }

                responses[field.Label] = value;

                // Map standard fields for quick dashboard display
                var lowerLabel = field.Label.ToLower();
                if (lowerLabel.Contains("name") && participantName == "Participant")
                    participantName = value;
                else if (field.FieldType == "email" || lowerLabel.Contains("email"))
                    participantEmail = value;
                else if (field.FieldType == "phone" || lowerLabel.Contains("phone"))
                    participantPhone = value;
            }

            var regCode = "REG-" + Guid.NewGuid().ToString("N")[..6].ToUpper();

            var registration = new Registration
            {
                RegistrationCode = regCode,
                EventId = ev.Id,
                TicketCategoryId = ticket.Id,
                ParticipantName = string.IsNullOrWhiteSpace(participantName) ? "Guest" : participantName,
                ParticipantEmail = participantEmail,
                ParticipantPhone = participantPhone,
                ResponsesJson = JsonSerializer.Serialize(responses)
            };

            _context.Registrations.Add(registration);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Confirmation), new { code = regCode });
        }

        // GET: /registration/confirmation/{code}
        [HttpGet("/registration/confirmation/{code}")]
        public async Task<IActionResult> Confirmation(string code)
        {
            var reg = await _context.Registrations
                .Include(r => r.Event)
                .Include(r => r.TicketCategory)
                .FirstOrDefaultAsync(r => r.RegistrationCode == code);

            if (reg == null) return NotFound();

            return View(reg);
        }
    }
}